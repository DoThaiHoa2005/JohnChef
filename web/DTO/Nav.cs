namespace JohnChef.DTO;

public record NavItem(string Key, string Href, string Label, string Icon, string Roles, bool Primary = false, string? Group = null);
public record NavGroup(string Key, string Label, string Icon);

public static class Nav
{
    const string ALL = "admin,quanly,nhanvien", MGR = "admin,quanly";
    public static readonly NavGroup[] Groups = [new("kho", "Kho", "box"), new("khach", "Khách hàng", "users"), new("caidat", "Cài đặt", "gear")];
    public static readonly NavItem[] Items =
    [
        new("trang-chu","/trang-chu","Trang chủ","home",ALL,true),
        new("dashboard","/dashboard","Tổng quan","grid",MGR,true),
        new("pos","/pos","Bàn & Order","utensils",ALL,true),
        new("kitchen","/kitchen","Bếp (KDS)","flame",ALL,true),
        new("invoices","/invoices","Hóa đơn","receipt",ALL,true),
        new("menu","/thuc-don","Thực đơn","book",MGR),
        new("nguyen-lieu","/m/nguyen-lieu","Nguyên vật liệu","box",MGR,false,"kho"),
        new("nhap-hang","/nhap-hang","Nhập hàng","download",MGR,false,"kho"),
        new("nha-cung-cap","/m/nha-cung-cap","Nhà cung cấp","truck",MGR,false,"kho"),
        new("khach-hang","/m/khach-hang","Khách hàng","users",MGR,false,"khach"),
        new("khuyen-mai","/m/khuyen-mai","Voucher","tag",MGR,false,"khach"),
        new("voucher-qr","/m/voucher-qr","Voucher QR đã phát","qr",MGR,false,"khach"),
        new("danh-gia","/m/danh-gia","Đánh giá","star",MGR,false,"khach"),
        new("bao-cao","/bao-cao","Báo cáo","chart",MGR),
        new("nhan-vien","/m/nhan-vien","Nhân viên","id",MGR,false,"caidat"),
        new("tai-khoan","/m/tai-khoan","Tài khoản & phân quyền","shield","admin",false,"caidat"),
        new("ban","/m/ban","Cấu hình bàn","table",MGR,false,"caidat"),
        new("loai-san-pham","/m/loai-san-pham","Loại món","list",MGR,false,"caidat"),
    ];
}
