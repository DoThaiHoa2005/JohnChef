using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.GUI;

public partial class ReceiptsPage : ContentPage
{
    List<ReceiptDto> _rows = [];

    public ReceiptsPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    async Task LoadAsync()
    {
        try
        {
            var q = Uri.EscapeDataString(SearchEntry.Text?.Trim() ?? "");
            _rows = await ApiClient.Shared.GetAsync<List<ReceiptDto>>($"/api/inv/receipts?q={q}") ?? [];
            ReceiptsList.ItemsSource = _rows.Select(x => new ReceiptVm(x)).ToList();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi tải phiếu nhập", ex.Message, "Đóng");
        }
        finally
        {
            RefreshCtrl.IsRefreshing = false;
        }
    }

    async void OnCancel(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: ReceiptVm vm }) return;
        if (!await DisplayAlert("Hủy phiếu", $"Hủy phiếu nhập {vm.Id}?", "Hủy phiếu", "Không")) return;
        try
        {
            await ApiClient.Shared.PostAsync("/api/inv/receipt-cancel", new { id = vm.Id });
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Không hủy được", ex.Message, "Đóng");
        }
    }

    async void OnSearch(object? sender, EventArgs e) => await LoadAsync();
    async void OnRefreshing(object? sender, EventArgs e) => await LoadAsync();
    async void OnBack(object? sender, EventArgs e) => await Navigation.PopAsync();

    async void OnExportCsv(object? sender, EventArgs e)
    {
        if (_rows.Count == 0) return;
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Mã phiếu,Ngày nhập,Nhà cung cấp,Tổng tiền,Trạng thái,Ghi chú");
        foreach (var r in _rows)
            sb.AppendLine($"\"{r.MaPhieuNhap}\",\"{r.NgayNhap:dd/MM/yyyy}\",\"{r.TenNcc}\",{r.TongTien:0},\"{r.TrangThai}\",\"{r.GhiChu}\"");
        await JohnChef.Mobile.BUS.ExportHelper.ShareCsvAsync("PhieuNhap_JohnChef", sb.ToString(), "Xuất Excel (CSV) Phiếu nhập");
    }

    public sealed class ReceiptVm(ReceiptDto d)
    {
        public string Id => d.MaPhieuNhap;
        public string TitleText => $"{d.MaPhieuNhap} · {d.TenNcc ?? "—"}";
        public string SubText => $"{d.NgayNhap:dd/MM/yyyy} · {d.TrangThai}";
        public string AmountText => MenuItemDto.FormatMoney(d.TongTien);
        public bool CanCancel => d.TrangThai != "Đã hủy";
    }
}
