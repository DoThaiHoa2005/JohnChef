using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.GUI;

public partial class MenuManagePage : ContentPage
{
    List<MenuManageVm> _all = [];

    public MenuManagePage()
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
            var rows = await ApiClient.Shared.GetAsync<List<MenuItemDto>>("/api/menu/items") ?? [];
            _all = rows.Select(x => new MenuManageVm(x, ApiClient.Shared.ResolveImageUrl(x.HinhAnh))).ToList();
            ApplyFilter();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi tải thực đơn", ex.Message, "Đóng");
        }
        finally
        {
            RefreshCtrl.IsRefreshing = false;
        }
    }

    void ApplyFilter()
    {
        var q = (SearchEntry.Text ?? "").Trim();
        ItemsList.ItemsSource = string.IsNullOrEmpty(q)
            ? _all
            : _all.Where(x => x.TenMon.Contains(q, StringComparison.OrdinalIgnoreCase) || x.MaMon.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    void OnSearchChanged(object? sender, TextChangedEventArgs e) => ApplyFilter();
    async void OnRefreshing(object? sender, EventArgs e) => await LoadAsync();
    async void OnBack(object? sender, EventArgs e) => await Navigation.PopAsync();

    async void OnExportCsv(object? sender, EventArgs e)
    {
        if (_all.Count == 0) return;
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Mã món,Tên món,Loại,Giá bán,Trạng thái");
        foreach (var x in _all)
            sb.AppendLine($"\"{x.MaMon}\",\"{x.TenMon}\",\"{x.Dto.TenLoaiSp ?? x.Dto.MaLoai}\",{x.Dto.GiaBan:0},\"{(x.Dto.TrangThai == 1 ? "Đang bán" : "Ngừng")}\"");
        await JohnChef.Mobile.BUS.ExportHelper.ShareCsvAsync("ThucDon_JohnChef", sb.ToString(), "Xuất Excel (CSV) Thực đơn");
    }

    async void OnAdd(object? sender, EventArgs e)
    {
        var name = await DisplayPromptAsync("Thêm món mới", "Tên món ăn:", "Tiếp tục", "Hủy");
        if (string.IsNullOrWhiteSpace(name)) return;
        var priceStr = await DisplayPromptAsync("Thêm món mới", "Giá bán (VNĐ):", "Tiếp tục", "Hủy", "99000", keyboard: Keyboard.Numeric);
        if (!decimal.TryParse(priceStr, out var price) || price <= 0) return;
        var cat = await DisplayPromptAsync("Thêm món mới", "Mã loại (vd: L01, L02...):", "Lưu", "Hủy", "L02", initialValue: "L02");
        if (string.IsNullOrWhiteSpace(cat)) return;

        try
        {
            await ApiClient.Shared.PostAsync("/api/menu/item", new
            {
                maMon = (string?)null,
                maLoai = cat.Trim(),
                tenMon = name.Trim(),
                giaBan = price,
                moTa = "",
                hinhAnh = "",
                trangThai = 1
            });
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi thêm món", ex.Message, "Đóng");
        }
    }

    async void OnEdit(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: MenuManageVm vm }) return;
        var priceStr = await DisplayPromptAsync($"Sửa giá: {vm.TenMon}", "Nhập giá bán mới (VNĐ):", "Lưu", "Hủy",
            initialValue: vm.Dto.GiaBan.ToString("0"), keyboard: Keyboard.Numeric);
        if (!decimal.TryParse(priceStr, out var price) || price <= 0) return;

        try
        {
            await ApiClient.Shared.PostAsync("/api/menu/item", new
            {
                maMon = vm.MaMon,
                maLoai = vm.Dto.MaLoai,
                tenMon = vm.Dto.TenMon,
                giaBan = price,
                moTa = vm.Dto.MoTa ?? "",
                hinhAnh = vm.Dto.HinhAnh ?? "",
                trangThai = vm.Dto.TrangThai
            });
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi cập nhật", ex.Message, "Đóng");
        }
    }

    async void OnDelete(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: MenuManageVm vm }) return;
        if (!await DisplayAlert("Xóa món", $"Bạn chắc chắn muốn xóa '{vm.TenMon}'?", "Xóa", "Hủy")) return;

        try
        {
            await ApiClient.Shared.DeleteAsync($"/api/menu/item/{vm.MaMon}");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Không xóa được", ex.Message, "Đóng");
        }
    }

    public sealed class MenuManageVm(MenuItemDto d, string url)
    {
        public MenuItemDto Dto => d;
        public string MaMon => d.MaMon;
        public string TenMon => d.TenMon;
        public string TitleText => $"{d.TenMon} ({d.MaMon})";
        public string SubText => $"{d.TenLoaiSp ?? d.MaLoai} · {(d.TrangThai == 1 ? "Đang bán" : "Ngừng")}";
        public string PriceText => d.PriceText;
        public string ImageUrl => url;
        public bool HasImage => !string.IsNullOrWhiteSpace(url);
        public bool NoImage => string.IsNullOrWhiteSpace(url);
    }
}
