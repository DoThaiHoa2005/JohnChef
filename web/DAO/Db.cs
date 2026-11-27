global using Row = System.Collections.Generic.Dictionary<string, object?>;
using System.Data;
using System.Data.Common;

namespace JohnChef.DAO;

/// <summary>Giá trị NULL có kiểu (để Npgsql không bị lỗi suy luận kiểu).</summary>
public sealed record Null(DbType Type);

/// <summary>Lỗi nghiệp vụ: trả về cho người dùng dạng JSON {error}.</summary>
public class AppEx(string msg, int code = 400) : Exception(msg) { public int Code { get; } = code; }

public static class Vn
{
    public const string NOW = "(now() at time zone 'Asia/Ho_Chi_Minh')";
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
}

/// <summary>DAO: một phiên làm việc (kết nối + transaction tuỳ chọn).</summary>
public sealed class Session
{
    readonly DbConnection _c; readonly DbTransaction? _t;
    public Session(DbConnection c, DbTransaction? t) { _c = c; _t = t; }

    DbCommand Cmd(string sql, object? p)
    {
        var cmd = _c.CreateCommand(); cmd.CommandText = sql; cmd.Transaction = _t;
        if (p is IDictionary<string, object?> d) foreach (var kv in d) Add(cmd, kv.Key, kv.Value);
        else if (p != null) foreach (var pi in p.GetType().GetProperties()) Add(cmd, pi.Name, pi.GetValue(p));
        return cmd;
    }
    static void Add(DbCommand cmd, string n, object? v)
    {
        var prm = cmd.CreateParameter(); prm.ParameterName = n;
        if (v is Null nl) { prm.DbType = nl.Type; prm.Value = DBNull.Value; }
        else prm.Value = v ?? DBNull.Value;
        cmd.Parameters.Add(prm);
    }

    public async Task<List<Row>> Q(string sql, object? p = null)
    {
        await using var cmd = Cmd(sql, p);
        await using var r = await cmd.ExecuteReaderAsync();
        var n = r.FieldCount; var names = new string[n];
        for (int i = 0; i < n; i++) names[i] = r.GetName(i);
        var list = new List<Row>();
        while (await r.ReadAsync())
        {
            var row = new Row(n);
            for (int i = 0; i < n; i++) { var v = r.GetValue(i); row[names[i]] = v is DBNull ? null : v; }
            list.Add(row);
        }
        return list;
    }
    public async Task<Row?> One(string sql, object? p = null) => (await Q(sql, p)).FirstOrDefault();
    public async Task<int> Exec(string sql, object? p = null)
    {
        await using var cmd = Cmd(sql, p); return await cmd.ExecuteNonQueryAsync();
    }
    public async Task<T?> Scalar<T>(string sql, object? p = null)
    {
        await using var cmd = Cmd(sql, p);
        var v = await cmd.ExecuteScalarAsync();
        if (v is null or DBNull) return default;
        return (T)Convert.ChangeType(v, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T));
    }
    /// <summary>Sinh mã tự động: tiền tố + số tăng dần (KH001, NV002...).</summary>
    public async Task<string> NextId(string table, string pk, string prefix)
    {
        var n = await Scalar<int>($@"select coalesce(max(regexp_replace({pk},'\D','','g')::int),0)+1 from {table} where {pk} ~ '^{prefix}[0-9]+$'");
        return prefix + n.ToString("D3");
    }
}

/// <summary>DAO: nhóm kết nối PostgreSQL có pooling (Npgsql DataSource).</summary>
public class Db(DbDataSource ds)
{
    public async Task<List<Row>> Q(string sql, object? p = null)
    { await using var c = await ds.OpenConnectionAsync(); return await new Session(c, null).Q(sql, p); }
    public async Task<Row?> One(string sql, object? p = null)
    { await using var c = await ds.OpenConnectionAsync(); return await new Session(c, null).One(sql, p); }
    public async Task<int> Exec(string sql, object? p = null)
    { await using var c = await ds.OpenConnectionAsync(); return await new Session(c, null).Exec(sql, p); }
    public async Task<T?> Scalar<T>(string sql, object? p = null)
    { await using var c = await ds.OpenConnectionAsync(); return await new Session(c, null).Scalar<T>(sql, p); }

    public async Task<T> Tx<T>(Func<Session, Task<T>> work)
    {
        await using var c = await ds.OpenConnectionAsync();
        await using var t = await c.BeginTransactionAsync();
        try { var r = await work(new Session(c, t)); await t.CommitAsync(); return r; }
        catch { await t.RollbackAsync(); throw; }
    }
}
