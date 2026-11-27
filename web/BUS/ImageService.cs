using System.Security.Cryptography;
using JohnChef.DAO;
using Microsoft.Extensions.Caching.Memory;

namespace JohnChef.BUS;

/// <summary>Lưu ảnh món do người dùng tải lên từ máy tính vào PostgreSQL (không phụ thuộc ổ đĩa của máy chủ).</summary>
public class ImageService(Db db, IMemoryCache cache, EventHub hub)
{
    const int MAX = 6_000_000;
    static string? Sniff(byte[] b)
    {
        if (b.Length > 12 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
        if (b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return "image/png";
        if (b.Length > 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return "image/webp";
        return null;
    }

    public async Task<string> Save(string ma, byte[] bytes, string? source)
    {
        var mime = Sniff(bytes) ?? throw new AppEx("File không phải ảnh JPEG/PNG/WebP");
        if (bytes.Length > MAX) throw new AppEx("Ảnh quá lớn (tối đa 6 MB)");
        if (await db.Scalar<long>("select count(*) from mon_an where ma_mon=@m", new { m = ma }) == 0) throw new AppEx("Không tìm thấy món", 404);
        var etag = Convert.ToHexString(SHA1.HashData(bytes))[..10].ToLowerInvariant(); var url = $"/img/m/{ma}?v={etag}";
        await db.Tx(async s =>
        {
            await s.Exec($@"insert into anh_mon(ma_mon,noi_dung,mime,etag,nguon,ngay) values(@m,@b,@t,@e,@n,{Vn.NOW})
                on conflict(ma_mon) do update set noi_dung=excluded.noi_dung, mime=excluded.mime, etag=excluded.etag, nguon=excluded.nguon, ngay=excluded.ngay",
                new { m = ma, b = bytes, t = mime, e = etag, n = source });
            await s.Exec("update mon_an set hinh_anh=@u where ma_mon=@m", new { u = url, m = ma });
            return 0;
        });
        cache.Remove("menu"); hub.Publish("menu");
        return url;
    }

    public async Task Remove(string ma)
    {
        await db.Exec("delete from anh_mon where ma_mon=@m", new { m = ma });
        await db.Exec("update mon_an set hinh_anh='🍽️' where ma_mon=@m", new { m = ma });
        cache.Remove("menu"); hub.Publish("menu");
    }

    public Task<string?> Etag(string ma) => db.Scalar<string>("select etag from anh_mon where ma_mon=@m", new { m = ma });

    public async Task<(byte[], string, string)?> Get(string ma)
    {
        var r = await db.One("select noi_dung, mime, etag from anh_mon where ma_mon=@m", new { m = ma });
        return r == null ? null : ((byte[])r["noi_dung"]!, (string)r["mime"]!, (string)r["etag"]!);
    }
}
