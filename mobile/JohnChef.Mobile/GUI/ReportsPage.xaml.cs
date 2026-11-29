using System.Text;
using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.GUI;

public partial class ReportsPage : ContentPage
{
    ReportSummaryResponse? _last;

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
            _last = r;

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

    async void OnExportCsv(object? sender, EventArgs e)
    {
        if (_last == null) return;
        var sb = new StringBuilder();
        sb.AppendLine("BÁO CÁO DOANH THU JOHN CHEF");
        sb.AppendLine($"Từ ngày,{_last.From},Đến ngày,{_last.To}");
        sb.AppendLine($"Doanh thu,{_last.Kpi?.Revenue:0},Số HĐ,{_last.Kpi?.Bills ?? 0},Chi phí nhập,{_last.Chi:0},Lợi nhuận,{_last.LoiNhuan:0}");
        sb.AppendLine();
        sb.AppendLine("Top món,Số lượng,Doanh thu");
        foreach (var t in _last.Top) sb.AppendLine($"\"{t.TenMon}\",{t.Qty},{t.Total:0}");
        var path = Path.Combine(FileSystem.CacheDirectory, $"BaoCao_JohnChef_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        await File.WriteAllTextAsync(path, sb.ToString(), new UTF8Encoding(true));
        await Share.Default.RequestAsync(new ShareFileRequest { Title = "Xuất Excel (CSV) Báo cáo", File = new ShareFile(path) });
    }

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
