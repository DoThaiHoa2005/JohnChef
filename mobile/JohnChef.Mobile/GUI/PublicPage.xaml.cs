using System.ComponentModel;
using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.GUI;

public partial class PublicPage : ContentPage
{
    List<MenuCategoryDto> _cats = [];
    List<PublicDishVm> _allItems = [];
    readonly Dictionary<string, int> _cart = [];
    string _selectedCat = "all";

    public PublicPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_allItems.Count == 0)
            await LoadMenuAsync();
    }

    async Task LoadMenuAsync()
    {
        MenuLoading.IsVisible = MenuLoading.IsRunning = true;
        MenuErrorBox.IsVisible = false;
        try
        {
            var data = await ApiClient.Shared.GetAsync<PublicMenuResponse>("/api/public/menu");
            _cats = data?.Cats ?? [];
            _allItems = (data?.Items ?? []).Select(x => new PublicDishVm(x, ApiClient.Shared.ResolveImageUrl(x.HinhAnh))).ToList();

            var shownCats = _cats.Where(c => _allItems.Any(i => i.MaLoai == c.MaLoaiSp)).ToList();
            StatItemsLbl.Text = _allItems.Count.ToString();
            StatCatsLbl.Text = shownCats.Count.ToString();

            BuildCatTabs(shownCats);
            ApplyFilter();
        }
        catch (Exception ex)
        {
            MenuErrorLbl.Text = $"Không tải được thực đơn.\n{ex.Message}";
            MenuErrorBox.IsVisible = true;
        }
        finally
        {
            MenuLoading.IsVisible = MenuLoading.IsRunning = false;
        }
    }

    void BuildCatTabs(List<MenuCategoryDto> cats)
    {
        CatTabsHost.Children.Clear();
        CatTabsHost.Children.Add(MakeTabButton("all", $"Tất cả ({_allItems.Count})"));
        foreach (var c in cats)
        {
            var count = _allItems.Count(i => i.MaLoai == c.MaLoaiSp);
            CatTabsHost.Children.Add(MakeTabButton(c.MaLoaiSp, $"{c.TenLoaiSp} ({count})"));
        }
    }

    Button MakeTabButton(string catKey, string text)
    {
        var active = _selectedCat == catKey;
        var btn = new Button
        {
            Text = text,
            HeightRequest = 36,
            CornerRadius = 18,
            Padding = new Thickness(16, 0),
            FontSize = 13,
            FontAttributes = active ? FontAttributes.Bold : FontAttributes.None,
            BackgroundColor = active ? Color.FromArgb("#D9B868") : Color.FromArgb("#1B1712"),
            TextColor = active ? Color.FromArgb("#1A1307") : Color.FromArgb("#D9CDBB"),
            BorderColor = active ? Colors.Transparent : Color.FromArgb("#382E1C"),
            BorderWidth = active ? 0 : 1
        };
        btn.Clicked += (_, _) =>
        {
            _selectedCat = catKey;
            BuildCatTabs(_cats.Where(c => _allItems.Any(i => i.MaLoai == c.MaLoaiSp)).ToList());
            ApplyFilter();
        };
        return btn;
    }

    void ApplyFilter()
    {
        var items = _selectedCat == "all"
            ? _allItems
            : _allItems.Where(i => i.MaLoai == _selectedCat).ToList();
        BindableLayout.SetItemsSource(MenuGrid, items);
    }

    void OnPickDish(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: PublicDishVm vm }) return;
        _cart[vm.MaMon] = _cart.TryGetValue(vm.MaMon, out var q) ? q + 1 : 1;
        vm.Qty = _cart[vm.MaMon];
        RefreshBookingBar();
    }

    void OnClearCart(object? sender, EventArgs e)
    {
        _cart.Clear();
        foreach (var it in _allItems) it.Qty = 0;
        RefreshBookingBar();
    }

    void RefreshBookingBar()
    {
        var count = _cart.Values.Sum();
        if (count == 0)
        {
            BookingBar.IsVisible = false;
            return;
        }
        var total = _cart.Sum(kv => (_allItems.FirstOrDefault(x => x.MaMon == kv.Key)?.GiaBan ?? 0m) * kv.Value);
        BookCountLbl.Text = $"{count} món đã chọn";
        BookTotalLbl.Text = $"Tạm tính: {MenuItemDto.FormatMoney(total)}";
        BookingBar.IsVisible = true;
    }

    async void OnScrollToMenu(object? sender, EventArgs e)
        => await MainScroll.ScrollToAsync(MenuSection, ScrollToPosition.Start, true);

    async void OnOpenBooking(object? sender, EventArgs e)
    {
        var name = await DisplayPromptAsync("Đặt bàn John Chef", "Họ tên của bạn:", "Tiếp tục", "Hủy", "Nguyễn Văn A");
        if (string.IsNullOrWhiteSpace(name)) return;
        var phone = await DisplayPromptAsync("Đặt bàn John Chef", "Số điện thoại liên hệ:", "Tiếp tục", "Hủy", "0901234567", keyboard: Keyboard.Telephone);
        if (string.IsNullOrWhiteSpace(phone)) return;
        var guestsStr = await DisplayPromptAsync("Đặt bàn John Chef", "Số người (1 - 20):", "Đặt bàn", "Hủy", "2", initialValue: "2", keyboard: Keyboard.Numeric);
        if (guestsStr == null) return;
        int.TryParse(guestsStr, out var guests);
        if (guests <= 0) guests = 2;

        // Giờ đến mặc định hợp lệ (10:00 - 21:30, trước ít nhất 30 phút)
        var targetTime = DateTime.Now.AddMinutes(45);
        if (targetTime.Hour < 10) targetTime = DateTime.Today.AddHours(11);
        else if (targetTime.Hour > 21 || (targetTime.Hour == 21 && targetTime.Minute > 30))
            targetTime = DateTime.Today.AddDays(1).AddHours(11);

        var items = _cart.Select(kv => new { maMon = kv.Key, soLuong = kv.Value }).ToArray();
        try
        {
            await ApiClient.Shared.PostAsync("/api/public/book", new
            {
                ten = name.Trim(),
                sdt = phone.Trim(),
                soNguoi = guests,
                gioDen = targetTime.ToString("yyyy-MM-ddTHH:mm"),
                ghiChu = "Đặt từ ứng dụng di động",
                items
            });
            OnClearCart(null, EventArgs.Empty);
            await DisplayAlert("Đặt bàn thành công", $"Cảm ơn {name}! Nhà hàng đã ghi nhận đặt bàn lúc {targetTime:HH:mm dd/MM} cho {guests} khách.", "Đóng");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Không thể đặt bàn", ex.Message, "Đóng");
        }
    }

    async void OnStaffLogin(object? sender, EventArgs e)
        => await Navigation.PushAsync(new LoginPage());

    async void OnRetryLoad(object? sender, EventArgs e) => await LoadMenuAsync();

    public sealed class PublicDishVm(MenuItemDto dto, string resolvedUrl) : INotifyPropertyChanged
    {
        int _qty;
        public event PropertyChangedEventHandler? PropertyChanged;

        public string MaMon => dto.MaMon;
        public string MaLoai => dto.MaLoai;
        public string TenMon => dto.TenMon;
        public decimal GiaBan => dto.GiaBan;
        public string PriceText => dto.PriceText;
        public string ImageUrl => resolvedUrl;
        public bool HasImage => !string.IsNullOrWhiteSpace(resolvedUrl);
        public bool NoImage => string.IsNullOrWhiteSpace(resolvedUrl);

        public int Qty
        {
            get => _qty;
            set
            {
                if (_qty == value) return;
                _qty = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AddBtnText)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PickBg)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PickInk)));
            }
        }

        public string AddBtnText => _qty > 0 ? $"✓ {_qty}" : "+ Chọn";
        public Color PickBg => _qty > 0 ? Color.FromArgb("#D9B868") : Color.FromArgb("#2A2218");
        public Color PickInk => _qty > 0 ? Color.FromArgb("#1A1307") : Color.FromArgb("#E8CB87");
    }
}
