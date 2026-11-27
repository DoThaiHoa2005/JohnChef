namespace JohnChef.DTO;

public record OrderItem(string MaMon, int SoLuong, string? GhiChu);
public record OrderReq(string? ClientId, string MaBan, List<OrderItem> Items);
public record LineReq(string MaHoaDon, string MaMon, int SoLuong);
public record StatusReq(string MaHoaDon, string MaMon, string TrangThai);
public record PayReq(string? ClientId, string MaHoaDon, string PhuongThuc, string? Voucher, string? KhPhone, string? KhTen);
public record VoucherReq(string MaHoaDon, string? Code, string? KhPhone);
public record ReserveReq(string MaBan, string TenKhach, string? Sdt, string GioDen, int SoNguoi, string? GhiChu);
public record BanStatusReq(string MaBan, string TrangThai, int? MaDat);
public record RecipeLine(string MaNguyenLieu, decimal DinhLuong, string DonViTinh, decimal HaoHut);
public record ItemReq(string? MaMon, string MaLoai, string TenMon, decimal GiaBan, string? MoTa, string? HinhAnh, int TrangThai, List<RecipeLine>? Recipe);
public record ReceiptLine(string MaNguyenLieu, decimal SoLuong, decimal DonGia);
public record ReceiptReq(string MaNcc, string? NgayNhap, string? GhiChu, List<ReceiptLine> Lines);
public record Rating(string? MaMon, int SoSao);
public record ReviewReq(string Token, List<Rating>? Ratings, int SoSaoChung, string? NoiDung, string? TenKhach);
public record LoginVm(string? Username, string? Password, string? ReturnUrl, string? Error);

public record MenuVm(List<Dictionary<string, object?>> Cats, List<Dictionary<string, object?>> Items);

public record PublicBookingItem(string MaMon, int SoLuong);
public record PublicBookingReq(string Ten, string Sdt, string GioDen, int SoNguoi, string? GhiChu, List<PublicBookingItem>? Items, string? Website);
