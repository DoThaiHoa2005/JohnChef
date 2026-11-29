using JohnChef.Mobile.BUS;
using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.GUI;

public partial class PublicPage : ContentPage
{
    List<MenuCategoryDto> _cats = [];
    List<PublicDishVm> _allItems = [];
    string _selectedCat = "all";

    public PublicPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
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
            MenuErrorLbl.Text = $"Không tải được thực đơn từ {ApiClient.Shared.BaseUrl}\n{ex.Message}";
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
        MenuGrid.ItemsSource = _selectedCat == "all"
            ? _allItems
            : _allItems.Where(i => i.MaLoai == _selectedCat).ToList();
    }

    async void OnScrollToMenu(object? sender, EventArgs e)
        => await MainScroll.ScrollToAsync(MenuSection, ScrollToPosition.Start, true);

    async void OnOpenBooking(object? sender, EventArgs e)
    {
        var name = await DisplayPromptAsync("Đặt bàn John Chef", "Họ tên của bạn:", "Tiếp tục", "Hủy", "Nguyễn Văn A");
        if (string.IsNullOrWhiteSpace(name)) return;
        var phone = await DisplayPromptAsync("Đặt bàn John Chef", "Số điện thoại liên hệ:", "Đặt bàn", "Hủy", "0901234567", keyboard: Keyboard.Telephone);
        if (string.IsNullOrWhiteSpace(phone)) return;
        var guestsStr = await DisplayPromptAsync("Đặt bàn John Chef", "Số người (mặc định 2):", "Xác nhận", "Hủy", "2", initialValue: "2", keyboard: Keyboard.Numeric);
        int.TryParse(guestsStr, out var guests);
        if (guests <= 0) guests = 2;

        try
        {
            await ApiClient.Shared.PostAsync("/api/public/book", new
            {
                ten = name.Trim(),
                sdt = phone.Trim(),
                soNguoi = guests,
                gioDen = DateTime.Now.AddHours(1).ToString("yyyy-MM-ddTHH:mm"),
                ghiChu = "Đặt từ ứng dụng di động",
                items = Array.Empty<object>()
            });
            await DisplayAlert("Đặt bàn thành công", $"Cảm ơn {name}! Nhà hàng đã ghi nhận yêu cầu đặt bàn cho {guests} khách.", "Đóng");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Không thể đặt bàn", ex.Message, "Đóng");
        }
    }

    async void OnStaffLogin(object? sender, EventArgs e)
        => await Navigation.PushAsync(new LoginPage());

    async void OnRetryLoad(object? sender, EventArgs e) => await LoadMenuAsync();

    public sealed class PublicDishVm(MenuItemDto dto, string resolvedUrl)
    {
        public string MaMon => dto.MaMon;
        public string MaLoai => dto.MaLoai;
        public string TenMon => dto.TenMon;
        public string PriceText => dto.PriceText;
        public string ImageUrl => resolvedUrl;
        public bool HasImage => !string.IsNullOrWhiteSpace(resolvedUrl);
        public bool NoImage => string.IsNullOrWhiteSpace(resolvedUrl);
    }
}
