using JohnChef.Mobile.BUS;

namespace JohnChef.Mobile.GUI;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        var isMgr = AppSession.Current.User?.IsManager ?? false;
        if (isMgr)
        {
            MainTabBar.Items.Remove(HomeTab);
            MainTabBar.Items.Remove(InvoicesTab);
        }
        else
        {
            MainTabBar.Items.Remove(DashboardTab);
            MainTabBar.Items.Remove(ManageTab);
        }
    }
}
