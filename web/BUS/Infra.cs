using System.Collections.Concurrent;
using System.Data.Common;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Channels;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace JohnChef.BUS;

/// <summary>Phát sự kiện thời gian thực (Server-Sent Events) tới mọi thiết bị đang mở app.</summary>
public class EventHub
{
    readonly ConcurrentDictionary<Guid, Channel<string>> _c = new();
    public (Guid, ChannelReader<string>) Subscribe()
    {
        var ch = Channel.CreateBounded<string>(new BoundedChannelOptions(32) { FullMode = BoundedChannelFullMode.DropOldest });
        var id = Guid.NewGuid(); _c[id] = ch; return (id, ch.Reader);
    }
    public void Unsubscribe(Guid id) { if (_c.TryRemove(id, out var ch)) ch.Writer.TryComplete(); }
    public void Publish(string type, object? data = null)
    {
        var msg = JsonSerializer.Serialize(new { type, data });
        foreach (var ch in _c.Values) ch.Writer.TryWrite(msg);
    }
}

/// <summary>Băm mật khẩu PBKDF2-SHA256.</summary>
public static class Pw
{
    public static string Hash(string p)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var h = Rfc2898DeriveBytes.Pbkdf2(p, salt, 60000, HashAlgorithmName.SHA256, 32);
        return $"v1${Convert.ToBase64String(salt)}${Convert.ToBase64String(h)}";
    }
    public static bool Verify(string p, string? stored)
    {
        if (string.IsNullOrEmpty(stored)) return false;
        var s = stored.Split('$'); if (s.Length != 3 || s[0] != "v1") return false;
        try
        {
            var h = Rfc2898DeriveBytes.Pbkdf2(p, Convert.FromBase64String(s[1]), 60000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(h, Convert.FromBase64String(s[2]));
        }
        catch { return false; }
    }
}

/// <summary>Lưu khóa Data Protection (cookie đăng nhập) vào PostgreSQL để không bị đăng xuất khi server khởi động lại.</summary>
public class DbXmlRepository(DbDataSource ds) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements()
    {
        using var c = ds.OpenConnection(); using var cmd = c.CreateCommand();
        cmd.CommandText = "select xml from dp_keys order by id";
        using var r = cmd.ExecuteReader(); var l = new List<XElement>();
        while (r.Read()) l.Add(XElement.Parse(r.GetString(0)));
        return l;
    }
    public void StoreElement(XElement element, string friendlyName)
    {
        using var c = ds.OpenConnection(); using var cmd = c.CreateCommand();
        cmd.CommandText = "insert into dp_keys(name,xml) values(@n,@x)";
        var p1 = cmd.CreateParameter(); p1.ParameterName = "n"; p1.Value = friendlyName; cmd.Parameters.Add(p1);
        var p2 = cmd.CreateParameter(); p2.ParameterName = "x"; p2.Value = element.ToString(SaveOptions.DisableFormatting); cmd.Parameters.Add(p2);
        cmd.ExecuteNonQuery();
    }
}
