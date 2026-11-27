namespace JohnChef.Mobile.DTO;

/// <summary>DTO cấu hình kết nối máy chủ của ứng dụng Mobile.</summary>
public sealed record ServerConfig(string BaseUrl)
{
    public string PublicUrl => BaseUrl.TrimEnd('/') + "/";
}
