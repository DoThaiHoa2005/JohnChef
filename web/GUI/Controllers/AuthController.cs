using System.Collections.Concurrent;
using System.Security.Claims;
using JohnChef.BUS;
using JohnChef.DAO;
using JohnChef.DTO;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JohnChef.GUI.Controllers;

public class AuthController(Db db) : Controller
{
    static readonly ConcurrentDictionary<string, (int n, DateTime until)> Fails = new();

    [HttpGet("/dang-nhap")]
    public IActionResult Login(string? returnUrl) =>
        User.Identity?.IsAuthenticated == true ? Redirect("/app") : View("~/GUI/Views/Account/Login.cshtml", new LoginVm(null, null, returnUrl, null));

    [HttpPost("/dang-nhap"), ValidateAntiForgeryToken]
    public async Task<IActionResult> LoginPost(LoginVm m)
    {
        var u = (m.Username ?? "").Trim();
        var key = (HttpContext.Connection.RemoteIpAddress?.ToString() ?? "?") + "|" + u.ToLowerInvariant();
        if (Fails.TryGetValue(key, out var f) && f.n >= 8 && f.until > DateTime.UtcNow)
            return View("~/GUI/Views/Account/Login.cshtml", m with { Password = null, Error = "Đăng nhập sai quá nhiều lần, thử lại sau 5 phút." });
        var row = await db.One("select ma_nv, ho_ten, vai_tro, mat_khau from nhan_vien where lower(tai_khoan)=lower(@u) and trang_thai=1", new { u });
        if (row == null || !Pw.Verify(m.Password ?? "", (string?)row["mat_khau"]))
        {
            Fails.AddOrUpdate(key, (1, DateTime.UtcNow.AddMinutes(5)), (_, o) => (o.n + 1, DateTime.UtcNow.AddMinutes(5)));
            return View("~/GUI/Views/Account/Login.cshtml", m with { Password = null, Error = "Sai tên đăng nhập hoặc mật khẩu." });
        }
        Fails.TryRemove(key, out _);
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, (string)row["ma_nv"]!), new(ClaimTypes.Name, (string)row["ho_ten"]!), new(ClaimTypes.Role, (string)row["vai_tro"]!) };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30) });
        return LocalRedirect(Url.IsLocalUrl(m.ReturnUrl) && m.ReturnUrl != "/" ? m.ReturnUrl! : "/app");
    }

    [HttpPost("/dang-xuat"), Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/dang-nhap?out=1");
    }

    [HttpGet("/app"), Authorize]
    public IActionResult Home() => Redirect((Request.Headers.UserAgent.ToString().Contains("Mobi", StringComparison.OrdinalIgnoreCase)) ? (User.IsInRole("nhanvien") ? "/trang-chu" : "/dashboard") : User.IsInRole("nhanvien") ? "/pos" : "/dashboard");
}
