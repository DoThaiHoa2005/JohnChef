using JohnChef.Mobile.BUS;

namespace JohnChef.Mobile.GUI;

public partial class ManageHubPage : ContentPage
{
    public ManageHubPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        var u = AppSession.Current.User;
        if (u != null)
        {
            RoleSubLbl.Text = $"Đang đăng nhập: {u.Name} ({u.RoleVi})";
            AccountAdminCard.IsVisible = u.IsAdmin;
        }
    }

    async void OnMenuManage(object? sender, EventArgs e) => await Navigation.PushAsync(new MenuManagePage());
    async void OnReports(object? sender, EventArgs e) => await Navigation.PushAsync(new ReportsPage());
    async void OnInvoices(object? sender, EventArgs e) => await Navigation.PushAsync(new InvoicesPage());
    async void OnReceipts(object? sender, EventArgs e) => await Navigation.PushAsync(new ReceiptsPage());

    async void OnCrud(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is string key)
            await Navigation.PushAsync(new CrudPage(key));
    }
}
