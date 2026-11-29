using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.GUI;

public partial class ReportsPage : ContentPage
{
    public ReportsPage()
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
            var r = await ApiClient.Shared.GetAsync<ReportSummaryResponse>("/api/reports/summary");
            if (r == null) return;

            RangeLbl.Text = $"Từ {r.From} đến {r.To}";
            RevLbl.Text = MenuItemDto.FormatMoney(r.Kpi?.Revenue ?? 0);
            BillsLbl.Text = (r.Kpi?.Bills ?? 0).ToString();
            CostLbl.Text = MenuItemDto.FormatMoney(r.Chi);
            ProfitLbl.Text = MenuItemDto.FormatMoney(r.LoiNhuan);

            BindableLayout.SetItemsSource(MethodList, r.Method.Select(x => new GroupVm(x)).ToList());
            BindableLayout.SetItemsSource(TopList, r.Top.Select(x => new TopVm(x)).ToList());
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi tải báo cáo", ex.Message, "Đóng");
        }
        finally
        {
            RefreshCtrl.IsRefreshing = false;
        }
    }

    async void OnRefreshing(object? sender, EventArgs e) => await LoadAsync();
    async void OnBack(object? sender, EventArgs e) => await Navigation.PopAsync();

    public sealed class GroupVm(ReportGroupDto g)
    {
        public string TitleText => $"{g.Name} ({g.Bills} HĐ)";
        public string TotalText => MenuItemDto.FormatMoney(g.Total);
    }

    public sealed class TopVm(HomeTopDishDto d)
    {
        public string TenMon => d.TenMon;
        public string QtyText => $"Đã bán: {d.Qty}";
        public string TotalText => MenuItemDto.FormatMoney(d.Total);
    }
}
