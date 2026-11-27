namespace JohnChef.Mobile.DAO;

/// <summary>DAO lưu và đọc cấu hình địa chỉ máy chủ trên bộ nhớ thiết bị.</summary>
public sealed class ServerConfigDao
{
    const string Key = "server_url";

    public string? GetSavedUrl() => Preferences.ContainsKey(Key) ? Preferences.Get(Key, string.Empty) : null;

    public void SaveUrl(string url) => Preferences.Set(Key, url);
}
