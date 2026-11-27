using System.Reflection;
using JohnChef.DAO;

namespace JohnChef.BUS;

/// <summary>Tạo bảng + nạp dữ liệu mẫu lần chạy đầu tiên.</summary>
public static class Bootstrap
{
    static string Res(string name)
    {
        var asm = Assembly.GetExecutingAssembly();
        var n = asm.GetManifestResourceNames().First(x => x.EndsWith(name, StringComparison.OrdinalIgnoreCase));
        using var s = asm.GetManifestResourceStream(n)!; using var r = new StreamReader(s); return r.ReadToEnd();
    }

    public static async Task Run(Db db, ILogger log)
    {
        for (int i = 1; ; i++)
        {
            try { await db.Exec(Res("schema.sql")); break; }
            catch (Exception ex) when (i < 6) { log.LogWarning("DB chưa sẵn sàng ({0}): {1}", i, ex.Message); await Task.Delay(2500 * i); }
        }
        await db.Exec("alter table loai_san_pham add column if not exists icon varchar(40)");
        var adminPw = Environment.GetEnvironmentVariable("ADMIN_PASSWORD") is { Length: >= 5 } ap ? ap : "123456";
        var n = await db.Scalar<long>("select count(*) from nhan_vien");
        if (n == 0)
        {
            log.LogInformation("Nạp dữ liệu mẫu...");
            await db.Exec(Res("seed.sql"));
            var accounts = new Dictionary<string, string> { ["john"] = adminPw, ["Hòa"] = "12345", ["Hân"] = "12345" };
            foreach (var (u, p) in accounts)
                await db.Exec("update nhan_vien set mat_khau=@h where tai_khoan=@u", new { h = Pw.Hash(p), u });
        }
        else if (await db.Scalar<long>("select count(*) from nhan_vien where ma_nv='NV001' and lower(tai_khoan)='admin'") > 0
              && await db.Scalar<long>("select count(*) from nhan_vien where lower(tai_khoan)='john'") == 0)
        {
            log.LogInformation("Cập nhật tài khoản mặc định sang john / Hòa / Hân...");
            await db.Exec("update nhan_vien set ho_ten='John', tai_khoan='john', mat_khau=@h where ma_nv='NV001'", new { h = Pw.Hash(adminPw) });
            await db.Exec("update nhan_vien set ho_ten='Hòa', tai_khoan='Hòa', mat_khau=@h where ma_nv='NV002'", new { h = Pw.Hash("12345") });
            await db.Exec("update nhan_vien set ho_ten='Hân', tai_khoan='Hân', mat_khau=@h where ma_nv='NV003'", new { h = Pw.Hash("12345") });
            await db.Exec("update nhan_vien set tai_khoan=null, mat_khau=null where ma_nv='NV004' and tai_khoan='nhanvien2'");
        }
        if (await db.Scalar<long>("select count(*) from loai_san_pham where ma_loai_sp='L08'") == 0) await db.Exec(Res("seed2.sql"));
        if (await db.Scalar<long>("select count(*) from mon_an where ma_mon='EU01'") == 0) await db.Exec(Res("seed3.sql"));
        // Khôi phục các món M* nếu trước đó bị seed3 cũ ẩn hàng loạt, để trang công khai đủ món như web quản lý
        if (await db.Scalar<long>("select count(*) from mon_an where ma_mon like 'M%' and trang_thai=1") == 0
            && await db.Scalar<long>("select count(*) from mon_an where ma_mon like 'M%' and trang_thai=0") > 0)
        {
            await db.Exec("update mon_an set trang_thai=1 where ma_mon like 'M%' and trang_thai=0");
        }
        await db.Exec(@"update loai_san_pham set icon=case ma_loai_sp
            when 'L01' then 'salad' when 'L02' then 'steak' when 'L03' then 'crab' when 'L04' then 'fries'
            when 'L05' then 'cake' when 'L06' then 'cocktail' when 'L07' then 'star' when 'L08' then 'mountain' else icon end
            where icon is null");
        await db.Exec("delete from yeu_cau_da_xu_ly where ngay < " + Vn.NOW + " - interval '3 days'");
    }
}
