using System.Globalization;
using JohnChef.DAO;

namespace JohnChef.BUS;

/// <summary>BUS: thống kê, báo cáo doanh thu, hóa đơn, dashboard.</summary>
public class ReportService(Db db)
{
    const string W = "h.trang_thai='Đã thanh toán' and h.ngay_lap>=@f and h.ngay_lap<@t+1";

    public static (DateOnly, DateOnly) Range(string? from, string? to)
    {
        var t = DateOnly.TryParse(to, CultureInfo.InvariantCulture, out var tt) ? tt : Vn.Today;
        var f = DateOnly.TryParse(from, CultureInfo.InvariantCulture, out var ff) ? ff : t.AddDays(-29);
        if (f > t) (f, t) = (t, f);
        return (f, t);
    }

    public async Task<object> Summary(string? from, string? to)
    {
        var (f, t) = Range(from, to); var p = new { f, t };
        var kpi = db.One($"select count(*) bills, coalesce(sum(h.thanh_tien),0) revenue, coalesce(sum(h.giam_gia),0) discount, coalesce(sum(h.tong_tien),0) gross from hoa_don h where {W}", p);
        var chi = db.Scalar<decimal>("select coalesce(sum(tong_tien),0) from phieu_nhap where ngay_nhap between @f and @t and trang_thai<>'Đã hủy'", p);
        var method = db.Q($"select coalesce(h.phuong_thuc_thanh_toan,'Khác') name, count(*) bills, sum(h.thanh_tien) total from hoa_don h where {W} group by 1 order by 3 desc", p);
        var daily = db.Q($"select to_char(h.ngay_lap::date,'YYYY-MM-DD') d, sum(h.thanh_tien) total, count(*) bills from hoa_don h where {W} group by 1 order by 1", p);
        var top = db.Q($@"select m.ma_mon, m.ten_mon, m.hinh_anh, sum(d.so_luong) qty, sum(d.thanh_tien) total from chi_tiet_hoa_don d
            join hoa_don h on h.ma_hoa_don=d.ma_hoa_don join mon_an m on m.ma_mon=d.ma_mon where {W} group by 1,2,3 order by qty desc limit 10", p);
        var cat = db.Q($@"select coalesce(l.ten_loai_sp,'Khác') name, sum(d.so_luong) qty, sum(d.thanh_tien) total from chi_tiet_hoa_don d
            join hoa_don h on h.ma_hoa_don=d.ma_hoa_don join mon_an m on m.ma_mon=d.ma_mon left join loai_san_pham l on l.ma_loai_sp=m.ma_loai where {W} group by 1 order by 3 desc", p);
        var staff = db.Q($"select coalesce(n.ho_ten,'—') name, count(*) bills, sum(h.thanh_tien) total from hoa_don h left join nhan_vien n on n.ma_nv=h.ma_nv where {W} group by 1 order by 3 desc", p);
        var hour = db.Q($"select extract(hour from h.ngay_lap)::int hr, count(*) bills, sum(h.thanh_tien) total from hoa_don h where {W} group by 1 order by 1", p);
        var rating = db.One("select coalesce(round(avg(so_sao),2),0) avg, count(*) n from danh_gia where ma_mon is null and ngay_tao>=@f and ngay_tao<@t+1", p);
        await Task.WhenAll(kpi, chi, method, daily, top, cat, staff, hour, rating);
        var k = kpi.Result!; var revenue = (decimal)k["revenue"]!;
        return new
        {
            from = f.ToString("yyyy-MM-dd"), to = t.ToString("yyyy-MM-dd"), kpi = k, chi = chi.Result, loi_nhuan = revenue - chi.Result,
            method = method.Result, daily = daily.Result, top = top.Result, cat = cat.Result, staff = staff.Result, hour = hour.Result, rating = rating.Result
        };
    }

    /// <summary>Bảng thống kê theo quý (nhân viên / sản phẩm / khách hàng).</summary>
    public Task<List<Row>> Pivot(string by, int year)
    {
        string sel, join, sum = "h.thanh_tien";
        switch (by)
        {
            case "sp": sel = "m.ten_mon"; join = "join chi_tiet_hoa_don d on d.ma_hoa_don=h.ma_hoa_don join mon_an m on m.ma_mon=d.ma_mon"; sum = "d.thanh_tien"; break;
            case "kh": sel = "coalesce(k.ten_khach_hang,'Khách lẻ')"; join = "left join khach_hang k on k.ma_khach_hang=h.ma_khach_hang"; break;
            default: sel = "coalesce(n.ho_ten,'—')"; join = "left join nhan_vien n on n.ma_nv=h.ma_nv"; break;
        }
        var qs = string.Join(",", Enumerable.Range(1, 4).Select(i => $"coalesce(sum({sum}) filter (where extract(quarter from h.ngay_lap)={i}),0) q{i}"));
        return db.Q($"select {sel} lbl, {qs}, coalesce(sum({sum}),0) tc from hoa_don h {join} where h.trang_thai='Đã thanh toán' and extract(year from h.ngay_lap)=@y group by 1 order by tc desc limit 200", new { y = year });
    }

    static readonly string KITCHEN = "select coalesce(sum(d.so_luong) filter (where d.trang_thai='Chờ'),0) cho, coalesce(sum(d.so_luong) filter (where d.trang_thai='Đang nấu'),0) nau, coalesce(sum(d.so_luong) filter (where d.trang_thai='Đã ra'),0) ra from chi_tiet_hoa_don d join hoa_don h on h.ma_hoa_don=d.ma_hoa_don and h.trang_thai='Đang phục vụ'";
    const string TABLES = "select count(*) total, count(*) filter (where busy) busy, count(*) filter (where not busy and trang_thai='Đặt trước') reserved, count(*) filter (where not busy and trang_thai='Đã thanh toán') dirty from (select b.trang_thai, exists(select 1 from hoa_don h where h.ma_ban=b.ma_ban and h.trang_thai='Đang phục vụ') busy from ban b) x";

    public async Task<object> Dashboard(string? range)
    {
        var today = Vn.Today; range = range is "day" or "week" or "month" or "year" ? range : "week";
        Task<List<Row>> series = range switch
        {
            "day" => db.Q($"select to_char(h.ngay_lap,'HH24') k, sum(h.thanh_tien) total, count(*) bills from hoa_don h where {W} group by 1 order by 1", new { f = today, t = today }),
            "month" => db.Q($"select to_char(h.ngay_lap::date,'YYYY-MM-DD') k, sum(h.thanh_tien) total, count(*) bills from hoa_don h where {W} group by 1 order by 1", new { f = today.AddDays(-29), t = today }),
            "year" => db.Q($"select to_char(h.ngay_lap,'YYYY-MM') k, sum(h.thanh_tien) total, count(*) bills from hoa_don h where {W} group by 1 order by 1", new { f = new DateOnly(today.Year, today.Month, 1).AddMonths(-11), t = today }),
            _ => db.Q($"select to_char(h.ngay_lap::date,'YYYY-MM-DD') k, sum(h.thanh_tien) total, count(*) bills from hoa_don h where {W} group by 1 order by 1", new { f = today.AddDays(-6), t = today }),
        };
        var f7 = today.AddDays(-6);
        var tdy = db.One("select count(*) bills, coalesce(sum(thanh_tien),0) revenue from hoa_don h where " + W, new { f = today, t = today });
        var ydy = db.Scalar<decimal>("select coalesce(sum(thanh_tien),0) from hoa_don h where " + W, new { f = today.AddDays(-1), t = today.AddDays(-1) });
        var top = db.Q($@"select m.ten_mon, m.hinh_anh, sum(d.so_luong) qty, sum(d.thanh_tien) total from chi_tiet_hoa_don d join hoa_don h on h.ma_hoa_don=d.ma_hoa_don
            join mon_an m on m.ma_mon=d.ma_mon where {W} group by 1,2 order by qty desc limit 5", new { f = f7, t = today });
        var tables = db.One(TABLES); var kitchen = db.One(KITCHEN);
        var low = db.Q("select ten_nguyen_lieu, don_vi_tinh, so_luong_ton, muc_ton_toi_thieu from nguyen_lieu where trang_thai=1 and so_luong_ton<=muc_ton_toi_thieu order by so_luong_ton/nullif(muc_ton_toi_thieu,0) limit 8");
        var recent = db.Q("select h.ma_hoa_don, h.ngay_lap, h.thanh_tien, h.phuong_thuc_thanh_toan, b.so_ban from hoa_don h left join ban b on b.ma_ban=h.ma_ban where h.trang_thai='Đã thanh toán' order by h.ngay_lap desc limit 6");
        var rating = db.One("select coalesce(round(avg(so_sao),1),0) avg, count(*) n from danh_gia where ma_mon is null and ngay_tao>=@f", new { f = today.AddDays(-29) });
        var method = db.Q($"select coalesce(h.phuong_thuc_thanh_toan,'Khác') name, sum(h.thanh_tien) total from hoa_don h where {W} group by 1 order by 2 desc", new { f = today.AddDays(-29), t = today });
        var staff = db.Q($"select n.ho_ten name, count(*) bills, sum(h.thanh_tien) total from hoa_don h join nhan_vien n on n.ma_nv=h.ma_nv where {W} group by 1 order by 3 desc limit 5", new { f = today, t = today });
        await Task.WhenAll(series, tdy, ydy, top, tables, kitchen, low, recent, rating, method, staff);
        return new { range, series = series.Result, today = tdy.Result, yesterday = ydy.Result, top = top.Result, tables = tables.Result, kitchen = kitchen.Result, low = low.Result, recent = recent.Result, rating = rating.Result, method = method.Result, staff = staff.Result };
    }

    /// <summary>Dữ liệu cho trang chủ dạng app (mọi vai trò; doanh thu chỉ cho quản lý).</summary>
    public async Task<object> Home(bool manager)
    {
        var today = Vn.Today;
        var top = db.Q($@"select m.ma_mon, m.ten_mon, m.hinh_anh, m.gia_ban, coalesce(s.qty,0) qty,
              (select round(avg(g.so_sao),1) from danh_gia g where g.ma_mon=m.ma_mon) avg
            from mon_an m
            left join (
              select d.ma_mon, sum(d.so_luong) qty
              from chi_tiet_hoa_don d join hoa_don h on h.ma_hoa_don=d.ma_hoa_don
              where {W} group by 1
            ) s on s.ma_mon=m.ma_mon
            where m.trang_thai=1
            order by qty desc, m.ma_mon limit 8", new { f = today.AddDays(-29), t = today });
        var promo = db.One($"select ma_khuyen_mai, ten_khuyen_mai, loai_giam, gia_tri_giam from khuyen_mai where loai_ap_dung='CODE' and trang_thai=1 and (ngay_ket_thuc is null or ngay_ket_thuc>={Vn.NOW}::date) order by gia_tri_giam desc limit 1");
        var tables = db.One(TABLES); var kitchen = db.One(KITCHEN);
        var qr = db.One("select loai_giam, gia_tri_giam from khuyen_mai where loai_ap_dung='QR' and trang_thai=1 limit 1");
        Task<Row?> td = manager ? db.One("select count(*) bills, coalesce(sum(thanh_tien),0) revenue from hoa_don h where " + W, new { f = today, t = today }) : Task.FromResult<Row?>(null);
        await Task.WhenAll(top, promo, tables, kitchen, qr, td);
        return new { top = top.Result, promo = promo.Result, tables = tables.Result, kitchen = kitchen.Result, qr = qr.Result, today = td.Result };
    }

    // ---------- Hóa đơn ----------
    public Task<List<Row>> Invoices(string? from, string? to, string? q, string? status, string? method)
    {
        var (f, t) = Range(from, to);
        return db.Q(@"select h.ma_hoa_don, h.ngay_lap, h.tong_tien, h.giam_gia, h.thanh_tien, h.phuong_thuc_thanh_toan, h.trang_thai, h.ghi_chu,
                b.so_ban, n.ho_ten ten_nv, k.ten_khach_hang
            from hoa_don h left join ban b on b.ma_ban=h.ma_ban left join nhan_vien n on n.ma_nv=h.ma_nv left join khach_hang k on k.ma_khach_hang=h.ma_khach_hang
            where h.ngay_lap>=@f and h.ngay_lap<@t+1
              and (@s::text is null or h.trang_thai=@s) and (@m::text is null or h.phuong_thuc_thanh_toan=@m)
              and (@q::text is null or h.ma_hoa_don ilike @q or b.so_ban ilike @q or k.ten_khach_hang ilike @q or n.ho_ten ilike @q)
            order by h.ngay_lap desc limit 500",
            new { f, t, s = Nz(status), m = Nz(method), q = string.IsNullOrWhiteSpace(q) ? null : "%" + q.Trim() + "%" });
    }
    static string? Nz(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;

    public async Task<object> Invoice(string id)
    {
        var h = await db.One(@"select h.*, b.so_ban, n.ho_ten ten_nv, k.ten_khach_hang, k.so_dien_thoai kh_sdt from hoa_don h left join ban b on b.ma_ban=h.ma_ban
            left join nhan_vien n on n.ma_nv=h.ma_nv left join khach_hang k on k.ma_khach_hang=h.ma_khach_hang where h.ma_hoa_don=@i", new { i = id }) ?? throw new AppEx("Không tìm thấy hóa đơn", 404);
        var lines = await db.Q(@"select d.ma_mon, m.ten_mon, d.so_luong, d.don_gia, d.thanh_tien, d.ghi_chu from chi_tiet_hoa_don d join mon_an m on m.ma_mon=d.ma_mon where d.ma_hoa_don=@i order by d.ngay_goi, m.ten_mon", new { i = id });
        return new { bill = h, lines };
    }
}
