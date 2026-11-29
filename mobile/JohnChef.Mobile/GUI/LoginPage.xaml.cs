using JohnChef.Mobile.BUS;

namespace JohnChef.Mobile.GUI;

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        InitializeComponent();
    }

    async void OnLoginClicked(object? sender, EventArgs e)
    {
        var u = UsernameEntry.Text?.Trim() ?? "";
        var p = PasswordEntry.Text ?? "";
        if (string.IsNullOrEmpty(u) || string.IsNullOrEmpty(p))
        {
            ShowError("Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.");
            return;
        }

        ErrorBox.IsVisible = false;
        LoginBtn.IsEnabled = false;
        LoadingInd.IsVisible = LoadingInd.IsRunning = true;

        try
        {
            await AppSession.Current.LoginAsync(u, p);
            Application.Current!.MainPage = new AppShell();
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            LoginBtn.IsEnabled = true;
            LoadingInd.IsVisible = LoadingInd.IsRunning = false;
        }
    }

    void ShowError(string msg)
    {
        ErrorLbl.Text = msg;
        ErrorBox.IsVisible = true;
    }

    void OnTogglePassword(object? sender, EventArgs e)
    {
        PasswordEntry.IsPassword = !PasswordEntry.IsPassword;
        TogglePwBtn.Text = PasswordEntry.IsPassword ? "👁" : "🙈";
    }

    async void OnBackPublic(object? sender, EventArgs e)
        => await Navigation.PopAsync();
}
