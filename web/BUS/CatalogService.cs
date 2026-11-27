using System.Globalization;
using JohnChef.DAO;
using JohnChef.DTO;
using Microsoft.Extensions.Caching.Memory;

namespace JohnChef.BUS;

/// <summary>BUS: thực đơn, công thức món, nhập hàng.</summary>
public class CatalogService(Db db, IMemoryCache cache, EventHub hub)
{
    const string FACTOR = "(case when ct.don_vi_tinh in ('g','ml') and nl.don_vi_tinh in ('kg','l') then 1000.0 else 1.0 end)";

    // ---------- Món ăn + công thức ----------
    public Task<List<Row>> Items() => db.Q($@"
        select m.ma_mon, m.ma_loai, l.ten_loai_sp, m.ten_mon, m.gia_ban, m.mo_ta, m.hinh_anh, m.trang_thai,
               round(coalesce(c.cost,0),2) gia_von, (select count(*) from cong_thuc_mon where ma_mon=m.ma_mon) so_nl
        from mon_an m left join loai_san_pham l on l.ma_loai_sp=m.ma_loai
        left join (select ct.ma_mon, round(sum(ct.dinh_luong/{FACTOR}*(1+ct.hao_hut/100.0)*nl.gia_nhap),2) cost
                   from cong_thuc_mon ct join nguyen_lieu nl on nl.ma_nguyen_lieu=ct.ma_nguyen_lieu group by 1) c on c.ma_mon=m.ma_mon
        order by m.ma_loai, m.ma_mon");

    public async Task<object> Item(string ma)
    {
        var m = await db.One("select * from mon_an where ma_mon=@m", new { m = ma }) ?? throw new AppEx("Không tìm thấy món", 404);
        var rc = await db.Q(@"select ct.ma_nguyen_lieu, nl.ten_nguyen_lieu, ct.dinh_luong, ct.don_vi_tinh, ct.hao_hut, nl.don_vi_tinh dv_kho, nl.gia_nhap
            from cong_thuc_mon ct join nguyen_lieu nl on nl.ma_nguyen_lieu=ct.ma_nguyen_lieu where ct.ma_mon=@m order by nl.ten_nguyen_lieu", new { m = ma });
        return new { item = m, recipe = rc };
    }

    public async Task<object> SaveItem(ItemReq r)
    {
        if (string.IsNullOrWhiteSpace(r.TenMon)) throw new AppEx("Nhập tên món");
        if (r.GiaBan < 0) throw new AppEx("Giá bán không hợp lệ");
        var id = await db.Tx(async s =>
        {
            var ma = r.MaMon;
            var isNew = string.IsNullOrEmpty(ma);
            if (isNew)
            {
                ma = await s.NextId("mon_an", "ma_mon", "M");
                await s.Exec("insert into mon_an(ma_mon,ma_loai,ten_mon,gia_ban,mo_ta,hinh_anh,trang_thai) values(@m,@l,@t,@g,@d,@h,@s)",
                    new { m = ma, l = r.MaLoai, t = r.TenMon.Trim(), g = r.GiaBan, d = r.MoTa, h = r.HinhAnh, s = r.TrangThai });
            }
            else
            {
                var n = await s.Exec("update mon_an set ma_loai=@l,ten_mon=@t,gia_ban=@g,mo_ta=@d,hinh_anh=@h,trang_thai=@s where ma_mon=@m",
                    new { m = ma, l = r.MaLoai, t = r.TenMon.Trim(), g = r.GiaBan, d = r.MoTa, h = r.HinhAnh, s = r.TrangThai });
                if (n == 0) throw new AppEx("Không tìm thấy món", 404);
            }
            if (r.Recipe != null)
            {
                await s.Exec("delete from cong_thuc_mon where ma_mon=@m", new { m = ma });
                foreach (var l in r.Recipe.GroupBy(x => x.MaNguyenLieu).Select(g => g.First()))
                {
                    if (l.DinhLuong <= 0) continue;
                    await s.Exec("insert into cong_thuc_mon(ma_mon,ma_nguyen_lieu,dinh_luong,don_vi_tinh,hao_hut) values(@m,@n,@d,@u,@h)",
                        new { m = ma, n = l.MaNguyenLieu, d = l.DinhLuong, u = l.DonViTinh, h = Math.Clamp(l.HaoHut, 0, 100) });
                }
            }
            return ma!;
        });
        cache.Remove("menu"); hub.Publish("menu");
        return new { ok = true, id };
    }

    public async Task<object> DeleteItem(string ma)
    {
        var used = await db.Scalar<long>("select count(*) from chi_tiet_hoa_don where ma_mon=@m", new { m = ma });
        if (used > 0) { await db.Exec("update mon_an set trang_thai=0 where ma_mon=@m", new { m = ma }); cache.Remove("menu"); hub.Publish("menu"); return new { ok = true, hidden = true }; }
        await db.Exec("delete from mon_an where ma_mon=@m", new { m = ma });
        cache.Remove("menu"); hub.Publish("menu");
        return new { ok = true, hidden = false };
    }

    // ---------- Nhập hàng ----------
    public Task<List<Row>> Receipts(string? q) => db.Q(@"select p.ma_phieu_nhap, p.ngay_nhap, p.tong_tien, p.trang_thai, p.ghi_chu, n.ten_ncc,
            (select count(*) from ct_phieu_nhap where ma_phieu_nhap=p.ma_phieu_nhap) so_dong
        from phieu_nhap p left join nha_cung_cap n on n.ma_ncc=p.ma_nha_cung_cap
        where (@q::text is null or p.ma_phieu_nhap ilike @q or n.ten_ncc ilike @q) order by p.ngay_nhap desc, p.ma_phieu_nhap desc limit 300",
        new { q = string.IsNullOrWhiteSpace(q) ? null : "%" + q.Trim() + "%" });

    public async Task<object> Receipt(string id)
    {
        var h = await db.One("select p.*, n.ten_ncc from phieu_nhap p left join nha_cung_cap n on n.ma_ncc=p.ma_nha_cung_cap where p.ma_phieu_nhap=@i", new { i = id }) ?? throw new AppEx("Không tìm thấy phiếu", 404);
        var l = await db.Q("select c.*, nl.ten_nguyen_lieu, nl.don_vi_tinh from ct_phieu_nhap c join nguyen_lieu nl on nl.ma_nguyen_lieu=c.ma_nguyen_lieu where c.ma_phieu_nhap=@i order by nl.ten_nguyen_lieu", new { i = id });
        return new { phieu = h, lines = l };
    }

    public async Task<object> SaveReceipt(ReceiptReq r)
    {
        if (r.Lines == null || r.Lines.Count == 0) throw new AppEx("Phiếu nhập chưa có nguyên liệu");
        if (!DateOnly.TryParse(r.NgayNhap, CultureInfo.InvariantCulture, out var ngay)) ngay = Vn.Today;
        var newId = await db.Tx(async s =>
        {
            var pre = "PN" + ngay.ToString("yyMMdd");
            await s.Exec("select pg_advisory_xact_lock(4243)");
            var n = await s.Scalar<int>("select count(*)+1 from phieu_nhap where ma_phieu_nhap like @p", new { p = pre + "%" });
            var pid = pre + n.ToString("D3");
            await s.Exec("insert into phieu_nhap(ma_phieu_nhap,ma_nha_cung_cap,ngay_nhap,tong_tien,ghi_chu) values(@i,@n,@d,0,@g)", new { i = pid, n = r.MaNcc, d = ngay, g = r.GhiChu });
            foreach (var l in r.Lines.GroupBy(x => x.MaNguyenLieu).Select(g => new ReceiptLine(g.Key, g.Sum(x => x.SoLuong), g.Last().DonGia)))
            {
                if (l.SoLuong <= 0 || l.DonGia < 0) throw new AppEx("Số lượng / đơn giá không hợp lệ");
                await s.Exec("insert into ct_phieu_nhap(ma_phieu_nhap,ma_nguyen_lieu,so_luong,don_gia_nhap,thanh_tien) values(@i,@n,@q,@p,@q*@p)", new { i = pid, n = l.MaNguyenLieu, q = l.SoLuong, p = l.DonGia });
                await s.Exec("update nguyen_lieu set so_luong_ton=so_luong_ton+@q, gia_nhap=@p where ma_nguyen_lieu=@n", new { q = l.SoLuong, p = l.DonGia, n = l.MaNguyenLieu });
            }
            await s.Exec("update phieu_nhap set tong_tien=(select sum(thanh_tien) from ct_phieu_nhap where ma_phieu_nhap=@i) where ma_phieu_nhap=@i", new { i = pid });
            return pid;
        });
        hub.Publish("inventory");
        return new { ok = true, id = newId };
    }

    public async Task CancelReceipt(string id)
    {
        await db.Tx(async s =>
        {
            var st = await s.Scalar<string>("select trang_thai from phieu_nhap where ma_phieu_nhap=@i for update", new { i = id }) ?? throw new AppEx("Không tìm thấy phiếu", 404);
            if (st == "Đã hủy") throw new AppEx("Phiếu đã hủy trước đó");
            await s.Exec("update nguyen_lieu n set so_luong_ton=greatest(n.so_luong_ton-c.so_luong,0) from ct_phieu_nhap c where c.ma_phieu_nhap=@i and c.ma_nguyen_lieu=n.ma_nguyen_lieu", new { i = id });
            await s.Exec("update phieu_nhap set trang_thai='Đã hủy' where ma_phieu_nhap=@i", new { i = id });
            return 0;
        });
        hub.Publish("inventory");
    }
}
