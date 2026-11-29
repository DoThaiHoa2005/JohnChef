using System.Globalization;
using System.Text.Json.Serialization;

namespace JohnChef.Mobile.DTO;

public sealed record AuthUser(string Id, string Name, string Role)
{
    public bool IsManager => Role is "admin" or "quanly";
    public string RoleVi => Role switch
    {
        "admin" => "Quản trị viên",
        "quanly" => "Quản lý",
        _ => "Nhân viên"
    };
    public string Initial => string.IsNullOrWhiteSpace(Name) ? "U" : Name.Trim().Split(' ').Last()[0].ToString().ToUpperInvariant();
}

public sealed class MenuCategoryDto
{
    [JsonPropertyName("ma_loai_sp")] public string MaLoaiSp { get; set; } = "";
    [JsonPropertyName("ten_loai_sp")] public string TenLoaiSp { get; set; } = "";
    [JsonPropertyName("icon")] public string? Icon { get; set; }
}

public sealed class MenuItemDto
{
    [JsonPropertyName("ma_mon")] public string MaMon { get; set; } = "";
    [JsonPropertyName("ma_loai")] public string MaLoai { get; set; } = "";
    [JsonPropertyName("ten_mon")] public string TenMon { get; set; } = "";
    [JsonPropertyName("gia_ban")] public decimal GiaBan { get; set; }
    [JsonPropertyName("mo_ta")] public string? MoTa { get; set; }
    [JsonPropertyName("hinh_anh")] public string? HinhAnh { get; set; }

    [JsonIgnore] public string PriceText => FormatMoney(GiaBan);

    public static string FormatMoney(decimal v)
        => v.ToString("N0", CultureInfo.InvariantCulture).Replace(",", ".") + "đ";
}

public sealed class PublicMenuResponse
{
    [JsonPropertyName("cats")] public List<MenuCategoryDto> Cats { get; set; } = [];
    [JsonPropertyName("items")] public List<MenuItemDto> Items { get; set; } = [];
}

public sealed class TableDto
{
    [JsonPropertyName("ma_ban")] public string MaBan { get; set; } = "";
    [JsonPropertyName("so_ban")] public string SoBan { get; set; } = "";
    [JsonPropertyName("so_cho")] public int SoCho { get; set; }
    [JsonPropertyName("trang_thai")] public string TrangThai { get; set; } = "Trống";
    [JsonPropertyName("ma_hoa_don")] public string? MaHoaDon { get; set; }
    [JsonPropertyName("tong_tien")] public decimal TongTien { get; set; }
    [JsonPropertyName("so_mon")] public int SoMon { get; set; }
    [JsonPropertyName("mon_cho")] public int MonCho { get; set; }
    [JsonPropertyName("mon_nau")] public int MonNau { get; set; }
    [JsonPropertyName("mon_ra")] public int MonRa { get; set; }
    [JsonPropertyName("dat_ten")] public string? DatTen { get; set; }
    [JsonPropertyName("dat_sdt")] public string? DatSdt { get; set; }
    [JsonPropertyName("dat_nguoi")] public int? DatNguoi { get; set; }
}

public sealed class OrderBillDto
{
    [JsonPropertyName("ma_hoa_don")] public string MaHoaDon { get; set; } = "";
    [JsonPropertyName("ma_ban")] public string MaBan { get; set; } = "";
    [JsonPropertyName("tong_tien")] public decimal TongTien { get; set; }
    [JsonPropertyName("giam_gia")] public decimal GiamGia { get; set; }
    [JsonPropertyName("thanh_tien")] public decimal ThanhTien { get; set; }
    [JsonPropertyName("ten_nv")] public string? TenNv { get; set; }
}

public sealed class OrderLineDto
{
    [JsonPropertyName("ma_mon")] public string MaMon { get; set; } = "";
    [JsonPropertyName("ten_mon")] public string TenMon { get; set; } = "";
    [JsonPropertyName("so_luong")] public int SoLuong { get; set; }
    [JsonPropertyName("don_gia")] public decimal DonGia { get; set; }
    [JsonPropertyName("thanh_tien")] public decimal ThanhTien { get; set; }
    [JsonPropertyName("trang_thai")] public string TrangThai { get; set; } = "Chờ";
    [JsonPropertyName("ghi_chu")] public string? GhiChu { get; set; }
}

public sealed class OrderResponse
{
    [JsonPropertyName("bill")] public OrderBillDto? Bill { get; set; }
    [JsonPropertyName("lines")] public List<OrderLineDto> Lines { get; set; } = [];
}

public sealed class KitchenItemDto
{
    [JsonPropertyName("ma_hoa_don")] public string MaHoaDon { get; set; } = "";
    [JsonPropertyName("so_ban")] public string SoBan { get; set; } = "";
    [JsonPropertyName("ma_mon")] public string MaMon { get; set; } = "";
    [JsonPropertyName("ten_mon")] public string TenMon { get; set; } = "";
    [JsonPropertyName("so_luong")] public int SoLuong { get; set; }
    [JsonPropertyName("trang_thai")] public string TrangThai { get; set; } = "Chờ";
    [JsonPropertyName("ghi_chu")] public string? GhiChu { get; set; }
    [JsonPropertyName("ngay_goi")] public DateTime? NgayGoi { get; set; }
}

public sealed class InvoiceDto
{
    [JsonPropertyName("ma_hoa_don")] public string MaHoaDon { get; set; } = "";
    [JsonPropertyName("ngay_lap")] public DateTime NgayLap { get; set; }
    [JsonPropertyName("so_ban")] public string? SoBan { get; set; }
    [JsonPropertyName("ten_nv")] public string? TenNv { get; set; }
    [JsonPropertyName("ten_khach_hang")] public string? TenKhachHang { get; set; }
    [JsonPropertyName("tong_tien")] public decimal TongTien { get; set; }
    [JsonPropertyName("giam_gia")] public decimal GiamGia { get; set; }
    [JsonPropertyName("thanh_tien")] public decimal ThanhTien { get; set; }
    [JsonPropertyName("phuong_thuc_thanh_toan")] public string? PhuongThuc { get; set; }
    [JsonPropertyName("trang_thai")] public string TrangThai { get; set; } = "";
}

public sealed class HomeStatsTables
{
    [JsonPropertyName("total")] public int Total { get; set; }
    [JsonPropertyName("busy")] public int Busy { get; set; }
    [JsonPropertyName("reserved")] public int Reserved { get; set; }
    [JsonPropertyName("dirty")] public int Dirty { get; set; }
}

public sealed class HomeStatsKitchen
{
    [JsonPropertyName("cho")] public int Cho { get; set; }
    [JsonPropertyName("nau")] public int Nau { get; set; }
    [JsonPropertyName("ra")] public int Ra { get; set; }
}

public sealed class HomeTodayDto
{
    [JsonPropertyName("bills")] public int Bills { get; set; }
    [JsonPropertyName("revenue")] public decimal Revenue { get; set; }
}

public sealed class HomeTopDishDto
{
    [JsonPropertyName("ma_mon")] public string MaMon { get; set; } = "";
    [JsonPropertyName("ten_mon")] public string TenMon { get; set; } = "";
    [JsonPropertyName("hinh_anh")] public string? HinhAnh { get; set; }
    [JsonPropertyName("gia_ban")] public decimal GiaBan { get; set; }
    [JsonPropertyName("qty")] public int Qty { get; set; }
    [JsonPropertyName("avg")] public decimal? Avg { get; set; }
}

public sealed class HomePromoDto
{
    [JsonPropertyName("ma_khuyen_mai")] public string MaKhuyenMai { get; set; } = "";
    [JsonPropertyName("ten_khuyen_mai")] public string TenKhuyenMai { get; set; } = "";
    [JsonPropertyName("loai_giam")] public string LoaiGiam { get; set; } = "";
    [JsonPropertyName("gia_tri_giam")] public decimal GiaTriGiam { get; set; }
}

public sealed class HomeResponse
{
    [JsonPropertyName("top")] public List<HomeTopDishDto> Top { get; set; } = [];
    [JsonPropertyName("promo")] public HomePromoDto? Promo { get; set; }
    [JsonPropertyName("tables")] public HomeStatsTables? Tables { get; set; }
    [JsonPropertyName("kitchen")] public HomeStatsKitchen? Kitchen { get; set; }
    [JsonPropertyName("today")] public HomeTodayDto? Today { get; set; }
}
