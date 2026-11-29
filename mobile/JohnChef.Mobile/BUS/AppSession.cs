using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.BUS;

/// <summary>BUS quản lý phiên đăng nhập nhân viên trên mobile.</summary>
public sealed class AppSession
{
    public static AppSession Current { get; } = new();

    public AuthUser? User { get; private set; }
    public bool IsAuthenticated => User != null;

    public async Task<AuthUser?> TryRestoreAsync()
    {
        try
        {
            User = await ApiClient.Shared.GetAsync<AuthUser>("/api/auth/me");
            return User;
        }
        catch
        {
            User = null;
            return null;
        }
    }

    public async Task<AuthUser> LoginAsync(string username, string password)
    {
        var user = await ApiClient.Shared.PostAsync<object, AuthUser>("/api/auth/login", new { username, password });
        User = user ?? throw new InvalidOperationException("Không nhận được thông tin tài khoản.");
        return User;
    }

    public async Task LogoutAsync()
    {
        try { await ApiClient.Shared.PostAsync("/api/auth/logout", new { }); } catch { }
        ApiClient.Shared.ClearCookies();
        User = null;
    }
}
