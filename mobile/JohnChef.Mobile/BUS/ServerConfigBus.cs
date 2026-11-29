using JohnChef.Mobile.DTO;

namespace JohnChef.Mobile.BUS;

/// <summary>BUS cấu hình kết nối máy chủ production cố định cho bản phát hành.</summary>
public sealed class ServerConfigBus
{
    const string DefaultUrl = "https://johnchef.onrender.com";

    public ServerConfig GetConfig() => new(DefaultUrl);
}
