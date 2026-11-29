using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.GUI;

public partial class KitchenPage : ContentPage
{
    List<KitchenVm> _all = [];
    string _filter = "Tất cả";

    public KitchenPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadKitchenAsync();
    }

    async Task LoadKitchenAsync()
    {
        try
        {
            var res = await ApiClient.Shared.GetAsync<KitchenResponse>("/api/kitchen");
            var rows = res?.Lines ?? [];
            _all = rows.Where(x => x.TrangThai != "Đã ra")
                .Select(x => new KitchenVm(x, ApiClient.Shared.ResolveImageUrl(x.HinhAnh))).ToList();
            BuildFilters();
            ApplyFilter();
        }
        catch (UnauthorizedAccessException)
        {
            Application.Current!.MainPage = new NavigationPage(new PublicPage());
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi tải bếp", ex.Message, "Đóng");
        }
        finally
        {
            RefreshCtrl.IsRefreshing = false;
        }
    }

    void BuildFilters()
    {
        var tabs = new[] { "Tất cả", "Chờ", "Đang nấu" };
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
        KitchenList.ItemsSource = _filter == "Tất cả"
            ? _all
            : _all.Where(x => x.TrangThai == _filter).ToList();
    }

    async void OnAdvanceStatus(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: KitchenVm vm }) return;
        var next = vm.TrangThai == "Chờ" ? "Đang nấu" : "Đã ra";
        try
        {
            await ApiClient.Shared.PostAsync("/api/pos/item-status", new
            {
                maHoaDon = vm.MaHoaDon,
                maMon = vm.MaMon,
                trangThai = next
            });
            await LoadKitchenAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Không cập nhật được", ex.Message, "Đóng");
        }
    }

    async void OnRefreshing(object? sender, EventArgs e) => await LoadKitchenAsync();
    async void OnRefreshClicked(object? sender, EventArgs e) => await LoadKitchenAsync();

    public sealed class KitchenVm(KitchenItemDto d, string url)
    {
        public string MaHoaDon => d.MaHoaDon;
        public string MaMon => d.MaMon;
        public string SoBan => d.SoBan;
        public string TrangThai => d.TrangThai;
        public string? GhiChu => d.GhiChu;
        public bool HasNote => !string.IsNullOrWhiteSpace(d.GhiChu);
        public string TitleText => $"{d.SoLuong}x {d.TenMon}";
        public string StatusText => d.TrangThai;
        public string ActionText => d.TrangThai == "Chờ" ? "Nấu" : "Đã ra";
        public Color ActionBg => d.TrangThai == "Chờ" ? Color.FromArgb("#E26D2D") : Color.FromArgb("#2F9E63");
        public string ImageUrl => url;
        public bool HasImage => !string.IsNullOrWhiteSpace(url);
        public bool NoImage => string.IsNullOrWhiteSpace(url);
    }
}
