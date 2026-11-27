using System.Security.Cryptography;
using JohnChef.DAO;
using JohnChef.DTO;

namespace JohnChef.BUS;

/// <summary>BUS: khách quét QR → đánh giá món → nhận voucher.</summary>
public class ReviewService(Db db, EventHub hub)
{
    public async Task<object?> Load(string token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 32) return null;
        var h = await db.One("select ma_hoa_don, ngay_lap, thanh_tien from hoa_don where qr_token=@t and trang_thai='Đã thanh toán'", new { t = token });
        if (h == null) return null;
        var id = (string)h["ma_hoa_don"]!;
        var lines = await db.Q("select d.ma_mon, m.ten_mon, m.hinh_anh from chi_tiet_hoa_don d join mon_an m on m.ma_mon=d.ma_mon where d.ma_hoa_don=@i order by m.ten_mon", new { i = id });
        var done = await db.Scalar<long>("select count(*) from danh_gia where ma_hoa_don=@i", new { i = id }) > 0;
        var v = await db.One("select ma_voucher, loai_giam, gia_tri_giam, het_han from voucher_phat_hanh where ma_hoa_don=@i", new { i = id });
        var tpl = await db.One("select loai_giam, gia_tri_giam from khuyen_mai where loai_ap_dung='QR' and trang_thai=1 limit 1");
        return new { bill = h, lines, done, voucher = v, offer = tpl };
    }

    public async Task<object> Submit(ReviewReq r)
    {
        if (r.SoSaoChung is < 1 or > 5) throw new AppEx("Vui lòng chọn số sao đánh giá");
        var voucher = await db.Tx(async s =>
        {
            var h = await s.One("select ma_hoa_don, ngay_lap from hoa_don where qr_token=@t and trang_thai='Đã thanh toán' for update", new { t = r.Token }) ?? throw new AppEx("Mã QR không hợp lệ", 404);
            var id = (string)h["ma_hoa_don"]!;
            if (await s.Scalar<long>("select count(*) from danh_gia where ma_hoa_don=@i", new { i = id }) > 0) throw new AppEx("Hóa đơn này đã được đánh giá");
            if (((DateTime)h["ngay_lap"]!) < DateTime.UtcNow.AddHours(7).AddDays(-30)) throw new AppEx("Mã QR đã hết hạn (30 ngày)");
            var ten = string.IsNullOrWhiteSpace(r.TenKhach) ? "Khách" : r.TenKhach.Trim()[..Math.Min(r.TenKhach.Trim().Length, 60)];
            var nd = string.IsNullOrWhiteSpace(r.NoiDung) ? null : r.NoiDung.Trim()[..Math.Min(r.NoiDung.Trim().Length, 500)];
            await s.Exec("insert into danh_gia(ma_hoa_don,ma_mon,so_sao,noi_dung,ten_khach) values(@i,null,@s,@n,@t)", new { i = id, s = r.SoSaoChung, n = nd, t = ten });
            foreach (var x in (r.Ratings ?? []).Where(x => x.SoSao is >= 1 and <= 5 && x.MaMon != null))
                await s.Exec("insert into danh_gia(ma_hoa_don,ma_mon,so_sao,ten_khach) select @i,@m,@s,@t where exists(select 1 from chi_tiet_hoa_don where ma_hoa_don=@i and ma_mon=@m)", new { i = id, m = x.MaMon, s = x.SoSao, t = ten });

            var tpl = await s.One("select ma_khuyen_mai, loai_giam, gia_tri_giam from khuyen_mai where loai_ap_dung='QR' and trang_thai=1 limit 1");
            if (tpl == null) return null;
            var code = "JC" + RandomNumberGenerator.GetString("ABCDEFGHJKLMNPQRSTUVWXYZ23456789", 6);
            await s.Exec("insert into voucher_phat_hanh(ma_voucher,ma_khuyen_mai,ma_hoa_don,loai_giam,gia_tri_giam,het_han) values(@c,@k,@i,@l,@g,@e)",
                new { c = code, k = tpl["ma_khuyen_mai"], i = id, l = tpl["loai_giam"], g = tpl["gia_tri_giam"], e = Vn.Today.AddDays(30) });
            return (object?)new { ma_voucher = code, loai_giam = tpl["loai_giam"], gia_tri_giam = tpl["gia_tri_giam"], het_han = Vn.Today.AddDays(30).ToString("yyyy-MM-dd") };
        });
        hub.Publish("review");
        return new { ok = true, voucher };
    }
}
