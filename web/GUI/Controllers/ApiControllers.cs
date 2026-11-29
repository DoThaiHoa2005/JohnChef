using System.Security.Claims;
using System.Text.Json;
using JohnChef.BUS;
using JohnChef.DAO;
using JohnChef.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JohnChef.GUI.Controllers;

public abstract class ApiBase : ControllerBase
{
    protected string Me => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    protected string Role => User.FindFirstValue(ClaimTypes.Role)!;
}

[ApiController, Authorize]
public class EventsController(EventHub hub) : ControllerBase
{
    /// <summary>Server-Sent Events: đẩy thay đổi (bàn, bếp, kho...) tới mọi thiết bị theo thời gian thực.</summary>
    [HttpGet("/api/events")]
    public async Task Events(CancellationToken ct)
    {
        Response.Headers.ContentType = "text/event-stream"; Response.Headers.CacheControl = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";
        var (id, rd) = hub.Subscribe();
        try
        {
            await Response.WriteAsync("retry: 3000\n\n", ct); await Response.Body.FlushAsync(ct);
            while (!ct.IsCancellationRequested)
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct); cts.CancelAfter(20000);
                try { if (await rd.WaitToReadAsync(cts.Token)) while (rd.TryRead(out var m)) await Response.WriteAsync($"data: {m}\n\n", ct); }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested) { await Response.WriteAsync(": ping\n\n", ct); }
                await Response.Body.FlushAsync(ct);
            }
        }
        catch (OperationCanceledException) { }
        finally { hub.Unsubscribe(id); }
    }
}

[ApiController, Authorize, Route("api/pos")]
public class PosApi(PosService pos) : ApiBase
{
    [HttpGet("tables")] public async Task<IActionResult> Tables() => Ok(await pos.Tables());
    [HttpGet("menu")] public async Task<IActionResult> Menu() => Ok(await pos.Menu());
    [HttpGet("booking/{maDat:int}")] public async Task<IActionResult> Booking(int maDat) => Ok(await pos.BookingItems(maDat));
    [HttpGet("order/{maBan}")] public async Task<IActionResult> Order(string maBan) => Ok(await pos.Order(maBan));
    [HttpPost("order")] public async Task<IActionResult> Add(OrderReq r) => Ok(await pos.AddItems(r, Me));
    [HttpPost("line")] public async Task<IActionResult> Line(LineReq r) { await pos.SetLine(r, Role); return Ok(new { ok = true }); }
    [HttpPost("item-status")] public async Task<IActionResult> Status(StatusReq r) { await pos.SetItemStatus(r); return Ok(new { ok = true }); }
    [HttpPost("cancel")] public async Task<IActionResult> Cancel([FromBody] JsonElement b) { await pos.CancelBill(b.GetProperty("maHoaDon").GetString()!, Role); return Ok(new { ok = true }); }
    [HttpPost("reserve")] public async Task<IActionResult> Reserve(ReserveReq r) { await pos.Reserve(r); return Ok(new { ok = true }); }
    [HttpPost("table-status")] public async Task<IActionResult> Table(BanStatusReq r) { await pos.SetTable(r); return Ok(new { ok = true }); }
    [HttpPost("voucher-check")] public async Task<IActionResult> Voucher(VoucherReq r) => Ok(await pos.CheckVoucher(r));
    [HttpGet("customer")] public async Task<IActionResult> Customer(string phone) => Ok(new { customer = await pos.FindCustomer(phone) });
    [HttpPost("pay")] public async Task<IActionResult> Pay(PayReq r) => Ok(await pos.Pay(r, Me));
    [HttpGet("/api/kitchen")] public async Task<IActionResult> Kitchen() => Ok(await pos.Kitchen());
    [HttpGet("/api/kitchen/count")] public async Task<IActionResult> KitchenCount() => Ok(await pos.KitchenCount());
}

[ApiController, Authorize, Route("api/crud")]
public class CrudApi(CrudService crud) : ApiBase
{
    E Entity(string key)
    {
        var e = Meta.Get(key) ?? throw new AppEx("Không tìm thấy chức năng", 404);
        if (!e.Roles.Split(',').Contains(Role)) throw new AppEx("Bạn không có quyền truy cập chức năng này", 403);
        return e;
    }
    [HttpGet("{key}")] public async Task<IActionResult> List(string key, string? q) => Ok(await crud.List(Entity(key), q));
    [HttpPost("{key}")] public async Task<IActionResult> Save(string key, [FromBody] JsonElement body) => Ok(await crud.Save(Entity(key), body, Role));
    [HttpDelete("{key}/{id}")] public async Task<IActionResult> Delete(string key, string id) { await crud.Delete(Entity(key), id, Me); return Ok(new { ok = true }); }
}

[ApiController, Authorize(Roles = "admin,quanly")]
public class CatalogApi(CatalogService cat) : ApiBase
{
    [HttpGet("api/menu/items")] public async Task<IActionResult> Items() => Ok(await cat.Items());
    [HttpGet("api/menu/item/{ma}")] public async Task<IActionResult> Item(string ma) => Ok(await cat.Item(ma));
    [HttpPost("api/menu/item")] public async Task<IActionResult> Save(ItemReq r) => Ok(await cat.SaveItem(r));
    [HttpDelete("api/menu/item/{ma}")] public async Task<IActionResult> Del(string ma) => Ok(await cat.DeleteItem(ma));
    [HttpGet("api/inv/receipts")] public async Task<IActionResult> Receipts(string? q) => Ok(await cat.Receipts(q));
    [HttpGet("api/inv/receipt/{id}")] public async Task<IActionResult> Receipt(string id) => Ok(await cat.Receipt(id));
    [HttpPost("api/inv/receipt")] public async Task<IActionResult> SaveReceipt(ReceiptReq r) => Ok(await cat.SaveReceipt(r));
    [HttpPost("api/inv/receipt-cancel")] public async Task<IActionResult> Cancel([FromBody] JsonElement b) { await cat.CancelReceipt(b.GetProperty("id").GetString()!); return Ok(new { ok = true }); }
}

[ApiController, Authorize]
public class ReportApi(ReportService rep) : ApiBase
{
    [Authorize(Roles = "admin,quanly"), HttpGet("api/dashboard")] public async Task<IActionResult> Dashboard(string? range) => Ok(await rep.Dashboard(range));
    [HttpGet("api/home")] public async Task<IActionResult> Home() => Ok(await rep.Home(Role is "admin" or "quanly"));
    [Authorize(Roles = "admin,quanly"), HttpGet("api/reports/summary")] public async Task<IActionResult> Summary(string? from, string? to) => Ok(await rep.Summary(from, to));
    [Authorize(Roles = "admin,quanly"), HttpGet("api/reports/pivot")] public async Task<IActionResult> Pivot(string by, int? year) => Ok(await rep.Pivot(by, year ?? Vn.Today.Year));
    [HttpGet("api/invoices")] public async Task<IActionResult> Invoices(string? from, string? to, string? q, string? status, string? method) => Ok(await rep.Invoices(from, to, q, status, method));
    [HttpGet("api/invoices/{id}")] public async Task<IActionResult> Invoice(string id) => Ok(await rep.Invoice(id));
}

[ApiController, AllowAnonymous]
public class PublicApi(ReviewService review, PosService pos) : ControllerBase
{
    [HttpGet("api/public/menu")] public async Task<IActionResult> Menu() => Ok(await pos.Menu());
    [HttpPost("api/public/book")] public async Task<IActionResult> Book(PublicBookingReq r) => Ok(await pos.PublicBook(r));
    [HttpPost("api/public/review")] public async Task<IActionResult> Review(ReviewReq r) => Ok(await review.Submit(r));
}

[ApiController, Route("api/auth")]
public class AuthApi(Db db) : ControllerBase
{
    [HttpGet("me"), Authorize]
    public IActionResult Me() => Ok(new
    {
        id = User.FindFirstValue(ClaimTypes.NameIdentifier),
        name = User.FindFirstValue(ClaimTypes.Name),
        role = User.FindFirstValue(ClaimTypes.Role)
    });

    [HttpPost("login"), AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginVm m)
    {
        var u = (m.Username ?? "").Trim();
        var row = await db.One("select ma_nv, ho_ten, vai_tro, mat_khau from nhan_vien where lower(tai_khoan)=lower(@u) and trang_thai=1", new { u });
        if (row == null || !Pw.Verify(m.Password ?? "", (string?)row["mat_khau"]))
            return Unauthorized(new { message = "Sai tên đăng nhập hoặc mật khẩu." });

        var id = (string)row["ma_nv"]!;
        var name = (string)row["ho_ten"]!;
        var role = (string)row["vai_tro"]!;
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, id), new(ClaimTypes.Name, name), new(ClaimTypes.Role, role) };
        await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignInAsync(
            HttpContext,
            Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)),
            new Microsoft.AspNetCore.Authentication.AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30) });

        return Ok(new { id, name, role });
    }

    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout()
    {
        await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignOutAsync(
            HttpContext,
            Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { ok = true });
    }
}

[ApiController, Authorize(Roles = "admin,quanly")]
public class ImagesApi(ImageService img) : ControllerBase
{
    [HttpPost("api/img/upload"), RequestSizeLimit(7_000_000)]
    public async Task<IActionResult> Upload(string ma)
    {
        using var ms = new MemoryStream(); await Request.Body.CopyToAsync(ms);
        if (ms.Length == 0) throw new AppEx("Chưa chọn ảnh");
        return Ok(new { ok = true, url = await img.Save(ma, ms.ToArray(), "Tải lên từ máy tính") });
    }
    [HttpDelete("api/img/{ma}")] public async Task<IActionResult> Remove(string ma) { await img.Remove(ma); return Ok(new { ok = true }); }
}
