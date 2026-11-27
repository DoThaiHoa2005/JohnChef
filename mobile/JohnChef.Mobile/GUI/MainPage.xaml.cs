using JohnChef.Mobile.BUS;

namespace JohnChef.Mobile.GUI;

/// <summary>GUI chính của ứng dụng Mobile (WebView hiển thị trang công khai trước).</summary>
public partial class MainPage : ContentPage
{
    readonly ServerConfigBus _bus = new();

    public MainPage()
    {
        InitializeComponent();
        Load();
    }

    void Load()
    {
        var cfg = _bus.GetConfig();
        Err.IsVisible = false;
        Web.IsVisible = true;
        Web.Source = cfg.PublicUrl;
    }

    void OnNavigated(object? s, WebNavigatedEventArgs e)
    {
        if (!ServerConfigBus.IsConnectionFailure(e.Result)) return;
        UrlLbl.Text = _bus.GetConfig().BaseUrl;
        Web.IsVisible = false;
        Err.IsVisible = true;
    }

    protected override bool OnBackButtonPressed()
    {
        if (Web.IsVisible && Web.CanGoBack) { Web.GoBack(); return true; }
        return base.OnBackButtonPressed();
    }

    void OnRetry(object? s, EventArgs e) => Load();

    async void OnChangeUrl(object? s, EventArgs e)
    {
        var current = _bus.GetConfig().BaseUrl;
        var v = await DisplayPromptAsync("Địa chỉ máy chủ", "VD: http://192.168.1.10:5000 hoặc https://johnchef.onrender.com", initialValue: current, keyboard: Keyboard.Url);
        if (v == null) return;
        if (_bus.TrySaveUrl(v, out var msg)) Load();
        else await DisplayAlert("Địa chỉ không hợp lệ", msg, "OK");
    }
}
