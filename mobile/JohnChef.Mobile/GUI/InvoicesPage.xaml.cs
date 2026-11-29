using System.Text;
using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.GUI;

public partial class InvoicesPage : ContentPage
{
    List<InvoiceDto> _currentRows = [];
    OrderResponse? _currentDetail;
    string _statusFilter = "";

    public InvoicesPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        BackBtn.IsVisible = Navigation.NavigationStack.Count > 1;
        BuildStatusChips();
        await LoadInvoicesAsync();
    }

    void BuildStatusChips()
    {
        var list = new (string Val, string Label)[]
        {
            ("", "Tất cả"),
            ("Đã thanh toán", "Đã thanh toán"),
            ("Đang phục vụ", "Đang phục vụ"),
            ("Đã hủy", "Đã hủy")
        };
        StatusChips.Children.Clear();
        foreach (var (val, lbl) in list)
        {
            var active = _statusFilter == val;
            var btn = new Button
            {
                Text = lbl,
                HeightRequest = 34,
                CornerRadius = 17,
                Padding = new Thickness(14, 0),
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                BackgroundColor = active ? Color.FromArgb("#1C1411") : Color.FromArgb("#FFFDF9"),
                TextColor = active ? Colors.White : Color.FromArgb("#2B1F17"),
                BorderColor = active ? Colors.Transparent : Color.FromArgb("#EADFCE"),
                BorderWidth = active ? 0 : 1
            };
            btn.Clicked += async (_, _) =>
            {
                _statusFilter = val;
                BuildStatusChips();
                await LoadInvoicesAsync();
            };
            StatusChips.Children.Add(btn);
        }
    }

    async Task LoadInvoicesAsync()
    {
        try
        {
            var q = Uri.EscapeDataString(SearchEntry.Text?.Trim() ?? "");
            var st = Uri.EscapeDataString(_statusFilter);
            _currentRows = await ApiClient.Shared.GetAsync<List<InvoiceDto>>($"/api/invoices?q={q}&status={st}") ?? [];
            InvoicesList.ItemsSource = _currentRows.Select(x => new InvoiceVm(x)).ToList();
        }
        catch (UnauthorizedAccessException)
        {
            Application.Current!.MainPage = new NavigationPage(new PublicPage());
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi tải hóa đơn", ex.Message, "Đóng");
        }
        finally
        {
            RefreshCtrl.IsRefreshing = false;
        }
    }

    async void OnInvoiceSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not InvoiceVm vm) return;
        InvoicesList.SelectedItem = null;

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

    async void OnExportCsv(object? sender, EventArgs e)
    {
        if (_currentRows.Count == 0)
        {
            await DisplayAlert("Trống", "Chưa có hóa đơn nào để xuất Excel.", "Đóng");
            return;
        }
        var sb = new StringBuilder();
        sb.AppendLine("Mã HĐ,Thời gian,Bàn,Nhân viên,Khách hàng,Tổng tiền,Giảm giá,Thành tiền,Thanh toán,Trạng thái");
        foreach (var r in _currentRows)
            sb.AppendLine($"\"{r.MaHoaDon}\",\"{r.NgayLap:dd/MM/yyyy HH:mm}\",\"{r.SoBan}\",\"{r.TenNv}\",\"{r.TenKhachHang}\",{r.TongTien:0},{r.GiamGia:0},{r.ThanhTien:0},\"{r.PhuongThuc}\",\"{r.TrangThai}\"");

        await JohnChef.Mobile.BUS.ExportHelper.ShareCsvAsync("HoaDon_JohnChef", sb.ToString(), "Xuất Excel (CSV) Hóa đơn");
    }

    async void OnExportReceiptPdf(object? sender, EventArgs e)
    {
        if (_currentDetail?.Bill == null) return;
        await JohnChef.Mobile.BUS.ExportHelper.ShareInvoicePdfAsync(_currentDetail.Bill, _currentDetail.Lines);
    }

    async void OnRefreshing(object? sender, EventArgs e) => await LoadInvoicesAsync();
    async void OnRefreshClicked(object? sender, EventArgs e) => await LoadInvoicesAsync();
    async void OnSearchCompleted(object? sender, EventArgs e) => await LoadInvoicesAsync();
    async void OnBack(object? sender, EventArgs e) => await Navigation.PopAsync();

    public sealed class DetailLineVm(OrderLineDto d)
    {
        public string TenMon => d.TenMon;
        public string QtyText => $"{d.SoLuong} x {MenuItemDto.FormatMoney(d.DonGia)}";
        public string LineTotal => MenuItemDto.FormatMoney(d.ThanhTien);
    }

    public sealed class InvoiceVm(InvoiceDto d)
    {
        public string MaHoaDon => d.MaHoaDon;
        public string TrangThai => d.TrangThai;
        public string MetaText => $"Bàn {d.SoBan ?? "—"} · NV: {d.TenNv ?? "—"} · {d.PhuongThuc ?? "—"}";
        public string TimeText => d.NgayLap.ToString("dd/MM/yyyy HH:mm");
        public string AmountText => MenuItemDto.FormatMoney(d.ThanhTien);

        public Color BadgeBg => d.TrangThai switch
        {
            "Đã thanh toán" => Color.FromArgb("#DFF3E8"),
            "Đang phục vụ" => Color.FromArgb("#FDE5D6"),
            _ => Color.FromArgb("#FBE0E0")
        };

        public Color BadgeInk => d.TrangThai switch
        {
            "Đã thanh toán" => Color.FromArgb("#1F7A4A"),
            "Đang phục vụ" => Color.FromArgb("#B4521A"),
            _ => Color.FromArgb("#B02E2E")
        };
    }
}
