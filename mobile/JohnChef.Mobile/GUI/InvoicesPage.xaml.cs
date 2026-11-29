using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.GUI;

public partial class InvoicesPage : ContentPage
{
    public InvoicesPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        BackBtn.IsVisible = Navigation.NavigationStack.Count > 1;
        await LoadInvoicesAsync();
    }

    async Task LoadInvoicesAsync()
    {
        try
        {
            var q = Uri.EscapeDataString(SearchEntry.Text?.Trim() ?? "");
            var rows = await ApiClient.Shared.GetAsync<List<InvoiceDto>>($"/api/invoices?q={q}") ?? [];
            InvoicesList.ItemsSource = rows.Select(x => new InvoiceVm(x)).ToList();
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

    async void OnRefreshing(object? sender, EventArgs e) => await LoadInvoicesAsync();
    async void OnRefreshClicked(object? sender, EventArgs e) => await LoadInvoicesAsync();
    async void OnSearchCompleted(object? sender, EventArgs e) => await LoadInvoicesAsync();
    async void OnBack(object? sender, EventArgs e) => await Navigation.PopAsync();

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
