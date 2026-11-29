using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.GUI;

public partial class OrderPage : ContentPage
{
    readonly TableDto _table;
    OrderBillDto? _bill;
    List<MenuPickerVm> _menu = [];
    bool _showMenu;

    public OrderPage(TableDto table)
    {
        InitializeComponent();
        _table = table;
        TitleLbl.Text = $"Bàn {table.SoBan} ({table.SoCho} chỗ)";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadOrderAsync();
    }

    async Task LoadOrderAsync()
    {
        try
        {
            var res = await ApiClient.Shared.GetAsync<OrderResponse>($"/api/pos/order/{_table.MaBan}");
            _bill = res?.Bill;
            var lines = res?.Lines ?? [];
            LinesList.ItemsSource = lines.Select(x => new LineVm(x, ApiClient.Shared.ResolveImageUrl(x.HinhAnh))).ToList();

            if (_bill != null)
            {
                SubLbl.Text = $"HĐ: {_bill.MaHoaDon} · NV: {_bill.TenNv ?? "—"}";
                TotalLbl.Text = MenuItemDto.FormatMoney(_bill.ThanhTien);
                PayBtn.IsEnabled = lines.Count > 0;
            }
            else
            {
                SubLbl.Text = "Chưa có hóa đơn";
                TotalLbl.Text = "0đ";
                PayBtn.IsEnabled = false;
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi", ex.Message, "Đóng");
        }
    }

    async void OnToggleMenu(object? sender, EventArgs e)
    {
        _showMenu = !_showMenu;
        LinesList.IsVisible = !_showMenu;
        MenuPickerHost.IsVisible = _showMenu;
        ModeBtn.Text = _showMenu ? "Xem hóa đơn" : "+ Gọi món";

        if (_showMenu && _menu.Count == 0)
        {
            var data = await ApiClient.Shared.GetAsync<PublicMenuResponse>("/api/pos/menu");
            _menu = (data?.Items ?? []).Select(x => new MenuPickerVm(x, ApiClient.Shared.ResolveImageUrl(x.HinhAnh))).ToList();
            MenuPickerList.ItemsSource = _menu;
        }
    }

    void OnSearchChanged(object? sender, TextChangedEventArgs e)
    {
        var q = (e.NewTextValue ?? "").Trim();
        MenuPickerList.ItemsSource = string.IsNullOrEmpty(q)
            ? _menu
            : _menu.Where(m => m.TenMon.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    async void OnAddDish(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: MenuPickerVm item }) return;
        try
        {
            await ApiClient.Shared.PostAsync("/api/pos/order", new
            {
                maBan = _table.MaBan,
                clientId = Guid.NewGuid().ToString("N"),
                items = new[] { new { maMon = item.MaMon, soLuong = 1, ghiChu = (string?)null } }
            });
            await LoadOrderAsync();
            await DisplayAlert("Đã thêm", $"Đã gọi 1x {item.TenMon}", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Không thêm được món", ex.Message, "Đóng");
        }
    }

    async void OnIncLine(object? sender, EventArgs e) => await UpdateLine(sender, +1);
    async void OnDecLine(object? sender, EventArgs e) => await UpdateLine(sender, -1);

    async Task UpdateLine(object? sender, int delta)
    {
        if (_bill == null || sender is not Button { CommandParameter: LineVm line }) return;
        try
        {
            await ApiClient.Shared.PostAsync("/api/pos/line", new
            {
                maHoaDon = _bill.MaHoaDon,
                maMon = line.MaMon,
                soLuong = Math.Max(0, line.SoLuong + delta)
            });
            await LoadOrderAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Không sửa được", ex.Message, "Đóng");
        }
    }

    async void OnPayClicked(object? sender, EventArgs e)
    {
        if (_bill == null) return;
        var method = await DisplayActionSheet($"Thanh toán {TotalLbl.Text}", "Hủy", null, "Tiền mặt", "Chuyển khoản", "Thẻ");
        if (string.IsNullOrEmpty(method) || method == "Hủy") return;

        try
        {
            await ApiClient.Shared.PostAsync("/api/pos/pay", new
            {
                maHoaDon = _bill.MaHoaDon,
                phuongThuc = method,
                clientId = Guid.NewGuid().ToString("N")
            });
            await DisplayAlert("Thanh toán thành công", $"Đã thanh toán {_bill.MaHoaDon} bằng {method}.", "Đóng");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi thanh toán", ex.Message, "Đóng");
        }
    }

    async void OnBack(object? sender, EventArgs e) => await Navigation.PopAsync();

    public sealed class LineVm(OrderLineDto d, string url)
    {
        public string MaMon => d.MaMon;
        public string TenMon => d.TenMon;
        public int SoLuong => d.SoLuong;
        public string TrangThai => d.TrangThai;
        public string QtyText => $"{d.SoLuong} x {MenuItemDto.FormatMoney(d.DonGia)}";
        public string LineTotal => MenuItemDto.FormatMoney(d.ThanhTien);
        public string ImageUrl => url;
        public bool HasImage => !string.IsNullOrWhiteSpace(url);
        public bool NoImage => string.IsNullOrWhiteSpace(url);
    }

    public sealed class MenuPickerVm(MenuItemDto d, string url)
    {
        public string MaMon => d.MaMon;
        public string TenMon => d.TenMon;
        public string PriceText => d.PriceText;
        public string ImageUrl => url;
        public bool HasImage => !string.IsNullOrWhiteSpace(url);
        public bool NoImage => string.IsNullOrWhiteSpace(url);
    }
}
