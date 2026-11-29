using System.Text;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.BUS;

/// <summary>Helper dùng chung để xuất CSV (Excel) và HTML/PDF cho Hóa đơn, Báo cáo và Danh mục.</summary>
public static class ExportHelper
{
    public static async Task ShareCsvAsync(string filePrefix, string csvContent, string title)
    {
        var path = Path.Combine(FileSystem.CacheDirectory, $"{filePrefix}_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        await File.WriteAllTextAsync(path, csvContent, new UTF8Encoding(true));
        await Share.Default.RequestAsync(new ShareFileRequest { Title = title, File = new ShareFile(path) });
    }

    public static async Task ShareInvoicePdfAsync(OrderBillDto b, List<OrderLineDto> lines)
    {
        var rowsHtml = string.Join("", lines.Select(l =>
            $"<tr><td>{l.TenMon}</td><td style='text-align:center'>{l.SoLuong}</td><td style='text-align:right'>{MenuItemDto.FormatMoney(l.ThanhTien)}</td></tr>"));
        var html = $@"<!doctype html><html lang='vi'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>
<title>{b.MaHoaDon}</title><style>body{{font-family:sans-serif;max-width:380px;margin:20px auto;color:#111}}h2{{margin:0;text-align:center}}p{{margin:4px 0;font-size:13px}}table{{width:100%;border-collapse:collapse;margin:12px 0;font-size:13px}}th,td{{padding:6px 0;border-bottom:1px dashed #ccc;text-align:left}}</style></head>
<body><h2>JOHN CHEF</h2><p style='text-align:center'>PHIẾU HÓA ĐƠN · {b.MaHoaDon}</p><hr>
<p>Thời gian: {b.NgayLap:dd/MM/yyyy HH:mm}</p><p>Bàn: {b.SoBan ?? "—"} · NV: {b.TenNv ?? "—"}</p><p>Khách: {b.TenKhachHang ?? "Khách lẻ"}</p>
<table><thead><tr><th>Món</th><th style='text-align:center'>SL</th><th style='text-align:right'>Tiền</th></tr></thead><tbody>{rowsHtml}</tbody></table>
<p>Tạm tính: <b>{MenuItemDto.FormatMoney(b.TongTien)}</b></p><p>Giảm giá: <b>-{MenuItemDto.FormatMoney(b.GiamGia)}</b></p>
<p style='font-size:16px'>THÀNH TIỀN: <b style='color:#e26d2d'>{MenuItemDto.FormatMoney(b.ThanhTien)}</b></p>
<p>Thanh toán: {b.PhuongThuc ?? "—"} · {b.TrangThai}</p><script>window.print();</script></body></html>";

        var path = Path.Combine(FileSystem.CacheDirectory, $"HoaDon_{b.MaHoaDon}.html");
        await File.WriteAllTextAsync(path, html, Encoding.UTF8);
        await Share.Default.RequestAsync(new ShareFileRequest { Title = $"Hóa đơn {b.MaHoaDon} (Mở bằng Chrome để Lưu PDF)", File = new ShareFile(path) });
    }

    public static async Task ShareReportPdfAsync(ReportSummaryResponse r)
    {
        var methodsHtml = string.Join("", r.Method.Select(m =>
            $"<tr><td>{m.Name}</td><td style='text-align:center'>{m.Bills}</td><td style='text-align:right'>{MenuItemDto.FormatMoney(m.Total)}</td></tr>"));
        var topHtml = string.Join("", r.Top.Select(t =>
            $"<tr><td>{t.TenMon}</td><td style='text-align:center'>{t.Qty}</td><td style='text-align:right'>{MenuItemDto.FormatMoney(t.Total)}</td></tr>"));

        var html = $@"<!doctype html><html lang='vi'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>
<title>Báo cáo doanh thu John Chef</title>
<style>body{{font-family:sans-serif;max-width:700px;margin:20px auto;color:#2b1f17;padding:0 12px}}h1,h3{{margin:6px 0}}
.kpi{{display:grid;grid-template-columns:repeat(2,1fr);gap:10px;margin:14px 0}}.box{{border:1px solid #eadfce;border-radius:10px;padding:10px;background:#fffdf9}}
table{{width:100%;border-collapse:collapse;margin:10px 0 18px;font-size:13px}}th,td{{padding:7px;border-bottom:1px solid #eadfce;text-align:left}}th{{background:#faf5ec}}</style></head>
<body><h1>JOHN CHEF · BÁO CÁO DOANH THU</h1><p>Từ ngày <b>{r.From}</b> đến ngày <b>{r.To}</b></p>
<div class='kpi'>
  <div class='box'><small>Doanh thu thuần</small><br><b style='font-size:18px;color:#e26d2d'>{MenuItemDto.FormatMoney(r.Kpi?.Revenue ?? 0)}</b></div>
  <div class='box'><small>Số hóa đơn</small><br><b style='font-size:18px'>{r.Kpi?.Bills ?? 0}</b></div>
  <div class='box'><small>Chi phí nhập</small><br><b style='font-size:18px;color:#d64545'>{MenuItemDto.FormatMoney(r.Chi)}</b></div>
  <div class='box'><small>Lợi nhuận gộp</small><br><b style='font-size:18px;color:#2f9e63'>{MenuItemDto.FormatMoney(r.LoiNhuan)}</b></div>
</div>
<h3>Theo phương thức thanh toán</h3>
<table><thead><tr><th>Hình thức</th><th style='text-align:center'>Số HĐ</th><th style='text-align:right'>Tổng tiền</th></tr></thead><tbody>{methodsHtml}</tbody></table>
<h3>Top món bán chạy</h3>
<table><thead><tr><th>Tên món</th><th style='text-align:center'>Số lượng</th><th style='text-align:right'>Doanh thu</th></tr></thead><tbody>{topHtml}</tbody></table>
<script>window.print();</script></body></html>";

        var path = Path.Combine(FileSystem.CacheDirectory, $"BaoCao_JohnChef_{DateTime.Now:yyyyMMdd_HHmm}.html");
        await File.WriteAllTextAsync(path, html, Encoding.UTF8);
        await Share.Default.RequestAsync(new ShareFileRequest { Title = "Báo cáo doanh thu (Mở bằng Chrome để Lưu PDF)", File = new ShareFile(path) });
    }
}
