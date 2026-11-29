using JohnChef.Mobile.BUS;

namespace JohnChef.Mobile.GUI;

public partial class AccountPage : ContentPage
{
    public AccountPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        var u = AppSession.Current.User;
        if (u != null)
        {
            AvatarLbl.Text = u.Initial;
            NameLbl.Text = u.Name;
            RoleLbl.Text = u.RoleVi;
        }
    }

    void OnOpenPublic(object? sender, EventArgs e)
        => Application.Current!.MainPage = new NavigationPage(new PublicPage());

    async void OnLogout(object? sender, EventArgs e)
    {
        await AppSession.Current.LogoutAsync();
        Application.Current!.MainPage = new NavigationPage(new PublicPage());
    }
}
