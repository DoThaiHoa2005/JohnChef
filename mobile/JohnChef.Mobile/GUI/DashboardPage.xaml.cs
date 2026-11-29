using JohnChef.Mobile.BUS;
using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.GUI;

public partial class DashboardPage : ContentPage
{
    public DashboardPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var u = AppSession.Current.User;
        if (u != null)
        {
            GreetLbl.Text = $"Tổng quan · {u.Name.Split(' ').LastOrDefault()}";
            RoleLbl.Text = $"{u.RoleVi} · Trực tuyến";
            AvatarLbl.Text = u.Initial;
        }
        await LoadAsync();
    }

    async Task LoadAsync()
    {
        try
        {
            var d = await ApiClient.Shared.GetAsync<DashboardResponse>("/api/dashboard");
            if (d == null) return;

            var rev = d.Today?.Revenue ?? 0m;
            var bills = d.Today?.Bills ?? 0;
            RevLbl.Text = MenuItemDto.FormatMoney(rev);
            RevSubLbl.Text = $"{bills} hóa đơn · Hôm qua: {MenuItemDto.FormatMoney(d.Yesterday)}";
            if (d.Rating != null)
                RatingLbl.Text = $"★ {d.Rating.Avg:0.0} ({d.Rating.N})";

            if (d.Tables != null)
            {
                var pct = d.Tables.Total > 0 ? Math.Round(d.Tables.Busy * 100.0 / d.Tables.Total) : 0;
                TablePctLbl.Text = $"{pct:0}%";
                TableDetailLbl.Text = $"{d.Tables.Busy}/{d.Tables.Total} bàn · Đặt: {d.Tables.Reserved}";
            }

            if (d.Kitchen != null)
            {
                KitchenCntLbl.Text = $"{d.Kitchen.Cho + d.Kitchen.Nau} món";
                KitchenDetailLbl.Text = $"Chờ: {d.Kitchen.Cho} · Nấu: {d.Kitchen.Nau}";
            }

            BindableLayout.SetItemsSource(TopList, d.Top.Select(x => new TopVm(x)).ToList());

            LowTitle.IsVisible = LowList.IsVisible = d.Low.Count > 0;
            BindableLayout.SetItemsSource(LowList, d.Low.Select(x => new LowVm(x)).ToList());

            BindableLayout.SetItemsSource(RecentList, d.Recent.Select(x => new RecentVm(x)).ToList());
        }
        catch (UnauthorizedAccessException)
        {
            Application.Current!.MainPage = new NavigationPage(new PublicPage());
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi tải tổng quan", ex.Message, "Đóng");
        }
        finally
        {
            RefreshCtrl.IsRefreshing = false;
        }
    }

    async void OnRefreshing(object? sender, EventArgs e) => await LoadAsync();

    public sealed class TopVm(HomeTopDishDto x)
    {
        public string TenMon => x.TenMon;
        public string QtyText => $"Số lượng: {x.Qty}";
        public string TotalText => MenuItemDto.FormatMoney(x.Total);
    }

    public sealed class LowVm(LowStockDto x)
    {
        public string TenNguyenLieu => x.TenNguyenLieu;
        public string StockText => $"{x.SoLuongTon:0.##} / {x.MucTonToiThieu:0.##} {x.DonViTinh}";
    }

    public sealed class RecentVm(InvoiceDto x)
    {
        public string TitleText => $"{x.MaHoaDon} · Bàn {x.SoBan ?? "—"}";
        public string SubText => $"{x.NgayLap:HH:mm dd/MM} · {x.PhuongThuc ?? "—"}";
        public string AmountText => MenuItemDto.FormatMoney(x.ThanhTien);
    }
}
