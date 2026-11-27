using System.Data.Common;
using System.Net;
using JohnChef.BUS;
using JohnChef.DAO;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.Options;
using Npgsql;
using System.Text.Encodings.Web;
using System.Text.Unicode;

var b = WebApplication.CreateBuilder(args);
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port)) b.WebHost.UseUrls($"http://0.0.0.0:{port}");
b.WebHost.ConfigureKestrel(o => o.AddServerHeader = false);

// ---- Kết nối CSDL: DATABASE_URL (postgres://...) hoặc ConnectionStrings:Default ----
static string ConnString(IConfiguration c)
{
    var url = c["DATABASE_URL"];
    if (string.IsNullOrWhiteSpace(url)) return c.GetConnectionString("Default")!;
    if (!url.StartsWith("postgres", StringComparison.OrdinalIgnoreCase)) return url;
    var u = new Uri(url); var ui = u.UserInfo.Split(':', 2);
    static string Q(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
    var sslOff = u.Host is "localhost" or "127.0.0.1" || url.Contains("sslmode=disable");
    return $"Host={u.Host};Port={(u.Port > 0 ? u.Port : 5432)};Database={Q(u.AbsolutePath.TrimStart('/'))};Username={Q(Uri.UnescapeDataString(ui[0]))};" +
           $"Password={Q(ui.Length > 1 ? Uri.UnescapeDataString(ui[1]) : "")};SSL Mode={(sslOff ? "Disable" : "Require")};Trust Server Certificate=true;" +
           "Maximum Pool Size=12;Minimum Pool Size=0;Connection Idle Lifetime=60;Timeout=25;Command Timeout=30";
}
b.Services.AddSingleton<DbDataSource>(_ => NpgsqlDataSource.Create(ConnString(b.Configuration)));
b.Services.AddSingleton<Db>();
b.Services.AddSingleton<EventHub>();
b.Services.AddSingleton<PosService>();
b.Services.AddSingleton<CrudService>();
b.Services.AddSingleton<CatalogService>();
b.Services.AddSingleton<ReportService>();
b.Services.AddSingleton<ReviewService>();
b.Services.AddSingleton<ImageService>();
b.Services.AddMemoryCache();
b.Services.AddWebEncoders(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

b.Services.AddDataProtection().SetApplicationName("johnchef");
b.Services.AddSingleton<IConfigureOptions<KeyManagementOptions>>(sp =>
    new ConfigureOptions<KeyManagementOptions>(o => o.XmlRepository = new DbXmlRepository(sp.GetRequiredService<DbDataSource>())));

b.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/dang-nhap"; o.AccessDeniedPath = "/dang-nhap"; o.Cookie.Name = "jc.auth"; o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax; o.ExpireTimeSpan = TimeSpan.FromDays(30); o.SlidingExpiration = true;
    o.Events.OnRedirectToLogin = c => { if (c.Request.Path.StartsWithSegments("/api")) c.Response.StatusCode = 401; else c.Response.Redirect(c.RedirectUri); return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = c => { if (c.Request.Path.StartsWithSegments("/api")) c.Response.StatusCode = 403; else c.Response.Redirect("/app"); return Task.CompletedTask; };
});
b.Services.AddAuthorization();
b.Services.AddControllersWithViews().AddRazorOptions(o =>
{
    o.ViewLocationFormats.Clear();
    o.ViewLocationFormats.Add("/GUI/Views/{1}/{0}.cshtml");
    o.ViewLocationFormats.Add("/GUI/Views/Shared/{0}.cshtml");
});
b.Services.Configure<ForwardedHeadersOptions>(o => { o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto; o.KnownNetworks.Clear(); o.KnownProxies.Clear(); });
b.Services.AddResponseCompression(o =>
{
    o.EnableForHttps = true; o.Providers.Add<BrotliCompressionProvider>(); o.Providers.Add<GzipCompressionProvider>();
    o.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["image/svg+xml", "application/manifest+json", "application/json"]);
});
b.Services.Configure<BrotliCompressionProviderOptions>(o => o.Level = System.IO.Compression.CompressionLevel.Fastest);

var app = b.Build();
app.UseForwardedHeaders();
app.UseResponseCompression();

// ---- Xử lý lỗi thống nhất (JSON cho /api) ----
app.Use(async (ctx, next) =>
{
    try { await next(); }
    catch (Exception ex) when (!ctx.Response.HasStarted && ctx.Request.Path.StartsWithSegments("/api"))
    {
        var log = ctx.RequestServices.GetRequiredService<ILogger<Program>>();
        (int code, string msg) = ex switch
        {
            AppEx a => (a.Code, a.Message),
            DbException d when d.SqlState == "23505" => (409, "Dữ liệu đã tồn tại (trùng mã hoặc trùng giá trị duy nhất)"),
            DbException d when d.SqlState == "23503" => (409, "Dữ liệu đang được sử dụng ở nơi khác nên không thể xóa/sửa"),
            DbException d when d.SqlState is "22001" or "22003" or "23514" or "22P02" => (400, "Giá trị nhập vào không hợp lệ hoặc quá lớn"),
            _ => (500, ctx.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment() ? "Lỗi hệ thống: " + ex.Message : "Lỗi hệ thống, vui lòng thử lại")
        };
        if (code == 500) log.LogError(ex, "API error {Path}", ctx.Request.Path);
        ctx.Response.StatusCode = code; await ctx.Response.WriteAsJsonAsync(new { error = msg });
    }
});
// Chống CSRF cho API ghi dữ liệu: bắt buộc header tùy biến
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/api") && !HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method) && ctx.Request.Headers["X-JC"] != "1")
    { ctx.Response.StatusCode = 400; await ctx.Response.WriteAsJsonAsync(new { error = "Yêu cầu không hợp lệ" }); return; }
    await next();
});

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = c =>
    {
        var n = c.File.Name; var h = c.Context.Response.Headers;
        var path = c.Context.Request.Path.Value ?? "";
        h.CacheControl = n is "sw.js" or "manifest.webmanifest" or "offline.html" ? "no-cache"
            : c.Context.Request.Query.ContainsKey("v") || path.StartsWith("/fonts/") ? "public,max-age=31536000,immutable" : "public,max-age=3600";
    }
});
app.UseAuthentication(); app.UseAuthorization();
app.MapControllers();

await Bootstrap.Run(app.Services.GetRequiredService<Db>(), app.Services.GetRequiredService<ILogger<Program>>());
app.Run();
