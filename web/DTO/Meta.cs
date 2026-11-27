namespace JohnChef.DTO;

/// <summary>Mô tả một trường dữ liệu (dùng cho CRUD tổng quát + form tự sinh).</summary>
public record F(string N, string L, string T = "text", bool Req = false, bool List = true, string? O = null, bool Ro = false, bool Admin = false);

/// <summary>Mô tả một thực thể quản lý (bảng).</summary>
public record E(string Key, string Table, string Title, string Pk, string? Prefix, string Roles, F[] Fields,
    string? Sql = null, string Order = "1", bool Create = true, bool Edit = true, bool Delete = true,
    bool PkInt = false, bool Upper = false, string? Icon = null);

public static class Meta
{
    const string STATUS = "1|Hoạt động;0|Ngừng";
    const string FACTOR = "(case when ct.don_vi_tinh in ('g','ml') and nl.don_vi_tinh in ('kg','l') then 1000.0 else 1.0 end)";

    public static readonly E[] All =
    [
        new("khach-hang","khach_hang","Khách hàng","ma_khach_hang","KH","admin,quanly",[
            new("ma_khach_hang","Mã KH","pk"), new("ten_khach_hang","Tên khách hàng","text",true),
            new("so_dien_thoai","Số điện thoại"), new("dia_chi","Địa chỉ"), new("diem_tich_luy","Điểm tích lũy","int")],
            Order:"2", Icon:"users"),

        new("nha-cung-cap","nha_cung_cap","Nhà cung cấp","ma_ncc","NCC","admin,quanly",[
            new("ma_ncc","Mã NCC","pk"), new("ten_ncc","Tên nhà cung cấp","text",true), new("so_dien_thoai","Điện thoại"),
            new("dia_chi","Địa chỉ"), new("email","Email"), new("trang_thai","Trạng thái","status",false,true,STATUS)],
            Order:"2", Icon:"truck"),

        new("nhan-vien","nhan_vien","Nhân viên","ma_nv","NV","admin,quanly",[
            new("ma_nv","Mã NV","pk"), new("ho_ten","Họ tên","text",true), new("gioi_tinh","Giới tính","bool",false,true,"true|Nam;false|Nữ"),
            new("ngay_sinh","Ngày sinh","date"), new("so_dien_thoai","Điện thoại"), new("dia_chi","Địa chỉ"),
            new("vai_tro","Vai trò","select",false,true,"admin|Admin;quanly|Quản lý;nhanvien|Nhân viên",true),
            new("trang_thai","Trạng thái","status",false,true,STATUS)],
            Order:"1", Icon:"id"),

        new("tai-khoan","nhan_vien","Tài khoản & phân quyền","ma_nv","NV","admin",[
            new("ma_nv","Mã NV","pk"), new("ho_ten","Họ tên","text",true), new("tai_khoan","Tên đăng nhập","text",true),
            new("mat_khau","Mật khẩu","password",true,false),
            new("vai_tro","Vai trò","select",true,true,"admin|Admin;quanly|Quản lý;nhanvien|Nhân viên"),
            new("trang_thai","Trạng thái","status",false,true,STATUS)],
            Sql:"select * from nhan_vien where tai_khoan is not null", Order:"1", Icon:"shield"),

        new("khuyen-mai","khuyen_mai","Voucher / Khuyến mãi","ma_khuyen_mai",null,"admin,quanly",[
            new("ma_khuyen_mai","Mã voucher","pk"), new("ten_khuyen_mai","Tên chương trình","text",true),
            new("loai_giam","Loại giảm","select",true,true,"phantram|Phần trăm (%);sotien|Số tiền (đ)"),
            new("gia_tri_giam","Giá trị giảm","num",true), new("ngay_bat_dau","Từ ngày","date"), new("ngay_ket_thuc","Đến ngày","date"),
            new("loai_ap_dung","Hình thức","select",true,true,"CODE|Mã nhập tay;QR|Voucher QR (tự phát hành)"),
            new("trang_thai","Trạng thái","status",false,true,STATUS)],
            Order:"1", Upper:true, Icon:"tag"),

        new("voucher-qr","voucher_phat_hanh","Voucher QR đã phát hành","ma_voucher",null,"admin,quanly",[
            new("ma_voucher","Mã voucher","pk"), new("ten_khach","Khách nhận","text",false,true,null,true), new("sdt","SĐT","text",false,true,null,true),
            new("ma_hoa_don","Phát từ hóa đơn","text",false,true,null,true),
            new("loai_giam","Loại","select",false,true,"phantram|%;sotien|đ",true), new("gia_tri_giam","Giá trị","num",false,true,null,true),
            new("ngay_tao","Ngày phát hành","datetime",false,true,null,true), new("het_han","Hết hạn","date",false,true,null,true),
            new("tinh_trang","Tình trạng","text",false,true,null,true), new("ngay_dung","Ngày dùng","datetime",false,true,null,true),
            new("ma_hoa_don_dung","Dùng ở hóa đơn","text",false,true,null,true)],
            Sql:"select v.ma_voucher, coalesce(k.ten_khach_hang, g.ten_khach) ten_khach, k.so_dien_thoai sdt, v.ma_hoa_don, v.loai_giam, v.gia_tri_giam, v.ngay_tao, v.het_han, case when v.da_dung=1 then 'Đã dùng' when v.het_han < current_date then 'Hết hạn' else 'Chưa dùng' end tinh_trang, v.ngay_dung, v.ma_hoa_don_dung from voucher_phat_hanh v left join hoa_don h on h.ma_hoa_don=v.ma_hoa_don left join khach_hang k on k.ma_khach_hang=h.ma_khach_hang left join lateral (select ten_khach from danh_gia where ma_hoa_don=v.ma_hoa_don and ma_mon is null limit 1) g on true",
            Order:"ngay_tao desc", Create:false, Edit:false, Icon:"tag"),

        new("nguyen-lieu","nguyen_lieu","Nguyên vật liệu","ma_nguyen_lieu","NL","admin,quanly",[
            new("ma_nguyen_lieu","Mã NVL","pk"), new("ten_nguyen_lieu","Tên nguyên liệu","text",true),
            new("don_vi_tinh","Đơn vị","select",true,true,"kg|kg;l|lít;con|con;quả|quả;chai|chai;lon|lon;ổ|ổ;cái|cái"),
            new("gia_nhap","Giá nhập","money"), new("so_luong_ton","Còn lại","num",true), new("muc_ton_toi_thieu","Tồn tối thiểu","num"),
            new("da_dung_30","Đã dùng 30 ngày","num",false,true,null,true),
            new("trang_thai","Trạng thái","status",false,true,STATUS)],
            Sql:$@"select n.*, round(coalesce(u.used,0),2) da_dung_30 from nguyen_lieu n left join (
              select ct.ma_nguyen_lieu, sum(d.so_luong*ct.dinh_luong/{FACTOR}*(1+ct.hao_hut/100)) used
              from chi_tiet_hoa_don d join hoa_don h on h.ma_hoa_don=d.ma_hoa_don and h.trang_thai='Đã thanh toán' and h.ngay_lap >= (now() at time zone 'Asia/Ho_Chi_Minh') - interval '30 days'
              join cong_thuc_mon ct on ct.ma_mon=d.ma_mon join nguyen_lieu nl on nl.ma_nguyen_lieu=ct.ma_nguyen_lieu group by 1) u on u.ma_nguyen_lieu=n.ma_nguyen_lieu",
            Order:"2", Icon:"box"),

        new("loai-san-pham","loai_san_pham","Loại món ăn","ma_loai_sp","L","admin,quanly",[
            new("ma_loai_sp","Mã loại","pk"), new("ten_loai_sp","Tên loại","text",true),
            new("icon","Biểu tượng","icon",false,true,IconMap.CatOptions)], Order:"1", Icon:"book"),

        new("ban","ban","Danh sách bàn","ma_ban","B","admin,quanly",[
            new("ma_ban","Mã bàn","pk"), new("so_ban","Số bàn","text",true), new("so_cho","Số chỗ","int",true),
            new("ghi_chu","Khu vực / ghi chú"), new("trang_thai","Trạng thái","text",false,true,null,true)],
            Order:"nullif(regexp_replace(so_ban,'\\D','','g'),'')::int nulls last", Icon:"table"),

        new("danh-gia","danh_gia","Đánh giá của khách hàng","id",null,"admin,quanly",[
            new("id","#","pk"), new("ma_hoa_don","Hóa đơn","text",false,true,null,true), new("ten_mon","Món","text",false,true,null,true),
            new("so_sao","Số sao","int",false,true,null,true), new("noi_dung","Nhận xét","text",false,true,null,true),
            new("ten_khach","Khách","text",false,true,null,true), new("ngay_tao","Thời gian","datetime",false,true,null,true)],
            Sql:"select g.id,g.ma_hoa_don,coalesce(m.ten_mon,'(Đánh giá chung)') ten_mon,g.so_sao,g.noi_dung,g.ten_khach,g.ngay_tao from danh_gia g left join mon_an m on m.ma_mon=g.ma_mon",
            Order:"ngay_tao desc", Create:false, Edit:false, PkInt:true, Icon:"star"),
    ];

    public static E? Get(string key) => All.FirstOrDefault(e => e.Key == key);
}
