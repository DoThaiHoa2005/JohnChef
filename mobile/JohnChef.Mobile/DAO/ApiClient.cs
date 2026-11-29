using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using JohnChef.Mobile.BUS;

namespace JohnChef.Mobile.DAO;

/// <summary>DAO HTTP dùng chung CookieContainer để gọi API JSON của JohnChef.Web.</summary>
public sealed class ApiClient
{
    public static ApiClient Shared { get; } = new();

    readonly CookieContainer _cookies = new();
    readonly HttpClient _http;
    readonly ServerConfigBus _cfg = new();

    static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    ApiClient()
    {
        var handler = new HttpClientHandler
        {
            CookieContainer = _cookies,
            UseCookies = true
        };
        _http = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(20)
        };
        _http.DefaultRequestHeaders.Add("X-JC", "1");
    }

    public string BaseUrl => _cfg.GetConfig().BaseUrl;

    public string ResolveImageUrl(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "";
        if (path.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return path;
        return BaseUrl + (path.StartsWith('/') ? path : "/" + path);
    }

    public async Task<T?> GetAsync<T>(string path, CancellationToken ct = default)
    {
        using var res = await _http.GetAsync(BaseUrl + path, ct);
        await EnsureSuccess(res);
        return await res.Content.ReadFromJsonAsync<T>(JsonOpts, ct);
    }

    public async Task<TRes?> PostAsync<TReq, TRes>(string path, TReq body, CancellationToken ct = default)
    {
        using var res = await _http.PostAsJsonAsync(BaseUrl + path, body, JsonOpts, ct);
        await EnsureSuccess(res);
        return await res.Content.ReadFromJsonAsync<TRes>(JsonOpts, ct);
    }

    public async Task PostAsync<TReq>(string path, TReq body, CancellationToken ct = default)
    {
        using var res = await _http.PostAsJsonAsync(BaseUrl + path, body, JsonOpts, ct);
        await EnsureSuccess(res);
    }

    public async Task DeleteAsync(string path, CancellationToken ct = default)
    {
        using var res = await _http.DeleteAsync(BaseUrl + path, ct);
        await EnsureSuccess(res);
    }

    public void ClearCookies()
    {
        if (Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri))
        {
            foreach (Cookie c in _cookies.GetCookies(uri))
                c.Expired = true;
        }
    }

    static async Task EnsureSuccess(HttpResponseMessage res)
    {
        if (res.IsSuccessStatusCode) return;
        var text = await res.Content.ReadAsStringAsync();
        string? msg = null;
        try
        {
            using var doc = JsonDocument.Parse(text);
            if (doc.RootElement.TryGetProperty("message", out var m)) msg = m.GetString();
            else if (doc.RootElement.TryGetProperty("error", out var e)) msg = e.GetString();
        }
        catch { }

        if (res.StatusCode == HttpStatusCode.Unauthorized)
            throw new UnauthorizedAccessException(msg ?? "Phiên đăng nhập đã hết hạn.");

        throw new HttpRequestException(msg ?? $"Lỗi máy chủ ({(int)res.StatusCode}).");
    }
}
