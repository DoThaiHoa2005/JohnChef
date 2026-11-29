using System.Text.Json;
using JohnChef.Mobile.DAO;

namespace JohnChef.Mobile.GUI;

public partial class CrudPage : ContentPage
{
    readonly string _key;
    readonly CrudMeta _meta;
    List<Dictionary<string, JsonElement>> _rows = [];

    public CrudPage(string key)
    {
        InitializeComponent();
        _key = key;
        _meta = GetMeta(key);
        TitleLbl.Text = _meta.Title;
        AddBtn.IsVisible = _meta.CanCreate;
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
            _rows = await ApiClient.Shared.GetAsync<List<Dictionary<string, JsonElement>>>($"/api/crud/{_key}?q={q}") ?? [];
            RowsList.ItemsSource = _rows.Select(r => new CrudRowVm(r, _meta)).ToList();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi tải dữ liệu", ex.Message, "Đóng");
        }
        finally
        {
            RefreshCtrl.IsRefreshing = false;
        }
    }

    async void OnAdd(object? sender, EventArgs e)
    {
        var payload = new Dictionary<string, object?>();
        foreach (var f in _meta.CreateFields)
        {
            var val = await DisplayPromptAsync($"Thêm {_meta.Title}", f.Label, "Tiếp tục", "Hủy", f.Default);
            if (val == null) return;
            payload[f.Name] = f.IsNumber && decimal.TryParse(val, out var n) ? n : val.Trim();
        }
        if (_key == "tai-khoan") payload["trang_thai"] = 1;

        try
        {
            await ApiClient.Shared.PostAsync($"/api/crud/{_key}", payload);
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Không lưu được", ex.Message, "Đóng");
        }
    }

    async void OnDelete(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: CrudRowVm vm }) return;
        if (!await DisplayAlert("Xác nhận xóa", $"Xóa '{vm.TitleText}'?", "Xóa", "Hủy")) return;
        try
        {
            await ApiClient.Shared.DeleteAsync($"/api/crud/{_key}/{Uri.EscapeDataString(vm.Id)}");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Không xóa được", ex.Message, "Đóng");
        }
    }

    async void OnSearch(object? sender, EventArgs e) => await LoadAsync();
    async void OnRefreshing(object? sender, EventArgs e) => await LoadAsync();
    async void OnBack(object? sender, EventArgs e) => await Navigation.PopAsync();

    async void OnExportCsv(object? sender, EventArgs e)
    {
        if (_rows.Count == 0) return;
        var cols = _rows[0].Keys.Where(k => k != "mat_khau").ToList();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(string.Join(",", cols.Select(c => $"\"{c}\"")));
        foreach (var r in _rows)
            sb.AppendLine(string.Join(",", cols.Select(c => $"\"{Val(r, c).Replace("\"", "\"\"")}\"")));
        await JohnChef.Mobile.BUS.ExportHelper.ShareCsvAsync($"DanhMuc_{_key}", sb.ToString(), $"Xuất Excel (CSV) {_meta.Title}");
    }

    static string Val(Dictionary<string, JsonElement> r, string col)
        => r.TryGetValue(col, out var el) && el.ValueKind != JsonValueKind.Null ? el.ToString() : "";

    static CrudMeta GetMeta(string key) => key switch
    {
        "nguyen-lieu" => new("Nguyên vật liệu", "ma_nguyen_lieu", "ten_nguyen_lieu", ["don_vi_tinh", "so_luong_ton", "muc_ton_toi_thieu"], true, true,
            [new("ten_nguyen_lieu", "Tên nguyên liệu"), new("don_vi_tinh", "Đơn vị (kg/l/cái...)", "kg"), new("so_luong_ton", "Số lượng tồn", "0", true), new("muc_ton_toi_thieu", "Tồn tối thiểu", "5", true)]),
        "nha-cung-cap" => new("Nhà cung cấp", "ma_ncc", "ten_ncc", ["so_dien_thoai", "dia_chi", "email"], true, true,
            [new("ten_ncc", "Tên nhà cung cấp"), new("so_dien_thoai", "Số điện thoại"), new("dia_chi", "Địa chỉ")]),
        "khach-hang" => new("Khách hàng", "ma_khach_hang", "ten_khach_hang", ["so_dien_thoai", "diem_tich_luy", "dia_chi"], true, true,
            [new("ten_khach_hang", "Tên khách hàng"), new("so_dien_thoai", "Số điện thoại"), new("dia_chi", "Địa chỉ")]),
        "khuyen-mai" => new("Voucher / Khuyến mãi", "ma_khuyen_mai", "ten_khuyen_mai", ["ma_khuyen_mai", "loai_giam", "gia_tri_giam", "loai_ap_dung"], true, true,
            [new("ma_khuyen_mai", "Mã voucher (vd: SALE10)"), new("ten_khuyen_mai", "Tên chương trình"), new("loai_giam", "Loại giảm (phantram / sotien)", "phantram"), new("gia_tri_giam", "Giá trị giảm", "10", true), new("loai_ap_dung", "Hình thức (CODE / QR)", "CODE")]),
        "voucher-qr" => new("Voucher QR đã phát", "ma_voucher", "ma_voucher", ["ten_khach", "tinh_trang", "gia_tri_giam"], false, true, []),
        "danh-gia" => new("Đánh giá khách hàng", "id", "ten_mon", ["so_sao", "noi_dung", "ten_khach"], false, true, []),
        "nhan-vien" => new("Nhân viên", "ma_nv", "ho_ten", ["so_dien_thoai", "vai_tro", "dia_chi"], true, true,
            [new("ho_ten", "Họ tên"), new("so_dien_thoai", "Số điện thoại"), new("dia_chi", "Địa chỉ")]),
        "tai-khoan" => new("Tài khoản & phân quyền", "ma_nv", "ho_ten", ["tai_khoan", "vai_tro"], true, true,
            [new("ho_ten", "Họ tên"), new("tai_khoan", "Tên đăng nhập"), new("mat_khau", "Mật khẩu"), new("vai_tro", "Vai trò (admin / quanly / nhanvien)", "nhanvien")]),
        "ban" => new("Danh sách bàn", "ma_ban", "so_ban", ["so_cho", "trang_thai", "ghi_chu"], true, true,
            [new("so_ban", "Số bàn (vd: Bàn 12)"), new("so_cho", "Số chỗ", "4", true), new("ghi_chu", "Khu vực / ghi chú")]),
        "loai-san-pham" => new("Loại món ăn", "ma_loai_sp", "ten_loai_sp", ["ma_loai_sp", "icon"], true, true,
            [new("ten_loai_sp", "Tên loại món")]),
        _ => new(key, "id", "id", [], false, false, [])
    };

    public sealed record CreateField(string Name, string Label, string Default = "", bool IsNumber = false);
    public sealed record CrudMeta(string Title, string PkCol, string TitleCol, string[] SubCols, bool CanCreate, bool CanDelete, CreateField[] CreateFields);

    public sealed class CrudRowVm(Dictionary<string, JsonElement> r, CrudMeta m)
    {
        public string Id => Val(r, m.PkCol);
        public string TitleText => $"{Val(r, m.TitleCol)} ({Id})";
        public string SubText => string.Join(" · ", m.SubCols.Select(c => Val(r, c)).Where(v => !string.IsNullOrEmpty(v)));
        public bool CanDelete => m.CanDelete;
    }
}
