using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.GUI;

public partial class PosPage : ContentPage
{
    List<TableVm> _all = [];
    string _filter = "Tất cả";

    public PosPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadTablesAsync();
    }

    async Task LoadTablesAsync()
    {
        try
        {
            var rows = await ApiClient.Shared.GetAsync<List<TableDto>>("/api/pos/tables") ?? [];
            _all = rows.Select(t => new TableVm(t)).ToList();
            BuildFilters();
            ApplyFilter();
        }
        catch (UnauthorizedAccessException)
        {
            Application.Current!.MainPage = new NavigationPage(new PublicPage());
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi tải danh sách bàn", ex.Message, "Đóng");
        }
        finally
        {
            RefreshCtrl.IsRefreshing = false;
        }
    }

    void BuildFilters()
    {
        var tabs = new[] { "Tất cả", "Đang phục vụ", "Trống", "Đặt trước", "Đã thanh toán" };
        FilterHost.Children.Clear();
        foreach (var t in tabs)
        {
            var active = _filter == t;
            var count = t == "Tất cả" ? _all.Count : _all.Count(x => x.TrangThai == t);
            var btn = new Button
            {
                Text = $"{t} ({count})",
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
            btn.Clicked += (_, _) =>
            {
                _filter = t;
                BuildFilters();
                ApplyFilter();
            };
            FilterHost.Children.Add(btn);
        }
    }

    void ApplyFilter()
    {
        TablesGrid.ItemsSource = _filter == "Tất cả"
            ? _all
            : _all.Where(x => x.TrangThai == _filter).ToList();
    }

    async void OnRefreshing(object? sender, EventArgs e) => await LoadTablesAsync();
    async void OnRefreshClicked(object? sender, EventArgs e) => await LoadTablesAsync();

    async void OnTableSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not TableVm vm) return;
        TablesGrid.SelectedItem = null;

        if (vm.TrangThai == "Đã thanh toán")
        {
            var clean = await DisplayAlert($"Bàn {vm.SoBan}", "Đánh dấu bàn đã dọn xong và chuyển sang Trống?", "Đã dọn", "Hủy");
            if (clean)
            {
                await ApiClient.Shared.PostAsync("/api/pos/table-status", new { maBan = vm.MaBan, trangThai = "Trống" });
                await LoadTablesAsync();
            }
            return;
        }

        await Navigation.PushAsync(new OrderPage(vm.Dto));
    }

    public sealed class TableVm(TableDto t)
    {
        public TableDto Dto => t;
        public string MaBan => t.MaBan;
        public string SoBan => t.SoBan;
        public string TrangThai => t.TrangThai;
        public string SeatsText => $"{t.SoCho} chỗ";
        public bool HasAmount => t.TongTien > 0;
        public string AmountText => MenuItemDto.FormatMoney(t.TongTien);

        public string SubInfo => t.TrangThai switch
        {
            "Đang phục vụ" => $"{t.SoMon} món (Chờ: {t.MonCho}, Nấu: {t.MonNau})",
            "Đặt trước" when !string.IsNullOrEmpty(t.DatTen) => $"Khách: {t.DatTen} ({t.DatNguoi} người)",
            _ => ""
        };
        public bool HasSubInfo => !string.IsNullOrEmpty(SubInfo);

        public Color CardBg => t.TrangThai switch
        {
            "Đang phục vụ" => Color.FromArgb("#FFF4EC"),
            "Đặt trước" => Color.FromArgb("#FFFBF0"),
            "Đã thanh toán" => Color.FromArgb("#F0F7FD"),
            _ => Color.FromArgb("#FFFDF9")
        };

        public Color BorderColor => t.TrangThai switch
        {
            "Đang phục vụ" => Color.FromArgb("#E26D2D"),
            "Đặt trước" => Color.FromArgb("#E0A21B"),
            "Đã thanh toán" => Color.FromArgb("#3B82C4"),
            _ => Color.FromArgb("#2F9E63")
        };

        public Color BadgeBg => t.TrangThai switch
        {
            "Đang phục vụ" => Color.FromArgb("#FDE5D6"),
            "Đặt trước" => Color.FromArgb("#FDF0CF"),
            "Đã thanh toán" => Color.FromArgb("#DCEBF8"),
            _ => Color.FromArgb("#DFF3E8")
        };

        public Color BadgeInk => t.TrangThai switch
        {
            "Đang phục vụ" => Color.FromArgb("#B4521A"),
            "Đặt trước" => Color.FromArgb("#9A6A00"),
            "Đã thanh toán" => Color.FromArgb("#235F96"),
            _ => Color.FromArgb("#1F7A4A")
        };
    }
}
