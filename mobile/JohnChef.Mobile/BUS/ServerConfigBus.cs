using JohnChef.Mobile.DAO;
using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.BUS;

/// <summary>BUS xử lý nghiệp vụ kết nối máy chủ và kiểm tra điều hướng WebView.</summary>
public sealed class ServerConfigBus
{
    // 10.0.2.2 = máy tính chủ nhìn từ Android Emulator. Máy thật: nhập IP LAN hoặc link Render.
    const string DefaultUrl = "http://10.0.2.2:5000";
    readonly ServerConfigDao _dao = new();

    public ServerConfig GetConfig()
    {
        var saved = _dao.GetSavedUrl();
        var baseUrl = string.IsNullOrWhiteSpace(saved) ? DefaultUrl : Normalize(saved);
        return new ServerConfig(baseUrl);
    }

    public bool TrySaveUrl(string? input, out string normalizedOrError)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            normalizedOrError = "Địa chỉ máy chủ không được để trống.";
            return false;
        }
        var url = Normalize(input);
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            normalizedOrError = "Địa chỉ phải bắt đầu bằng http:// hoặc https://";
            return false;
        }
        _dao.SaveUrl(url);
        normalizedOrError = url;
        return true;
    }

    public static bool IsConnectionFailure(WebNavigationResult result)
        => result is not (WebNavigationResult.Success or WebNavigationResult.Cancel);

    static string Normalize(string raw) => raw.Trim().TrimEnd('/');
}
