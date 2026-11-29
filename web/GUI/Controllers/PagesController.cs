using System.Security.Claims;
using System.Text.Json;
using JohnChef.BUS;
using JohnChef.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JohnChef.GUI.Controllers;

/// <summary>GUI Controller của các trang giao diện (View). Dữ liệu được nạp qua API JSON để nhanh và dùng được offline.</summary>
[Authorize]
public class PagesController(IConfiguration cfg) : Controller
{
    IActionResult Page(string view, string key, string title)
    { ViewBag.Page = key; ViewBag.Title = title; return View(view); }

    [HttpGet("/trang-chu")] public IActionResult Home() => !User.IsInRole("nhanvien") ? Redirect("/dashboard") : Page("~/GUI/Views/Home/Home.cshtml", "trang-chu", "Trang chủ");
    [Authorize(Roles = "admin,quanly"), HttpGet("/dashboard")] public IActionResult Dashboard() => Page("~/GUI/Views/Home/Dashboard.cshtml", "dashboard", "Tổng quan");
    [HttpGet("/pos")] public IActionResult Pos() { ViewBag.Bank = JsonSerializer.Serialize(new { id = cfg["Bank:Id"], acc = cfg["Bank:Account"], name = cfg["Bank:Name"] }); return Page("~/GUI/Views/Pos/Index.cshtml", "pos", "Bàn & Order"); }
    [HttpGet("/kitchen")] public IActionResult Kitchen() => Page("~/GUI/Views/Kitchen/Index.cshtml", "kitchen", "Bếp (KDS)");
    [HttpGet("/invoices")] public IActionResult Invoices() => Page("~/GUI/Views/Invoices/Index.cshtml", "invoices", "Hóa đơn");
    [Authorize(Roles = "admin,quanly"), HttpGet("/thuc-don")] public IActionResult Menu() => Page("~/GUI/Views/Menu/Index.cshtml", "menu", "Thực đơn & công thức");
    [Authorize(Roles = "admin,quanly"), HttpGet("/nhap-hang")] public IActionResult Inventory() => Page("~/GUI/Views/Inventory/Receipts.cshtml", "nhap-hang", "Nhập hàng");
    [Authorize(Roles = "admin,quanly"), HttpGet("/bao-cao")] public IActionResult Reports() => Page("~/GUI/Views/Reports/Index.cshtml", "bao-cao", "Báo cáo doanh thu");

    [HttpGet("/m/{key}")]
    public IActionResult Crud(string key)
    {
        var e = Meta.Get(key); if (e == null) return NotFound();
        if (!e.Roles.Split(',').Contains(User.FindFirstValue(ClaimTypes.Role))) return Forbid();
        ViewBag.Page = key; ViewBag.Title = e.Title;
        return View("~/GUI/Views/Crud/Index.cshtml", e);
    }
}

/// <summary>
/// Cổng vào giao diện MOBILE (/mobile).
/// - Trên điện thoại thật: chuyển thẳng vào app (/) giao diện công khai trước.
/// - Trên máy tính: hiện khung điện thoại (iframe 412px) để xem/chạy thử app mobile ngay trong Visual Studio / trình duyệt.
/// </summary>
public class MobileController : Controller
{
    [HttpGet("/mobile")]
    public IActionResult Index()
    {
        Response.Headers.CacheControl = "no-cache";
        return View("~/GUI/Views/Mobile/Index.cshtml");
    }

    /// <summary>
    /// Tải APK. Ưu tiên biến môi trường APK_URL (vd link GitHub Releases) để Render không phải phát file nặng.
    /// Không có APK_URL thì phát file trong wwwroot/apk/ (hỗ trợ tải tiếp khi đứt mạng).
    /// </summary>
    [HttpGet("/download-apk")]
    public IActionResult DownloadApk([FromServices] IWebHostEnvironment env, [FromServices] IConfiguration cfg)
    {
        var ext = cfg["APK_URL"];
        if (!string.IsNullOrWhiteSpace(ext) && Uri.TryCreate(ext, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps)
            return Redirect(u.ToString());

        var apkDir = Path.Combine(env.WebRootPath, "apk");
        string? apkPath = null;
        if (Directory.Exists(apkDir))
            apkPath = Directory.GetFiles(apkDir, "*.apk").OrderByDescending(f => new FileInfo(f).LastWriteTime).FirstOrDefault();

        if (apkPath != null)
        {
            Response.Headers.CacheControl = "public,max-age=3600";
            return PhysicalFile(apkPath, "application/vnd.android.package-archive", Path.GetFileName(apkPath), enableRangeProcessing: true);
        }

        // Nếu không có APK, redirect về trang chính với flag hướng dẫn
        return Redirect("/?install=1");
    }
}

/// <summary>Trang công khai: thực đơn + đặt bàn + đánh giá qua QR.</summary>
public class PublicController(PosService pos, ReviewService review) : Controller
{
    [HttpGet("/")]
    public async Task<IActionResult> Index()
    {
        Response.Headers.CacheControl = "no-cache";
        return View("~/GUI/Views/Home/Public.cshtml", await pos.Menu());
    }

    [HttpGet("/r/{token}")]
    public async Task<IActionResult> Review(string token)
    {
        Response.Headers.CacheControl = "no-store";
        var m = await review.Load(token);
        ViewBag.Token = token;
        return View("~/GUI/Views/Review/Index.cshtml", m);
    }

    /// <summary>/healthz = nhẹ (không đụng CSDL). /healthz?deep=1 = ping cả CSDL — dùng cho UptimeRobot để Render + Neon không ngủ.</summary>
    [HttpGet("/healthz")]
    public async Task<IActionResult> Health(bool deep, [FromServices] JohnChef.DAO.Db db)
    {
        if (deep) await db.Scalar<int>("select 1");
        return Content("ok");
    }

    [HttpGet("/img/m/{ma}")]
    public async Task<IActionResult> Dish(string ma, [FromServices] ImageService img)
    {
        var et = await img.Etag(ma); if (et == null) return NotFound();
        var tag = $"\"{et}\"";
        Response.Headers.ETag = tag;
        Response.Headers.CacheControl = Request.Query.ContainsKey("v") ? "public,max-age=31536000,immutable" : "public,max-age=300";
        if (Request.Headers.IfNoneMatch == tag) return StatusCode(304);
        var r = await img.Get(ma); if (r == null) return NotFound();
        var (bytes, mime, etag) = r.Value;
        Response.Headers.CacheControl = Request.Query.ContainsKey("v") ? "public,max-age=31536000,immutable" : "public,max-age=300";
        return File(bytes, mime);
    }
}
