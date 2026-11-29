using JohnChef.Mobile.BUS;
using JohnChef.Mobile.GUI;

namespace JohnChef.Mobile;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        MainPage = new NavigationPage(new PublicPage());
    }

    protected override async void OnStart()
    {
        base.OnStart();
        var user = await AppSession.Current.TryRestoreAsync();
        if (user != null)
            MainPage = new AppShell();
    }
}
