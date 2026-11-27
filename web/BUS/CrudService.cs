using System.Data;
using System.Globalization;
using System.Text.Json;
using JohnChef.DAO;
using JohnChef.DTO;
using Microsoft.Extensions.Caching.Memory;

namespace JohnChef.BUS;

/// <summary>BUS: CRUD tổng quát dựa trên metadata (xem / thêm / sửa / xóa / tìm kiếm).</summary>
public class CrudService(Db db, IMemoryCache cache, EventHub hub)
{
    static bool IsText(F f) => f.T is "text" or "textarea" or "pk" or "select";

    public async Task<List<Row>> List(E e, string? q)
    {
        var sql = $"select * from ({e.Sql ?? $"select * from {e.Table}"}) x";
        var p = new Row();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var cols = e.Fields.Where(f => f.T != "password").Select(f => $"cast(x.{f.N} as text) ilike @q");
            sql += " where " + string.Join(" or ", cols); p["q"] = "%" + q.Trim() + "%";
        }
        sql += $" order by {e.Order} limit 1000";
        return await db.Q(sql, p);
    }

    static object? Conv(F f, JsonElement body)
    {
        object NullOf() => f.T switch
        {
            "status" => 1, "int" => 0, "num" or "money" => 0m,
            "date" => new Null(DbType.Date), "bool" => new Null(DbType.Boolean), _ => new Null(DbType.String)
        };
        if (!body.TryGetProperty(f.N, out var el) || el.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return NullOf();
        var s = el.ValueKind == JsonValueKind.String ? (el.GetString() ?? "").Trim() : el.GetRawText();
        if (s == "") return NullOf();
        try
        {
            return f.T switch
            {
                "int" or "status" => int.Parse(s, CultureInfo.InvariantCulture),
                "num" or "money" => decimal.Parse(s, CultureInfo.InvariantCulture),
                "date" => DateOnly.Parse(s, CultureInfo.InvariantCulture),
                "bool" => s is "true" or "1",
                _ => s
            };
        }
        catch { throw new AppEx($"Giá trị không hợp lệ: {f.L}"); }
    }

    public async Task<object> Save(E e, JsonElement body, string role)
    {
        var isNew = body.TryGetProperty("_new", out var n) && n.ValueKind == JsonValueKind.True;
        if (isNew ? !e.Create : !e.Edit) throw new AppEx("Không được phép thực hiện thao tác này", 403);
        var vals = new Row(); var cols = new List<string>();
        foreach (var f in e.Fields)
        {
            if (f.T == "pk" || f.Ro || (f.Admin && role != "admin")) continue;
            if (f.T == "password")
            {
                var pw = body.TryGetProperty(f.N, out var pe) && pe.ValueKind == JsonValueKind.String ? pe.GetString() : null;
                if (string.IsNullOrWhiteSpace(pw)) { if (isNew && f.Req) throw new AppEx($"{f.L} là bắt buộc"); continue; }
                if (pw.Length < 5) throw new AppEx("Mật khẩu tối thiểu 5 ký tự");
                vals[f.N] = Pw.Hash(pw); cols.Add(f.N); continue;
            }
            var v = Conv(f, body);
            if (f.Req && v is Null) throw new AppEx($"{f.L} là bắt buộc");
            vals[f.N] = v; cols.Add(f.N);
        }
        if (e.Key == "tai-khoan" && body.TryGetProperty("tai_khoan", out var tk) && tk.ValueKind == JsonValueKind.String)
            vals["tai_khoan"] = tk.GetString()!.Trim();

        string id = body.TryGetProperty(e.Pk, out var pk) ? pk.ToString().Trim() : "";
        object result = await db.Tx(async s =>
        {
            if (isNew)
            {
                if (e.Prefix != null) id = await s.NextId(e.Table, e.Pk, e.Prefix);
                else if (id == "") throw new AppEx("Mã là bắt buộc");
                if (e.Upper) id = id.ToUpperInvariant();
                vals["pkv"] = id;
                var names = new[] { e.Pk }.Concat(cols);
                var ps = new[] { "@pkv" }.Concat(cols.Select(c => "@" + c));
                await s.Exec($"insert into {e.Table}({string.Join(",", names)}) values({string.Join(",", ps)})", vals);
            }
            else
            {
                if (id == "") throw new AppEx("Thiếu mã");
                vals["pkv"] = e.PkInt ? int.Parse(id) : id;
                if (cols.Count == 0) return new { ok = true, id };
                var set = string.Join(",", cols.Select(c => $"{c}=@{c}"));
                var rows = await s.Exec($"update {e.Table} set {set} where {e.Pk}=@pkv", vals);
                if (rows == 0) throw new AppEx("Không tìm thấy bản ghi", 404);
            }
            return new { ok = true, id };
        });
        After(e);
        return result;
    }

    public async Task Delete(E e, string id, string me)
    {
        if (!e.Delete) throw new AppEx("Không được phép xóa", 403);
        if (e.Key is "tai-khoan" or "nhan-vien")
        {
            if (id == me) throw new AppEx("Không thể xóa chính tài khoản đang đăng nhập");
            var role = await db.Scalar<string>("select vai_tro from nhan_vien where ma_nv=@id", new { id });
            if (role == "admin" && await db.Scalar<long>("select count(*) from nhan_vien where vai_tro='admin' and trang_thai=1") <= 1)
                throw new AppEx("Phải còn ít nhất 1 tài khoản Admin");
        }
        object key = e.PkInt ? int.Parse(id) : id;
        var rows = await db.Exec($"delete from {e.Table} where {e.Pk}=@id", new { id = key });
        if (rows == 0) throw new AppEx("Không tìm thấy bản ghi", 404);
        After(e);
    }

    void After(E e)
    {
        if (e.Key == "loai-san-pham") { cache.Remove("menu"); hub.Publish("menu"); }
        if (e.Key == "ban") hub.Publish("tables");
    }
}
