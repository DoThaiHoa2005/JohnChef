-- =====================  JOHN CHEF - SCHEMA (PostgreSQL)  =====================
create table if not exists nhan_vien(
  ma_nv varchar(10) primary key, ho_ten varchar(100) not null, gioi_tinh boolean default true,
  ngay_sinh date, so_dien_thoai varchar(15), dia_chi varchar(255),
  vai_tro varchar(50) not null default 'nhanvien', tai_khoan varchar(50) unique, mat_khau varchar(255),
  trang_thai smallint not null default 1,
  ngay_tao timestamp default (now() at time zone 'Asia/Ho_Chi_Minh'));

create table if not exists khach_hang(
  ma_khach_hang varchar(100) primary key, ten_khach_hang varchar(100) not null,
  so_dien_thoai varchar(15), dia_chi varchar(255), diem_tich_luy int not null default 0);

create table if not exists ban(
  ma_ban varchar(10) primary key, so_ban varchar(10) not null, so_cho int not null default 4,
  trang_thai varchar(20) not null default 'Trống', ghi_chu varchar(255));

create table if not exists loai_san_pham(ma_loai_sp varchar(10) primary key, ten_loai_sp varchar(100) not null, icon varchar(40));

create table if not exists mon_an(
  ma_mon varchar(10) primary key, ma_loai varchar(10) references loai_san_pham(ma_loai_sp),
  ten_mon varchar(100) not null, gia_ban numeric(10,2) not null default 0, mo_ta text,
  hinh_anh varchar(255), trang_thai smallint not null default 1);

create table if not exists nguyen_lieu(
  ma_nguyen_lieu varchar(100) primary key, ten_nguyen_lieu varchar(100) not null, don_vi_tinh varchar(20) not null,
  gia_nhap numeric(10,2) not null default 0, so_luong_ton numeric(10,2) not null default 0,
  muc_ton_toi_thieu numeric(10,2) not null default 0, trang_thai smallint not null default 1);

create table if not exists cong_thuc_mon(
  ma_mon varchar(10) references mon_an(ma_mon) on delete cascade,
  ma_nguyen_lieu varchar(100) references nguyen_lieu(ma_nguyen_lieu),
  dinh_luong numeric(10,2) not null, don_vi_tinh varchar(20) not null, hao_hut numeric(5,2) not null default 0,
  primary key(ma_mon, ma_nguyen_lieu));

create table if not exists nha_cung_cap(
  ma_ncc varchar(100) primary key, ten_ncc varchar(100) not null, so_dien_thoai varchar(15),
  dia_chi varchar(255), email varchar(100), trang_thai smallint not null default 1);

create table if not exists phieu_nhap(
  ma_phieu_nhap varchar(20) primary key, ma_nha_cung_cap varchar(100) references nha_cung_cap(ma_ncc),
  ngay_nhap date not null, tong_tien numeric(10,2) not null default 0,
  trang_thai varchar(20) not null default 'Đã nhập', ghi_chu varchar(255));

create table if not exists ct_phieu_nhap(
  ma_phieu_nhap varchar(20) references phieu_nhap(ma_phieu_nhap) on delete cascade,
  ma_nguyen_lieu varchar(100) references nguyen_lieu(ma_nguyen_lieu),
  so_luong numeric(10,2) not null, don_gia_nhap numeric(10,2) not null, thanh_tien numeric(10,2) not null,
  primary key(ma_phieu_nhap, ma_nguyen_lieu));

create table if not exists khuyen_mai(
  ma_khuyen_mai varchar(100) primary key, ten_khuyen_mai varchar(100) not null,
  loai_giam varchar(20) not null default 'phantram', gia_tri_giam numeric(10,2) not null default 0,
  ngay_bat_dau date, ngay_ket_thuc date, loai_ap_dung varchar(20) not null default 'CODE',
  trang_thai smallint not null default 1);

create table if not exists khuyen_mai_san_pham(
  ma_km varchar(100) references khuyen_mai(ma_khuyen_mai) on delete cascade,
  ma_mon varchar(10) references mon_an(ma_mon) on delete cascade,
  gia_tri_giam numeric(10,2), trang_thai smallint not null default 1, primary key(ma_km, ma_mon));

create table if not exists hoa_don(
  ma_hoa_don varchar(20) primary key, ma_nv varchar(10) references nhan_vien(ma_nv),
  ma_ban varchar(10) references ban(ma_ban), ma_khach_hang varchar(100) references khach_hang(ma_khach_hang),
  ngay_lap timestamp not null default (now() at time zone 'Asia/Ho_Chi_Minh'),
  tong_tien numeric(10,2) not null default 0, giam_gia numeric(10,2) not null default 0,
  thanh_tien numeric(10,2) not null default 0, phuong_thuc_thanh_toan varchar(50),
  trang_thai varchar(20) not null default 'Đang phục vụ', ghi_chu varchar(255), qr_token varchar(32));
create unique index if not exists uq_hd_ban_open on hoa_don(ma_ban) where trang_thai='Đang phục vụ';
create unique index if not exists uq_hd_qr on hoa_don(qr_token) where qr_token is not null;
create index if not exists ix_hd_ngay on hoa_don(ngay_lap);

create table if not exists chi_tiet_hoa_don(
  ma_hoa_don varchar(20) references hoa_don(ma_hoa_don) on delete cascade,
  ma_mon varchar(10) references mon_an(ma_mon),
  so_luong int not null, don_gia numeric(10,2) not null, thanh_tien numeric(10,2) not null,
  giam_gia numeric(10,2) not null default 0,
  trang_thai varchar(20) not null default 'Chờ', ghi_chu varchar(255),
  ngay_goi timestamp not null default (now() at time zone 'Asia/Ho_Chi_Minh'),
  primary key(ma_hoa_don, ma_mon));
create index if not exists ix_cthd_tt on chi_tiet_hoa_don(trang_thai);

create table if not exists phieu_thanh_toan(
  ma_pt varchar(20) primary key, ma_hoa_don varchar(20) references hoa_don(ma_hoa_don),
  phuong_thuc varchar(50) not null, so_tien numeric(10,2) not null,
  ngay_thanh_toan timestamp not null default (now() at time zone 'Asia/Ho_Chi_Minh'),
  trang_thai varchar(20) not null default 'Hoàn tất', ghi_chu varchar(255));

create table if not exists ct_km_khach_hang(
  ma_km varchar(100), ma_khach_hang varchar(100) references khach_hang(ma_khach_hang),
  gia_tri_ap_dung numeric(10,2), ngay_ap_dung date, primary key(ma_km, ma_khach_hang));

create table if not exists ct_km_san_pham(
  ma_km varchar(100), ma_mon varchar(10), gia_tri_ap_dung numeric(10,2), ngay_ap_dung date, primary key(ma_km, ma_mon));

create table if not exists doanh_thu(
  ma_doanh_thu varchar(20) primary key, ngay date not null unique,
  tong_doanh_thu numeric(12,2) not null default 0, so_don_hang int not null default 0, ghi_chu varchar(255));
create table if not exists ct_doanh_thu(
  ma_doanh_thu varchar(20) references doanh_thu(ma_doanh_thu) on delete cascade,
  ma_mon varchar(10), so_luong int not null default 0, doanh_thu numeric(12,2) not null default 0,
  primary key(ma_doanh_thu, ma_mon));

-- ---- Bảng bổ sung cho yêu cầu mới ----
create table if not exists dat_ban(
  ma_dat serial primary key, ma_ban varchar(10) references ban(ma_ban) on delete cascade,
  ten_khach varchar(100) not null, so_dien_thoai varchar(15), so_nguoi int not null default 2,
  gio_den timestamp not null, trang_thai varchar(20) not null default 'Đã đặt', ghi_chu varchar(255),
  ngay_tao timestamp default (now() at time zone 'Asia/Ho_Chi_Minh'));

create table if not exists dat_ban_mon(
  ma_dat int references dat_ban(ma_dat) on delete cascade,
  ma_mon varchar(10) references mon_an(ma_mon) on delete cascade,
  so_luong int not null check (so_luong > 0), primary key(ma_dat, ma_mon));

create table if not exists danh_gia(
  id serial primary key, ma_hoa_don varchar(20) references hoa_don(ma_hoa_don) on delete cascade,
  ma_mon varchar(10) references mon_an(ma_mon) on delete set null, so_sao smallint not null check (so_sao between 1 and 5),
  noi_dung varchar(500), ten_khach varchar(100),
  ngay_tao timestamp default (now() at time zone 'Asia/Ho_Chi_Minh'));
create index if not exists ix_dg_hd on danh_gia(ma_hoa_don);

create table if not exists voucher_phat_hanh(
  ma_voucher varchar(20) primary key, ma_khuyen_mai varchar(100), ma_hoa_don varchar(20) references hoa_don(ma_hoa_don) on delete set null,
  loai_giam varchar(20) not null, gia_tri_giam numeric(10,2) not null, het_han date not null,
  ngay_tao timestamp default (now() at time zone 'Asia/Ho_Chi_Minh'));

create table if not exists yeu_cau_da_xu_ly(client_id varchar(50) primary key, ngay timestamp default (now() at time zone 'Asia/Ho_Chi_Minh'));
create table if not exists dp_keys(id serial primary key, name varchar(200), xml text not null);

create table if not exists anh_mon(
  ma_mon varchar(10) primary key references mon_an(ma_mon) on delete cascade,
  noi_dung bytea not null, mime varchar(40) not null, etag varchar(20) not null, nguon varchar(500),
  ngay timestamp default (now() at time zone 'Asia/Ho_Chi_Minh'));

-- ---- Chỉ mục tăng tốc (idempotent) ----
create index if not exists ix_hd_ban_tt   on hoa_don(ma_ban, trang_thai, ngay_lap desc);
create index if not exists ix_hd_tt_ngay  on hoa_don(trang_thai, ngay_lap);
create index if not exists ix_dat_ban_ban on dat_ban(ma_ban, trang_thai, gio_den);
create index if not exists ix_dat_ban_sdt on dat_ban(so_dien_thoai) where trang_thai='Đã đặt';
create index if not exists ix_cthd_mon    on chi_tiet_hoa_don(ma_mon);
create index if not exists ix_pt_hd       on phieu_thanh_toan(ma_hoa_don);
create index if not exists ix_nv_tk       on nhan_vien(lower(tai_khoan));

-- Voucher QR: giữ lại lịch sử sau khi dùng (trước đây bị xóa nên danh sách trống)
alter table voucher_phat_hanh add column if not exists da_dung smallint not null default 0;
alter table voucher_phat_hanh add column if not exists ngay_dung timestamp;
alter table voucher_phat_hanh add column if not exists ma_hoa_don_dung varchar(20);
