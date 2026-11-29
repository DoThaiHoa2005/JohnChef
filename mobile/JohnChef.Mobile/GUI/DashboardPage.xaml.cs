using JohnChef.Mobile.BUS;
using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.GUI;

public partial class DashboardPage : ContentPage
{
    OrderResponse? _currentDetail;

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

            BindableLayout.SetItemsSource(TopList,
                d.Top.Select(x => new TopVm(x, ApiClient.Shared.ResolveImageUrl(x.HinhAnh))).ToList());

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

    async void OnRecentTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not RecentVm vm) return;
        try
        {
            var det = await ApiClient.Shared.GetAsync<OrderResponse>($"/api/invoices/{Uri.EscapeDataString(vm.MaHoaDon)}");
            if (det?.Bill == null) return;
            _currentDetail = det;

            var b = det.Bill;
            DetIdLbl.Text = $"Mã HĐ: {b.MaHoaDon}";
            DetTimeLbl.Text = b.NgayLap.ToString("dd/MM/yyyy HH:mm");
            DetTableLbl.Text = $"Bàn: {b.SoBan ?? "—"}";
            DetStaffLbl.Text = $"NV: {b.TenNv ?? "—"}";
            DetCustLbl.Text = $"Khách: {b.TenKhachHang ?? "Khách lẻ"}";
            DetGrossLbl.Text = MenuItemDto.FormatMoney(b.TongTien);
            DetDiscLbl.Text = "-" + MenuItemDto.FormatMoney(b.GiamGia);
            DetTotalLbl.Text = MenuItemDto.FormatMoney(b.ThanhTien);
            DetPayLbl.Text = $"{b.PhuongThuc ?? "—"} · {b.TrangThai}";

            BindableLayout.SetItemsSource(DetLinesList, det.Lines.Select(l => new DetailLineVm(l)).ToList());
            DetailModal.IsVisible = true;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Không tải được chi tiết", ex.Message, "Đóng");
        }
    }

    void OnCloseDetail(object? sender, EventArgs e) => DetailModal.IsVisible = false;

    async void OnExportReceiptPdf(object? sender, EventArgs e)
    {
        if (_currentDetail?.Bill == null) return;
        await ExportHelper.ShareInvoicePdfAsync(_currentDetail.Bill, _currentDetail.Lines);
    }

    async void OnRefreshing(object? sender, EventArgs e) => await LoadAsync();

    public sealed class TopVm(HomeTopDishDto x, string url)
    {
        public string TenMon => x.TenMon;
        public string QtyText => $"Số lượng: {x.Qty}";
        public string TotalText => MenuItemDto.FormatMoney(x.Total);
        public string ImageUrl => url;
        public bool HasImage => !string.IsNullOrWhiteSpace(url);
        public bool NoImage => string.IsNullOrWhiteSpace(url);
    }

    public sealed class LowVm(LowStockDto x)
    {
        public string TenNguyenLieu => x.TenNguyenLieu;
        public string StockText => $"{x.SoLuongTon:0.##} / {x.MucTonToiThieu:0.##} {x.DonViTinh}";
    }

    public sealed class RecentVm(InvoiceDto x)
    {
        public string MaHoaDon => x.MaHoaDon;
        public string TitleText => $"{x.MaHoaDon} · Bàn {x.SoBan ?? "—"}";
        public string SubText => $"{x.NgayLap:HH:mm dd/MM} · {x.PhuongThuc ?? "—"}";
        public string AmountText => MenuItemDto.FormatMoney(x.ThanhTien);
    }

    public sealed class DetailLineVm(OrderLineDto d)
    {
        public string TenMon => d.TenMon;
        public string QtyText => $"{d.SoLuong} x {MenuItemDto.FormatMoney(d.DonGia)}";
        public string LineTotal => MenuItemDto.FormatMoney(d.ThanhTien);
    }
}
