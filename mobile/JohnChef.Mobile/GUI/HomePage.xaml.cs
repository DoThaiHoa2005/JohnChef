using JohnChef.Mobile.BUS;
using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.GUI;

public partial class HomePage : ContentPage
{
    public HomePage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var user = AppSession.Current.User;
        if (user != null)
        {
            var shortName = user.Name.Split(' ').LastOrDefault() ?? user.Name;
            GreetLbl.Text = $"Xin chào, {shortName} 👋";
            RoleLbl.Text = $"{user.RoleVi} · Trực tuyến";
            AvatarLbl.Text = user.Initial;
        }
        await LoadHomeAsync();
    }

    async Task LoadHomeAsync()
    {
        try
        {
            var data = await ApiClient.Shared.GetAsync<HomeResponse>("/api/home");
            if (data == null) return;

            if (data.Tables != null)
            {
                TableStatLbl.Text = $"{data.Tables.Busy} / {data.Tables.Total}";
                var free = Math.Max(0, data.Tables.Total - data.Tables.Busy - data.Tables.Reserved);
                TableSubLbl.Text = $"Trống: {free} · Đặt: {data.Tables.Reserved}";
            }

            if (data.Kitchen != null)
            {
                KitchenStatLbl.Text = $"{data.Kitchen.Cho + data.Kitchen.Nau} món";
                KitchenSubLbl.Text = $"Chờ: {data.Kitchen.Cho} · Đang nấu: {data.Kitchen.Nau}";
            }

            if (data.Promo != null)
                PromoLbl.Text = $"Ưu đãi: {data.Promo.TenKhuyenMai} ({data.Promo.MaKhuyenMai})";

            if (data.Today != null)
            {
                TodayCard.IsVisible = true;
                TodayRevLbl.Text = MenuItemDto.FormatMoney(data.Today.Revenue);
                TodayBillsLbl.Text = $"{data.Today.Bills} hóa đơn";
            }

            BindableLayout.SetItemsSource(TopList,
                data.Top.Select(x => new TopDishVm(x, ApiClient.Shared.ResolveImageUrl(x.HinhAnh))).ToList());
        }
        catch (UnauthorizedAccessException)
        {
            Application.Current!.MainPage = new NavigationPage(new PublicPage());
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi tải trang chủ", ex.Message, "Đóng");
        }
        finally
        {
            RefreshCtrl.IsRefreshing = false;
        }
    }

    async void OnRefreshing(object? sender, EventArgs e) => await LoadHomeAsync();
    async void OnGoPos(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//pos");
    async void OnGoKitchen(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//kitchen");
    async void OnGoInvoices(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//invoices");

    public sealed class TopDishVm(HomeTopDishDto dto, string url)
    {
        public string TenMon => dto.TenMon;
        public string PriceText => MenuItemDto.FormatMoney(dto.GiaBan);
        public string QtyText => $"Đã bán {dto.Qty}";
        public string ImageUrl => url;
        public bool HasImage => !string.IsNullOrWhiteSpace(url);
        public bool NoImage => string.IsNullOrWhiteSpace(url);
    }
}
