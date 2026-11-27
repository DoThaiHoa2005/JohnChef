using System.Globalization;
using System.Security.Cryptography;
using JohnChef.DAO;
using JohnChef.DTO;
using Microsoft.Extensions.Caching.Memory;

namespace JohnChef.BUS;

/// <summary>BUS: nghiệp vụ bàn - order - bếp - thanh toán - voucher.</summary>
public class PosService(Db db, EventHub hub, IMemoryCache cache)
{
    public const string Open = "Đang phục vụ", Paid = "Đã thanh toán", Canceled = "Đã hủy";
    const string FACTOR = "(case when ct.don_vi_tinh in ('g','ml') and nl.don_vi_tinh in ('kg','l') then 1000.0 else 1.0 end)";
    const string LINES = @"select d.ma_mon, m.ten_mon, m.hinh_anh, d.so_luong, d.don_gia, d.thanh_tien, d.trang_thai, d.ghi_chu, d.ngay_goi
        from chi_tiet_hoa_don d join mon_an m on m.ma_mon=d.ma_mon where d.ma_hoa_don=@id order by d.ngay_goi, m.ten_mon";

    // ---------- Thực đơn (cache trong RAM) ----------
    public async Task<MenuVm> Menu()
    {
        if (cache.TryGetValue("menu", out MenuVm? hit) && hit != null) return hit;
        var cats = await db.Q("select ma_loai_sp, ten_loai_sp, icon from loai_san_pham order by ma_loai_sp");
        var items = await db.Q("select ma_mon, ma_loai, ten_mon, gia_ban, mo_ta, hinh_anh from mon_an where trang_thai=1 order by ma_loai, ma_mon");
        var r = new MenuVm(cats, items);
        cache.Set("menu", r, TimeSpan.FromMinutes(10));
        return r;
    }

    // ---------- Bàn ----------
    public Task<List<Row>> Tables() => db.Q($@"
        select b.ma_ban, b.so_ban, b.so_cho, b.ghi_chu,
               case when h.ma_hoa_don is not null then '{Open}' else b.trang_thai end trang_thai,
               h.ma_hoa_don, coalesce(h.tong_tien,0) tong_tien, h.ngay_lap,
               coalesce(x.tong,0) so_mon, coalesce(x.cho,0) mon_cho, coalesce(x.nau,0) mon_nau, coalesce(x.ra,0) mon_ra,
               r.ma_dat, r.ten_khach dat_ten, r.so_dien_thoai dat_sdt, r.gio_den dat_gio, r.so_nguoi dat_nguoi,
               (select coalesce(sum(x.so_luong),0) from dat_ban_mon x where x.ma_dat=r.ma_dat) dat_mon, r.ghi_chu dat_ghichu,
               lp.ma_hoa_don last_hd
        from ban b
        left join hoa_don h on h.ma_ban=b.ma_ban and h.trang_thai='{Open}'
        left join lateral (select sum(so_luong) tong, sum(so_luong) filter (where trang_thai='Chờ') cho,
                  sum(so_luong) filter (where trang_thai='Đang nấu') nau, sum(so_luong) filter (where trang_thai='Đã ra') ra
                  from chi_tiet_hoa_don where ma_hoa_don=h.ma_hoa_don) x on true
        left join lateral (select * from dat_ban d where d.ma_ban=b.ma_ban and d.trang_thai='Đã đặt' order by d.gio_den limit 1) r on true
        left join lateral (select p.ma_hoa_don from hoa_don p where p.ma_ban=b.ma_ban and p.trang_thai='{Paid}' order by p.ngay_lap desc limit 1) lp on b.trang_thai='{Paid}' and h.ma_hoa_don is null
        order by nullif(regexp_replace(b.so_ban,'\D','','g'),'')::int nulls last, b.so_ban");

    public async Task<object> Order(string maBan)
    {
        var h = await db.One($@"select h.ma_hoa_don,h.ma_ban,h.ngay_lap,h.tong_tien,h.giam_gia,h.thanh_tien,h.ghi_chu,n.ho_ten ten_nv
            from hoa_don h left join nhan_vien n on n.ma_nv=h.ma_nv where h.ma_ban=@b and h.trang_thai='{Open}'", new { b = maBan });
        if (h == null) return new { bill = (object?)null, lines = new List<Row>() };
        return new { bill = h, lines = await db.Q(LINES, new { id = h["ma_hoa_don"] }) };
    }

    // ---------- Gọi món ----------
    static async Task<bool> Claim(Session s, string? clientId)
        => string.IsNullOrEmpty(clientId) || await s.Exec("insert into yeu_cau_da_xu_ly(client_id) values(@c) on conflict do nothing", new { c = clientId }) == 1;

    static Task Recalc(Session s, string id) => s.Exec(
        "update hoa_don h set tong_tien=x.t, thanh_tien=greatest(x.t-h.giam_gia,0) from (select coalesce(sum(thanh_tien),0) t from chi_tiet_hoa_don where ma_hoa_don=@id) x where h.ma_hoa_don=@id", new { id });

    static async Task<string> NewBillId(Session s)
    {
        var pre = "HD" + Vn.Today.ToString("yyMMdd");
        var n = await s.Scalar<int>("select count(*)+1 from hoa_don where ma_hoa_don like @p", new { p = pre + "%" });
        return pre + n.ToString("D3");
    }

    public async Task<object> AddItems(OrderReq r, string nv)
    {
        if (r.Items == null || r.Items.Count == 0) throw new AppEx("Chưa chọn món nào");
        var res = await db.Tx(async s =>
        {
            if (!await Claim(s, r.ClientId)) return new { ok = true, dup = true, ma_hoa_don = (string?)null };
            if (await s.One("select 1 from ban where ma_ban=@b for update", new { b = r.MaBan }) == null) throw new AppEx("Bàn không tồn tại", 404);
            var id = await s.Scalar<string>($"select ma_hoa_don from hoa_don where ma_ban=@b and trang_thai='{Open}' limit 1", new { b = r.MaBan });
            if (id == null)
            {
                await s.Exec("select pg_advisory_xact_lock(4242)");
                id = await NewBillId(s);
                await s.Exec($"insert into hoa_don(ma_hoa_don,ma_nv,ma_ban,ngay_lap,trang_thai) values(@id,@nv,@b,{Vn.NOW},'{Open}')", new { id, nv, b = r.MaBan });
                await s.Exec($"update ban set trang_thai='{Open}' where ma_ban=@b", new { b = r.MaBan });
                await s.Exec("update dat_ban set trang_thai='Đã đến' where ma_ban=@b and trang_thai='Đã đặt' and gio_den::date=" + Vn.NOW + "::date", new { b = r.MaBan });
            }
            var priceRows = await s.Q("select ma_mon, gia_ban from mon_an where trang_thai=1 and ma_mon = any(@c)", new { c = r.Items.Select(x => x.MaMon).Distinct().ToArray() });
            var prices = priceRows.ToDictionary(x => (string)x["ma_mon"]!, x => (decimal)x["gia_ban"]!);
            foreach (var it in r.Items)
            {
                if (it.SoLuong <= 0 || it.SoLuong > 99) throw new AppEx("Số lượng không hợp lệ");
                decimal? price = prices.TryGetValue(it.MaMon, out var pv) ? pv : null;
                if (price == null) throw new AppEx($"Món {it.MaMon} không còn bán");
                await s.Exec($@"insert into chi_tiet_hoa_don(ma_hoa_don,ma_mon,so_luong,don_gia,thanh_tien,trang_thai,ghi_chu,ngay_goi)
                    values(@id,@m,@q,@p,@q*@p,'Chờ',@g,{Vn.NOW})
                    on conflict(ma_hoa_don,ma_mon) do update set so_luong=chi_tiet_hoa_don.so_luong+excluded.so_luong,
                      thanh_tien=(chi_tiet_hoa_don.so_luong+excluded.so_luong)*chi_tiet_hoa_don.don_gia-chi_tiet_hoa_don.giam_gia,
                      trang_thai='Chờ', ngay_goi=excluded.ngay_goi, ghi_chu=coalesce(nullif(excluded.ghi_chu,''),chi_tiet_hoa_don.ghi_chu)",
                    new { id, m = it.MaMon, q = it.SoLuong, p = price.Value, g = string.IsNullOrWhiteSpace(it.GhiChu) ? null : it.GhiChu.Trim() });
            }
            await Recalc(s, id);
            return new { ok = true, dup = false, ma_hoa_don = (string?)id };
        });
        hub.Publish("tables"); hub.Publish("kitchen");
        return res;
    }

    public async Task SetLine(LineReq r, string role)
    {
        await db.Tx(async s =>
        {
            var h = await s.One("select trang_thai from hoa_don where ma_hoa_don=@id for update", new { id = r.MaHoaDon });
            if (h == null || (string?)h["trang_thai"] != Open) throw new AppEx("Hóa đơn không còn mở");
            var st = await s.Scalar<string>("select trang_thai from chi_tiet_hoa_don where ma_hoa_don=@id and ma_mon=@m", new { id = r.MaHoaDon, m = r.MaMon });
            if (st == null) throw new AppEx("Không tìm thấy món", 404);
            if (st != "Chờ" && role == "nhanvien") throw new AppEx("Món đã chế biến, chỉ quản lý được chỉnh sửa");
            if (r.SoLuong <= 0) await s.Exec("delete from chi_tiet_hoa_don where ma_hoa_don=@id and ma_mon=@m", new { id = r.MaHoaDon, m = r.MaMon });
            else await s.Exec("update chi_tiet_hoa_don set so_luong=@q, thanh_tien=@q*don_gia-giam_gia where ma_hoa_don=@id and ma_mon=@m", new { q = r.SoLuong, id = r.MaHoaDon, m = r.MaMon });
            await Recalc(s, r.MaHoaDon);
            return 0;
        });
        hub.Publish("tables"); hub.Publish("kitchen");
    }

    public async Task SetItemStatus(StatusReq r)
    {
        if (r.TrangThai is not ("Chờ" or "Đang nấu" or "Đã ra")) throw new AppEx("Trạng thái không hợp lệ");
        var n = await db.Exec("update chi_tiet_hoa_don set trang_thai=@t where ma_hoa_don=@id and ma_mon=@m", new { t = r.TrangThai, id = r.MaHoaDon, m = r.MaMon });
        if (n == 0) throw new AppEx("Không tìm thấy món", 404);
        hub.Publish("tables"); hub.Publish("kitchen");
    }

    public async Task<object> Kitchen()
    {
        var lines = await db.Q($@"select d.ma_hoa_don, d.ma_mon, m.ten_mon, m.hinh_anh, d.so_luong, d.trang_thai, d.ghi_chu, d.ngay_goi, b.so_ban, b.ma_ban, {Vn.NOW} as now
            from chi_tiet_hoa_don d join hoa_don h on h.ma_hoa_don=d.ma_hoa_don and h.trang_thai='{Open}'
            join mon_an m on m.ma_mon=d.ma_mon join ban b on b.ma_ban=h.ma_ban order by d.ngay_goi");
        return new { lines };
    }

    public async Task<object> KitchenCount()
    {
        var r = await db.One($@"select coalesce(sum(d.so_luong) filter (where d.trang_thai='Chờ'),0) cho,
            coalesce(sum(d.so_luong) filter (where d.trang_thai<>'Đã ra'),0) chua
            from chi_tiet_hoa_don d join hoa_don h on h.ma_hoa_don=d.ma_hoa_don and h.trang_thai='{Open}'");
        return new { cho = Convert.ToInt64(r!["cho"]), chua = Convert.ToInt64(r["chua"]) };
    }

    public async Task CancelBill(string id, string role)
    {
        await db.Tx(async s =>
        {
            var h = await s.One("select ma_ban,trang_thai from hoa_don where ma_hoa_don=@id for update", new { id });
            if (h == null || (string?)h["trang_thai"] != Open) throw new AppEx("Hóa đơn không còn mở");
            var served = await s.Scalar<long>("select count(*) from chi_tiet_hoa_don where ma_hoa_don=@id and trang_thai<>'Chờ'", new { id });
            if (served > 0 && role == "nhanvien") throw new AppEx("Đã có món chế biến, chỉ quản lý được hủy hóa đơn");
            await s.Exec($"update hoa_don set trang_thai='{Canceled}' where ma_hoa_don=@id", new { id });
            await s.Exec("update ban set trang_thai='Trống' where ma_ban=@b", new { b = h["ma_ban"] });
            return 0;
        });
        hub.Publish("tables"); hub.Publish("kitchen");
    }

    // ---------- Đặt bàn / dọn bàn ----------
    public async Task Reserve(ReserveReq r)
    {
        if (!DateTime.TryParseExact(r.GioDen, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)) throw new AppEx("Giờ đến không hợp lệ");
        if (string.IsNullOrWhiteSpace(r.TenKhach)) throw new AppEx("Nhập tên khách đặt bàn");
        await db.Tx(async s =>
        {
            await s.Exec("insert into dat_ban(ma_ban,ten_khach,so_dien_thoai,so_nguoi,gio_den,ghi_chu) values(@b,@t,@s,@n,@g,@c)",
                new { b = r.MaBan, t = r.TenKhach.Trim(), s = r.Sdt, n = Math.Max(1, r.SoNguoi), g = t, c = r.GhiChu });
            await s.Exec($"update ban set trang_thai='Đặt trước' where ma_ban=@b and trang_thai='Trống' and not exists(select 1 from hoa_don where ma_ban=@b and trang_thai='{Open}')", new { b = r.MaBan });
            return 0;
        });
        hub.Publish("tables");
    }

    // ---------- Khách tự đặt bàn + gọi món trước (trang công khai) ----------
    public async Task<object> PublicBook(PublicBookingReq r)
    {
        if (!string.IsNullOrEmpty(r.Website)) return new { ok = true, ma_dat = 0, so_ban = "", gio = "", so_mon = 0 };   // ô ẩn dành cho bot
        var ten = (r.Ten ?? "").Trim();
        var sdt = new string((r.Sdt ?? "").Where(char.IsDigit).ToArray());
        if (ten.Length < 2 || ten.Length > 100) throw new AppEx("Vui lòng nhập họ tên");
        if (sdt.Length < 9 || sdt.Length > 11) throw new AppEx("Số điện thoại không hợp lệ");
        if (r.SoNguoi < 1 || r.SoNguoi > 20) throw new AppEx("Số người từ 1 đến 20 (nhóm đông hơn vui lòng gọi hotline)");
        if (!DateTime.TryParseExact(r.GioDen, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)) throw new AppEx("Giờ đến không hợp lệ");
        var now = DateTime.UtcNow.AddHours(7);
        if (t < now.AddMinutes(30)) throw new AppEx("Vui lòng đặt trước ít nhất 30 phút");
        if (t > now.AddDays(30)) throw new AppEx("Chỉ nhận đặt bàn trong vòng 30 ngày");
        if (t.TimeOfDay < TimeSpan.FromHours(10) || t.TimeOfDay > new TimeSpan(21, 30, 0)) throw new AppEx("Nhà hàng nhận khách từ 10:00 đến 21:30");
        var items = (r.Items ?? new List<PublicBookingItem>()).Where(i => i.SoLuong > 0)
            .GroupBy(i => i.MaMon).Select(g => new { Ma = g.Key, Sl = Math.Min(99, g.Sum(x => x.SoLuong)) }).Take(40).ToList();
        var res = await db.Tx(async s =>
        {
            await s.Exec("select pg_advisory_xact_lock(4243)");
            var pending = await s.Scalar<long>("select count(*) from dat_ban where so_dien_thoai=@p and trang_thai='Đã đặt' and gio_den > " + Vn.NOW, new { p = sdt });
            if (pending >= 3) throw new AppEx("Số điện thoại này đã có 3 lượt đặt bàn đang chờ. Vui lòng gọi hotline để thay đổi.");
            var ban = await s.One($@"select b.ma_ban, b.so_ban from ban b
                where b.so_cho >= @n
                  and not exists (select 1 from dat_ban d where d.ma_ban=b.ma_ban and d.trang_thai='Đã đặt' and d.gio_den > @g - interval '2 hours' and d.gio_den < @g + interval '2 hours')
                  and (@g > {Vn.NOW} + interval '2 hours' or not exists (select 1 from hoa_don h where h.ma_ban=b.ma_ban and h.trang_thai='{Open}'))
                order by b.so_cho, b.ma_ban limit 1", new { n = r.SoNguoi, g = t });
            if (ban == null) throw new AppEx("Khung giờ này đã hết bàn phù hợp. Vui lòng chọn giờ khác hoặc gọi hotline.", 409);
            var maBan = (string)ban["ma_ban"]!;
            var ghiChu = string.IsNullOrWhiteSpace(r.GhiChu) ? "Khách đặt online" : "Khách đặt online · " + r.GhiChu.Trim();
            if (ghiChu.Length > 250) ghiChu = ghiChu.Substring(0, 250);
            var ma = await s.Scalar<int>("insert into dat_ban(ma_ban,ten_khach,so_dien_thoai,so_nguoi,gio_den,ghi_chu) values(@b,@t,@s,@n,@g,@c) returning ma_dat",
                new { b = maBan, t = ten, s = sdt, n = r.SoNguoi, g = t, c = ghiChu });
            foreach (var it in items)
            {
                var ok = await s.Scalar<long>("select count(*) from mon_an where ma_mon=@m and trang_thai=1", new { m = it.Ma });
                if (ok == 0) throw new AppEx("Có món không còn phục vụ, vui lòng tải lại trang và chọn lại");
                await s.Exec("insert into dat_ban_mon(ma_dat,ma_mon,so_luong) values(@d,@m,@q)", new { d = ma, m = it.Ma, q = it.Sl });
            }
            if (t.Date == now.Date)
                await s.Exec("update ban set trang_thai='Đặt trước' where ma_ban=@b and trang_thai='Trống'", new { b = maBan });
            return new { ok = true, ma_dat = ma, so_ban = Convert.ToString(ban["so_ban"]) ?? "", gio = t.ToString("HH:mm dd/MM/yyyy", CultureInfo.InvariantCulture), so_mon = items.Sum(x => x.Sl) };
        });
        hub.Publish("tables");
        return res;
    }

    public Task<List<Row>> BookingItems(int maDat) =>
        db.Q("select d.ma_mon, m.ten_mon, d.so_luong from dat_ban_mon d join mon_an m on m.ma_mon=d.ma_mon where d.ma_dat=@d and m.trang_thai=1 order by m.ten_mon", new { d = maDat });

    public async Task SetTable(BanStatusReq r)
    {
        await db.Tx(async s =>
        {
            if (r.MaDat != null) await s.Exec("update dat_ban set trang_thai='Đã hủy' where ma_dat=@d", new { d = r.MaDat });
            if (await s.Scalar<long>($"select count(*) from hoa_don where ma_ban=@b and trang_thai='{Open}'", new { b = r.MaBan }) > 0)
                throw new AppEx("Bàn đang có hóa đơn chưa thanh toán");
            var still = await s.Scalar<long>("select count(*) from dat_ban where ma_ban=@b and trang_thai='Đã đặt'", new { b = r.MaBan });
            var st = r.TrangThai == "Trống" && still > 0 ? "Đặt trước" : r.TrangThai;
            await s.Exec("update ban set trang_thai=@t where ma_ban=@b", new { t = st, b = r.MaBan });
            return 0;
        });
        hub.Publish("tables");
    }

    // ---------- Voucher ----------
    public static DateOnly ToDate(object? o) => o switch { DateOnly d => d, DateTime t => DateOnly.FromDateTime(t), _ => default };
    record Disc(decimal Amount, string? Kind, string? Code, string? Label);

    static async Task<Disc> Discount(Session s, string? code, string maHoaDon, string? maKh)
    {
        code = code?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code)) return new(0, null, null, null);
        var lines = await s.Q("select ma_mon, thanh_tien from chi_tiet_hoa_don where ma_hoa_don=@id", new { id = maHoaDon });
        var total = lines.Sum(l => (decimal)l["thanh_tien"]!);
        string loai; decimal val; string kind; string label; decimal basis = total;

        var v = await s.One($"select * from voucher_phat_hanh where upper(ma_voucher)=@c", new { c = code });
        if (v != null)
        {
            if (Convert.ToInt32(v["da_dung"]) == 1) throw new AppEx("Voucher đã được sử dụng");
            if (ToDate(v["het_han"]) < Vn.Today) throw new AppEx("Voucher đã hết hạn");
            loai = (string)v["loai_giam"]!; val = (decimal)v["gia_tri_giam"]!; kind = "QR"; label = "Voucher QR " + code;
        }
        else
        {
            var k = await s.One($@"select * from khuyen_mai where upper(ma_khuyen_mai)=@c and loai_ap_dung='CODE' and trang_thai=1
                 and (ngay_bat_dau is null or ngay_bat_dau<={Vn.NOW}::date) and (ngay_ket_thuc is null or ngay_ket_thuc>={Vn.NOW}::date)", new { c = code });
            if (k == null) throw new AppEx("Mã không hợp lệ hoặc đã hết hạn");
            if (maKh != null && await s.Scalar<long>("select count(*) from ct_km_khach_hang where ma_km=@c and ma_khach_hang=@k", new { c = (string)k["ma_khuyen_mai"]!, k = maKh }) > 0)
                throw new AppEx("Khách hàng này đã dùng mã");
            var only = await s.Q("select ma_mon from khuyen_mai_san_pham where ma_km=@c and trang_thai=1", new { c = (string)k["ma_khuyen_mai"]! });
            if (only.Count > 0)
            {
                var set = only.Select(o => (string)o["ma_mon"]!).ToHashSet();
                basis = lines.Where(l => set.Contains((string)l["ma_mon"]!)).Sum(l => (decimal)l["thanh_tien"]!);
                if (basis <= 0) throw new AppEx("Mã chỉ áp dụng cho một số món, hóa đơn chưa có món phù hợp");
            }
            loai = (string)k["loai_giam"]!; val = (decimal)k["gia_tri_giam"]!; kind = "CODE"; label = (string)k["ten_khuyen_mai"]!;
        }
        var amt = loai == "phantram" ? Math.Round(basis * val / 100m, 0) : Math.Min(val, basis);
        amt = Math.Min(amt, total);
        return new(amt, kind, code, label);
    }

    public async Task<object> CheckVoucher(VoucherReq r)
    {
        var d = await db.Tx(async s =>
        {
            string? kh = null;
            if (!string.IsNullOrWhiteSpace(r.KhPhone)) kh = await s.Scalar<string>("select ma_khach_hang from khach_hang where so_dien_thoai=@p limit 1", new { p = r.KhPhone.Trim() });
            return await Discount(s, r.Code, r.MaHoaDon, kh);
        });
        return new { ok = true, giam = d.Amount, label = d.Label, kind = d.Kind };
    }

    public async Task<object?> FindCustomer(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return null;
        return await db.One("select ma_khach_hang, ten_khach_hang, diem_tich_luy from khach_hang where so_dien_thoai=@p limit 1", new { p = phone.Trim() });
    }

    // ---------- Thanh toán ----------
    public async Task<object> Pay(PayReq r, string nv)
    {
        if (r.PhuongThuc is not ("Tiền mặt" or "Chuyển khoản" or "Thẻ")) throw new AppEx("Chọn phương thức thanh toán");
        var res = await db.Tx(async s =>
        {
            var dupClaim = !await Claim(s, r.ClientId);
            var h = await s.One("select * from hoa_don where ma_hoa_don=@id for update", new { id = r.MaHoaDon }) ?? throw new AppEx("Không tìm thấy hóa đơn", 404);
            if ((string)h["trang_thai"]! == Paid || dupClaim)
                return new { ok = true, dup = true, ma_hoa_don = r.MaHoaDon, tong = (decimal)h["tong_tien"]!, giam = (decimal)h["giam_gia"]!, thanh_tien = (decimal)h["thanh_tien"]!, phuong_thuc = (string?)h["phuong_thuc_thanh_toan"], qr_token = (string?)h["qr_token"] };
            if ((string)h["trang_thai"]! != Open) throw new AppEx("Hóa đơn đã bị hủy");
            var tong = await s.Scalar<decimal>("select coalesce(sum(thanh_tien),0) from chi_tiet_hoa_don where ma_hoa_don=@id", new { id = r.MaHoaDon });
            if (tong <= 0) throw new AppEx("Hóa đơn chưa có món");

            string? kh = null;
            if (!string.IsNullOrWhiteSpace(r.KhPhone))
            {
                var phone = new string(r.KhPhone.Where(char.IsDigit).ToArray());
                kh = await s.Scalar<string>("select ma_khach_hang from khach_hang where so_dien_thoai=@p limit 1", new { p = phone });
                if (kh == null)
                {
                    kh = await s.NextId("khach_hang", "ma_khach_hang", "KH");
                    await s.Exec("insert into khach_hang(ma_khach_hang,ten_khach_hang,so_dien_thoai) values(@k,@t,@p)", new { k = kh, t = string.IsNullOrWhiteSpace(r.KhTen) ? "Khách " + phone : r.KhTen.Trim(), p = phone });
                }
            }
            var d = await Discount(s, r.Voucher, r.MaHoaDon, kh);
            var thanh = Math.Max(tong - d.Amount, 0);
            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
            var note = d.Code != null ? $"Voucher {d.Code}" : null;
            await s.Exec($@"update hoa_don set tong_tien=@t, giam_gia=@g, thanh_tien=@th, phuong_thuc_thanh_toan=@m, trang_thai='{Paid}', ma_khach_hang=@k, qr_token=@q,
                    ghi_chu=coalesce(@n, ghi_chu), ma_nv=coalesce(ma_nv,@nv) where ma_hoa_don=@id",
                new { t = tong, g = d.Amount, th = thanh, m = r.PhuongThuc, k = kh, q = token, n = note, nv, id = r.MaHoaDon });
            await s.Exec($"insert into phieu_thanh_toan(ma_pt,ma_hoa_don,phuong_thuc,so_tien,ngay_thanh_toan) values(@p,@id,@m,@a,{Vn.NOW}) on conflict do nothing",
                new { p = "PT" + r.MaHoaDon, id = r.MaHoaDon, m = r.PhuongThuc, a = thanh });
            if (d.Kind == "QR") await s.Exec($"update voucher_phat_hanh set da_dung=1, ngay_dung={Vn.NOW}, ma_hoa_don_dung=@h where upper(ma_voucher)=@c", new { c = d.Code, h = r.MaHoaDon });
            if (d.Kind == "CODE" && kh != null) await s.Exec($"insert into ct_km_khach_hang(ma_km,ma_khach_hang,gia_tri_ap_dung,ngay_ap_dung) values(@c,@k,@a,{Vn.NOW}::date) on conflict do nothing", new { c = d.Code, k = kh, a = d.Amount });
            if (kh != null) await s.Exec("update khach_hang set diem_tich_luy=diem_tich_luy+@p where ma_khach_hang=@k", new { p = (int)(thanh / 10000m), k = kh });

            // Trừ kho theo công thức món
            await s.Exec($@"update nguyen_lieu n set so_luong_ton=greatest(n.so_luong_ton-u.used,0) from (
                select ct.ma_nguyen_lieu, sum(d.so_luong*ct.dinh_luong/{FACTOR}*(1+ct.hao_hut/100)) used
                from chi_tiet_hoa_don d join cong_thuc_mon ct on ct.ma_mon=d.ma_mon join nguyen_lieu nl on nl.ma_nguyen_lieu=ct.ma_nguyen_lieu
                where d.ma_hoa_don=@id group by 1) u where n.ma_nguyen_lieu=u.ma_nguyen_lieu", new { id = r.MaHoaDon });
            await s.Exec($"update ban set trang_thai='{Paid}' where ma_ban=@b", new { b = h["ma_ban"] });
            await s.Exec("update chi_tiet_hoa_don set trang_thai='Đã ra' where ma_hoa_don=@id", new { id = r.MaHoaDon });

            // Tổng hợp doanh thu theo ngày (bảng DOANH_THU / CT_DOANH_THU)
            var day = ToDate(h["ngay_lap"]); var dt = "DT" + day.ToString("yyyyMMdd");
            await s.Exec(@"insert into doanh_thu(ma_doanh_thu,ngay,tong_doanh_thu,so_don_hang) values(@d,@n,@t,1)
                on conflict(ma_doanh_thu) do update set tong_doanh_thu=doanh_thu.tong_doanh_thu+excluded.tong_doanh_thu, so_don_hang=doanh_thu.so_don_hang+1", new { d = dt, n = day, t = thanh });
            await s.Exec(@"insert into ct_doanh_thu(ma_doanh_thu,ma_mon,so_luong,doanh_thu) select @d, ma_mon, so_luong, thanh_tien from chi_tiet_hoa_don where ma_hoa_don=@id
                on conflict(ma_doanh_thu,ma_mon) do update set so_luong=ct_doanh_thu.so_luong+excluded.so_luong, doanh_thu=ct_doanh_thu.doanh_thu+excluded.doanh_thu", new { d = dt, id = r.MaHoaDon });
            return new { ok = true, dup = false, ma_hoa_don = r.MaHoaDon, tong, giam = d.Amount, thanh_tien = thanh, phuong_thuc = (string?)r.PhuongThuc, qr_token = (string?)token };
        });
        hub.Publish("tables"); hub.Publish("kitchen"); hub.Publish("dashboard");
        return res;
    }
}
