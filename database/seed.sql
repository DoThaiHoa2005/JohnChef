-- =====================  JOHN CHEF - DỮ LIỆU MẪU  =====================
insert into nhan_vien(ma_nv,ho_ten,gioi_tinh,ngay_sinh,so_dien_thoai,dia_chi,vai_tro,tai_khoan,mat_khau) values
('NV001','John',true,'1988-03-12','0901000001','Q1, TP.HCM','admin','john','SEED'),
('NV002','Hòa',false,'1991-07-21','0901000002','Q3, TP.HCM','quanly','Hòa','SEED'),
('NV003','Hân',false,'1999-11-05','0901000003','Q7, TP.HCM','nhanvien','Hân','SEED'),
('NV004','Phạm Thu Hà',false,'2000-02-18','0901000004','Thủ Đức, TP.HCM','nhanvien',null,null),
('NV005','Hoàng Bếp Trưởng',true,'1985-09-30','0901000005','Q5, TP.HCM','nhanvien',null,null)
on conflict do nothing;

insert into loai_san_pham values('L01','Khai vị'),('L02','Món chính'),('L03','Hải sản'),('L04','Món phụ'),('L05','Tráng miệng'),('L06','Đồ uống'),('L07','Món đặc biệt') on conflict do nothing;

insert into ban(ma_ban,so_ban,so_cho,ghi_chu) values
('B01','1',2,'Tầng 1 - cửa sổ'),('B02','2',2,'Tầng 1 - cửa sổ'),('B03','3',4,'Tầng 1'),('B04','4',4,'Tầng 1'),
('B05','5',4,'Tầng 1'),('B06','6',4,'Tầng 1'),('B07','7',6,'Tầng 2'),('B08','8',6,'Tầng 2'),
('B09','9',8,'Tầng 2 - phòng riêng'),('B10','10',8,'Tầng 2 - phòng riêng'),('B11','11',10,'Sân vườn'),('B12','12',10,'Sân vườn')
on conflict do nothing;

insert into nguyen_lieu(ma_nguyen_lieu,ten_nguyen_lieu,don_vi_tinh,gia_nhap,so_luong_ton,muc_ton_toi_thieu) values
('NL001','Thịt bò phi lê','kg',280000,38,10),('NL002','Bánh phở','kg',25000,40,10),('NL003','Hành lá','kg',40000,6,2),
('NL004','Tôm sú','kg',320000,22,6),('NL005','Thịt heo ba chỉ','kg',140000,30,8),('NL006','Sườn heo','kg',150000,28,8),
('NL007','Gạo tấm','kg',22000,80,20),('NL008','Trứng gà','quả',3500,240,60),('NL009','Cá hồi Na Uy','kg',450000,14,5),
('NL010','Tôm hùm','kg',900000,2.5,3),('NL011','Hàu','con',18000,120,36),('NL012','Mực ống','kg',220000,16,5),
('NL013','Nghêu','kg',70000,18,5),('NL014','Cua biển','kg',380000,12,4),('NL015','Khoai tây','kg',30000,45,12),
('NL016','Mì Ý Spaghetti','kg',60000,25,6),('NL017','Phô mai Mozzarella','kg',260000,12,4),('NL018','Cà chua','kg',25000,20,6),
('NL019','Rau xà lách','kg',35000,9,4),('NL020','Kem tươi','l',120000,15,5),('NL021','Sữa tươi','l',32000,30,8),
('NL022','Cà phê bột','kg',180000,10,3),('NL023','Đường','kg',22000,25,6),('NL024','Bơ lạt','kg',190000,8,2),
('NL025','Tỏi','kg',60000,4,1.5),('NL026','Hành tây','kg',28000,10,3),('NL027','Nấm các loại','kg',90000,9,3),
('NL028','Sườn cừu','kg',520000,3.2,4),('NL029','Bánh mì','ổ',4000,150,40),('NL030','Rượu vang đỏ','chai',280000,24,6),
('NL031','Bia Tiger','lon',14000,200,48),('NL032','Coca-Cola','lon',9000,160,48),('NL033','Nước suối','chai',4000,220,60),
('NL034','Cam tươi','kg',35000,18,6),('NL035','Bún tươi','kg',24000,30,8),('NL036','Rau muống','kg',20000,7,3),
('NL037','Bột mì','kg',20000,30,8),('NL038','Trà đen','kg',120000,3,1),('NL039','Bơ trái','kg',60000,9,3),
('NL040','Cá basa/cá lóc','kg',90000,14,4),('NL041','Rau củ (bí, cà rốt, dưa leo)','kg',30000,25,8),('NL042','Bánh tráng','kg',60000,6,2),
('NL043','Mascarpone','kg',300000,3,1.5),('NL045','Đào ngâm','kg',90000,6,2),('NL046','Rum trắng','chai',250000,6,2)
on conflict do nothing;

insert into mon_an(ma_mon,ma_loai,ten_mon,gia_ban,mo_ta,hinh_anh) values
('M01','L01','Gỏi cuốn tôm thịt',55000,'Tôm sú, thịt heo, bún, rau thơm cuốn bánh tráng, chấm tương đậu phộng','🥗'),
('M02','L01','Chả giò hải sản',65000,'Chả giò chiên giòn nhân tôm mực, ăn kèm rau sống','🍤'),
('M03','L01','Súp bí đỏ kem tươi',70000,'Súp bí đỏ nấu kem tươi, ăn kèm bánh mì nướng','🍲'),
('M04','L01','Salad Caesar',95000,'Xà lách, sốt Caesar, phô mai Parmesan, bánh mì nướng giòn','🥗'),
('M05','L01','Bruschetta cà chua',75000,'Bánh mì nướng, cà chua, tỏi, phô mai - món khai vị Ý','🥖'),
('M06','L02','Phở bò tái nạm',75000,'Nước dùng hầm xương 12 giờ, bò tái, nạm mềm','🍜'),
('M07','L02','Bún chả Hà Nội',70000,'Chả nướng than hoa, nước chấm chua ngọt, bún rau sống','🍜'),
('M08','L02','Cơm tấm sườn bì chả',65000,'Sườn nướng mật ong, bì, chả trứng, mỡ hành','🍚'),
('M09','L02','Bò lúc lắc khoai tây',165000,'Bò Úc xào lúc lắc, hành tây, khoai tây chiên','🥩'),
('M10','L02','Bún bò Huế',70000,'Nước lèo sả ớt đậm vị, bò bắp, giò heo','🍜'),
('M11','L02','Bánh mì thịt nướng',35000,'Bánh mì giòn, thịt heo nướng, đồ chua, rau thơm','🥖'),
('M12','L02','Cá kho tộ',120000,'Cá kho nồi đất, nước màu dừa, ăn với cơm nóng','🐟'),
('M13','L02','Steak bò Úc sốt tiêu đen',380000,'Bò phi lê áp chảo, sốt tiêu đen, khoai nghiền','🥩'),
('M14','L02','Spaghetti Bolognese',135000,'Mì Ý sốt bò bằm cà chua, phô mai bào','🍝'),
('M15','L02','Mì Ý hải sản sốt kem',165000,'Mì Ý, tôm, mực, sốt kem béo ngậy','🍝'),
('M16','L02','Pizza Margherita',155000,'Đế mỏng, sốt cà chua, mozzarella, húng quế','🍕'),
('M17','L02','Pizza hải sản',185000,'Tôm, mực, mozzarella trên đế bánh nướng củi','🍕'),
('M18','L02','Burger bò phô mai',125000,'Bò xay nướng, phô mai cheddar, khoai tây chiên','🍔'),
('M19','L02','Cá hồi áp chảo sốt kem chanh',245000,'Cá hồi Na Uy da giòn, sốt kem chanh, khoai tây','🍣'),
('M20','L02','Risotto nấm',145000,'Cơm Ý nấu kem, nấm, phô mai','🍚'),
('M21','L07','Sườn cừu nướng thảo mộc',420000,'Sườn cừu New Zealand, bơ tỏi, thảo mộc','🍖'),
('M22','L03','Tôm hùm nướng bơ tỏi',1280000,'Tôm hùm nướng bơ tỏi, ăn kèm bánh mì','🦞'),
('M23','L03','Hàu nướng phô mai (6 con)',190000,'Hàu sữa nướng phô mai, hành phi','🦪'),
('M24','L03','Mực nướng sa tế',180000,'Mực ống nướng sa tế cay nhẹ','🦑'),
('M25','L03','Nghêu hấp Thái',130000,'Nghêu hấp sả, lá chanh, ớt','🐚'),
('M26','L03','Cua rang me',320000,'Cua biển rang me chua ngọt','🦀'),
('M27','L03','Tôm sú nướng muối ớt',210000,'Tôm sú nướng muối ớt xanh','🍤'),
('M28','L04','Khoai tây chiên',55000,'Khoai tây chiên giòn, sốt mayonnaise','🍟'),
('M29','L04','Cơm trắng',10000,'Cơm gạo tấm nóng','🍚'),
('M30','L04','Rau muống xào tỏi',50000,'Rau muống xào tỏi giòn xanh','🥬'),
('M31','L04','Bánh mì bơ tỏi',45000,'Bánh mì nướng bơ tỏi thơm lừng','🥖'),
('M32','L05','Tiramisu',85000,'Bánh Ý mascarpone, cà phê, cacao','🍰'),
('M33','L05','Panna cotta',75000,'Kem sữa Ý, sốt dâu','🍮'),
('M34','L05','Chè khúc bạch',55000,'Khúc bạch mát lạnh, hạnh nhân, nhãn','🍧'),
('M35','L05','Bánh flan caramel',35000,'Flan mềm mịn, caramel đắng nhẹ','🍮'),
('M36','L06','Cà phê sữa đá',35000,'Cà phê phin truyền thống','☕'),
('M37','L06','Trà đào cam sả',55000,'Trà đen, đào, cam, sả','🍹'),
('M38','L06','Nước cam ép',50000,'Cam tươi vắt 100%','🍊'),
('M39','L06','Sinh tố bơ',55000,'Bơ sáp, sữa tươi, đá xay','🥑'),
('M40','L06','Rượu vang đỏ (ly)',120000,'Vang đỏ Chile, ly 150ml','🍷'),
('M41','L06','Bia Tiger',30000,'Bia Tiger lon 330ml','🍺'),
('M42','L06','Coca-Cola',25000,'Lon 330ml','🥤'),
('M43','L06','Nước suối',15000,'Chai 500ml','💧'),
('M44','L06','Mojito',75000,'Rum, chanh, bạc hà, soda','🍸')
on conflict do nothing;

-- Công thức: mã món : mã NL : định lượng : đơn vị
insert into cong_thuc_mon(ma_mon,ma_nguyen_lieu,dinh_luong,don_vi_tinh)
select split_part(l,':',1), split_part(l,':',2), split_part(l,':',3)::numeric, split_part(l,':',4)
from regexp_split_to_table($r$
M01:NL042:30:g M01:NL004:60:g M01:NL005:50:g M01:NL041:80:g M01:NL035:30:g
M02:NL004:50:g M02:NL012:40:g M02:NL008:0.5:quả M02:NL041:40:g
M03:NL020:50:ml M03:NL041:150:g M03:NL024:10:g
M04:NL019:150:g M04:NL008:1:quả M04:NL017:30:g M04:NL029:0.25:ổ
M05:NL029:0.5:ổ M05:NL018:100:g M05:NL025:5:g M05:NL017:20:g
M06:NL001:120:g M06:NL002:200:g M06:NL003:10:g
M07:NL005:150:g M07:NL035:200:g M07:NL019:50:g
M08:NL006:200:g M08:NL007:200:g M08:NL008:1:quả
M09:NL001:180:g M09:NL015:150:g M09:NL026:40:g M09:NL025:5:g
M10:NL001:100:g M10:NL035:200:g M10:NL003:10:g
M11:NL029:1:ổ M11:NL005:80:g M11:NL019:20:g
M12:NL040:250:g M12:NL023:15:g M12:NL007:150:g
M13:NL001:250:g M13:NL024:20:g M13:NL015:120:g M13:NL020:30:ml
M14:NL016:120:g M14:NL001:100:g M14:NL018:100:g M14:NL017:15:g
M15:NL016:120:g M15:NL004:80:g M15:NL012:60:g M15:NL020:80:ml
M16:NL037:200:g M16:NL017:120:g M16:NL018:100:g
M17:NL037:200:g M17:NL017:100:g M17:NL004:70:g M17:NL012:50:g
M18:NL001:150:g M18:NL029:1:ổ M18:NL017:30:g M18:NL015:100:g
M19:NL009:200:g M19:NL020:50:ml M19:NL015:100:g
M20:NL007:100:g M20:NL027:100:g M20:NL020:50:ml M20:NL017:20:g
M21:NL028:300:g M21:NL024:15:g M21:NL025:5:g
M22:NL010:500:g M22:NL024:30:g M22:NL025:10:g
M23:NL011:6:con M23:NL017:60:g
M24:NL012:300:g M24:NL025:10:g
M25:NL013:500:g M25:NL025:10:g
M26:NL014:600:g M26:NL023:20:g
M27:NL004:300:g M27:NL025:10:g
M28:NL015:200:g M29:NL007:150:g M30:NL036:250:g M30:NL025:10:g
M31:NL029:1:ổ M31:NL024:20:g M31:NL025:5:g
M32:NL043:60:g M32:NL022:10:g M32:NL008:1:quả M32:NL023:15:g
M33:NL020:100:ml M33:NL023:20:g
M34:NL021:100:ml M34:NL023:20:g
M35:NL008:1:quả M35:NL021:80:ml M35:NL023:20:g
M36:NL022:20:g M36:NL021:30:ml M36:NL023:10:g
M37:NL038:5:g M37:NL045:50:g M37:NL034:30:g
M38:NL034:300:g M39:NL039:150:g M39:NL021:100:ml M39:NL023:15:g
M40:NL030:0.2:chai M41:NL031:1:lon M42:NL032:1:lon M43:NL033:1:chai
M44:NL046:0.05:chai M44:NL023:15:g M44:NL034:30:g
$r$, '\s+') l where l <> ''
on conflict do nothing;

insert into nha_cung_cap(ma_ncc,ten_ncc,so_dien_thoai,dia_chi,email) values
('NCC001','Công ty Thực phẩm Sài Gòn Fresh','0281234567','KCN Tân Bình, TP.HCM','sales@saigonfresh.vn'),
('NCC002','Hải sản Biển Đông','0289876543','Chợ hải sản Bình Điền','biendong@haisan.vn'),
('NCC003','Nhập khẩu Thịt Úc - Mỹ','0283456789','Q7, TP.HCM','order@thitnhapkhau.vn'),
('NCC004','Rau củ Đà Lạt Xanh','0263111222','Đà Lạt, Lâm Đồng','dalatxanh@gmail.com'),
('NCC005','Đồ uống Việt Hưng','0285556677','Q12, TP.HCM','viethung@douong.vn')
on conflict do nothing;

insert into khach_hang(ma_khach_hang,ten_khach_hang,so_dien_thoai,dia_chi,diem_tich_luy) values
('KH001','Nguyễn Văn An','0912345678','Q1, TP.HCM',120),('KH002','Trần Thị Bích','0987654321','Q3, TP.HCM',85),
('KH003','Lê Hoàng Cường','0933222111','Bình Thạnh, TP.HCM',210),('KH004','Phạm Minh Dũng','0977888999','Q7, TP.HCM',40),
('KH005','Võ Thị Em','0909090909','Thủ Đức, TP.HCM',15),('KH006','Đặng Quốc Phong','0918181818','Phú Nhuận, TP.HCM',300),
('KH007','Bùi Thanh Giang','0966555444','Q10, TP.HCM',60),('KH008','Hồ Mai Hương','0944333222','Gò Vấp, TP.HCM',5)
on conflict do nothing;

insert into khuyen_mai(ma_khuyen_mai,ten_khuyen_mai,loai_giam,gia_tri_giam,ngay_bat_dau,ngay_ket_thuc,loai_ap_dung) values
('WELCOME10','Chào bạn mới - giảm 10%','phantram',10,current_date-30,current_date+365,'CODE'),
('GIAM50K','Giảm trực tiếp 50.000đ','sotien',50000,current_date-30,current_date+365,'CODE'),
('HAPPY20','Happy hour - giảm 20%','phantram',20,current_date-5,current_date+30,'CODE'),
('QR_REVIEW','Voucher đánh giá qua QR (tự phát hành)','phantram',10,null,null,'QR')
on conflict do nothing;
insert into khuyen_mai_san_pham(ma_km,ma_mon) values('HAPPY20','M36'),('HAPPY20','M37'),('HAPPY20','M38'),('HAPPY20','M39'),('HAPPY20','M44') on conflict do nothing;

-- ---------- Lịch sử bán hàng 45 ngày + phiếu nhập ----------
do $$
declare today date := (now() at time zone 'Asia/Ho_Chi_Minh')::date;
 d int; n int; cnt int; b text; t timestamp; mth text; tot numeric; disc numeric; k int;
 nvs text[] := array['NV002','NV003','NV004']; tabs text[]; khs text[]; ncc text[]; nls text[]; pn text; s numeric; q numeric; pr numeric; nl text;
begin
 select array_agg(ma_ban) into tabs from ban;
 select array_agg(ma_khach_hang) into khs from khach_hang;
 select array_agg(ma_ncc) into ncc from nha_cung_cap;
 select array_agg(ma_nguyen_lieu) into nls from nguyen_lieu;
 for d in reverse 45..0 loop
  cnt := case when d=0 then 4 else 5 + floor(random()*8)::int + case when extract(isodow from (today-d)) >= 6 then 4 else 0 end end;
  for n in 1..cnt loop
   b := 'HD'||to_char(today-d,'YYMMDD')||lpad(n::text,3,'0');
   t := (today-d) + time '10:30' + ((random()*(case when d=0 then 180 else 660 end))||' minutes')::interval;
   mth := case when random()<0.6 then 'Tiền mặt' when random()<0.75 then 'Chuyển khoản' else 'Thẻ' end;
   insert into hoa_don(ma_hoa_don,ma_nv,ma_ban,ma_khach_hang,ngay_lap,tong_tien,giam_gia,thanh_tien,phuong_thuc_thanh_toan,trang_thai,qr_token)
   values(b, nvs[1+floor(random()*3)::int], tabs[1+floor(random()*array_length(tabs,1))::int],
          case when random()<0.25 then khs[1+floor(random()*array_length(khs,1))::int] end,
          t,0,0,0,mth,'Đã thanh toán', substr(md5(b||random()::text),1,16));
   insert into chi_tiet_hoa_don(ma_hoa_don,ma_mon,so_luong,don_gia,thanh_tien,trang_thai,ngay_goi)
   select b, m.ma_mon, m.q, m.gia_ban, m.q*m.gia_ban, 'Đã ra', t
   from (select ma_mon, gia_ban, 1+floor(random()*3)::int q from mon_an where trang_thai=1
         order by random()*(1+gia_ban/150000) limit 2+floor(random()*4)::int) m;
   select sum(thanh_tien) into tot from chi_tiet_hoa_don where ma_hoa_don=b;
   disc := case when random()<0.12 then round(tot*0.1,-2) else 0 end;
   update hoa_don set tong_tien=tot, giam_gia=disc, thanh_tien=tot-disc where ma_hoa_don=b;
   insert into phieu_thanh_toan(ma_pt,ma_hoa_don,phuong_thuc,so_tien,ngay_thanh_toan) values('PT'||b,b,mth,tot-disc,t);
   if random()<0.35 then
    insert into danh_gia(ma_hoa_don,ma_mon,so_sao,noi_dung,ten_khach,ngay_tao)
    values(b,null,3+floor(random()*3)::int,
      (array['Món ngon, phục vụ nhanh!','Không gian đẹp, sẽ quay lại','Phở rất đậm đà','Steak chín tới, tuyệt vời','Nhân viên thân thiện','Giá hợp lý, đồ ăn tươi','Hơi đông nhưng đáng đợi'])[1+floor(random()*7)::int],
      'Khách', t + interval '40 minutes');
    insert into danh_gia(ma_hoa_don,ma_mon,so_sao,ten_khach,ngay_tao)
    select b, ma_mon, 3+floor(random()*3)::int, 'Khách', t + interval '40 minutes' from chi_tiet_hoa_don where ma_hoa_don=b limit 2;
   end if;
  end loop;
 end loop;
 -- phiếu nhập
 for k in 1..8 loop
  pn := 'PN'||to_char(today-k*4,'YYMMDD')||'001'; s := 0;
  insert into phieu_nhap(ma_phieu_nhap,ma_nha_cung_cap,ngay_nhap,tong_tien,ghi_chu) values(pn, ncc[1+floor(random()*5)::int], today-k*4, 0, 'Nhập hàng định kỳ');
  for n in 1..4 loop
   nl := nls[1+floor(random()*array_length(nls,1))::int];
   select gia_nhap into pr from nguyen_lieu where ma_nguyen_lieu=nl;
   q := 5 + floor(random()*15);
   insert into ct_phieu_nhap values(pn,nl,q,pr,q*pr) on conflict do nothing;
  end loop;
  update phieu_nhap set tong_tien=(select coalesce(sum(thanh_tien),0) from ct_phieu_nhap where ma_phieu_nhap=pn) where ma_phieu_nhap=pn;
 end loop;
end $$;

insert into doanh_thu(ma_doanh_thu,ngay,tong_doanh_thu,so_don_hang)
select 'DT'||to_char(ngay_lap::date,'YYYYMMDD'), ngay_lap::date, sum(thanh_tien), count(*) from hoa_don where trang_thai='Đã thanh toán' group by 1,2 on conflict do nothing;
insert into ct_doanh_thu(ma_doanh_thu,ma_mon,so_luong,doanh_thu)
select 'DT'||to_char(h.ngay_lap::date,'YYYYMMDD'), d.ma_mon, sum(d.so_luong), sum(d.thanh_tien)
from chi_tiet_hoa_don d join hoa_don h on h.ma_hoa_don=d.ma_hoa_don where h.trang_thai='Đã thanh toán' group by 1,2 on conflict do nothing;

-- ---------- Bàn đang phục vụ / đặt trước (hôm nay) ----------
do $$
declare today date := (now() at time zone 'Asia/Ho_Chi_Minh')::date; p text := 'HD'||to_char((now() at time zone 'Asia/Ho_Chi_Minh'),'YYMMDD');
begin
 insert into hoa_don(ma_hoa_don,ma_nv,ma_ban,ngay_lap,trang_thai) values
  (p||'005','NV003','B05',(now() at time zone 'Asia/Ho_Chi_Minh')-interval '35 minutes','Đang phục vụ'),
  (p||'006','NV004','B07',(now() at time zone 'Asia/Ho_Chi_Minh')-interval '12 minutes','Đang phục vụ');
 insert into chi_tiet_hoa_don(ma_hoa_don,ma_mon,so_luong,don_gia,thanh_tien,trang_thai,ngay_goi)
 select p||'005', ma_mon, q, gia_ban, q*gia_ban, st, (now() at time zone 'Asia/Ho_Chi_Minh')-(mi||' minutes')::interval
 from (values ('M06',2,'Đã ra',30),('M09',1,'Đang nấu',20),('M36',2,'Chờ',5),('M28',1,'Chờ',5)) v(m,q,st,mi) join mon_an on ma_mon=m;
 insert into chi_tiet_hoa_don(ma_hoa_don,ma_mon,so_luong,don_gia,thanh_tien,trang_thai,ngay_goi,ghi_chu)
 select p||'006', ma_mon, q, gia_ban, q*gia_ban, st, (now() at time zone 'Asia/Ho_Chi_Minh')-(mi||' minutes')::interval, gc
 from (values ('M04',1,'Đã ra',10,null),('M13',2,'Đang nấu',8,'1 chín tái, 1 chín vừa'),('M40',2,'Chờ',2,null)) v(m,q,st,mi,gc) join mon_an on ma_mon=m;
 update hoa_don h set tong_tien=x.t, thanh_tien=x.t from (select ma_hoa_don, sum(thanh_tien) t from chi_tiet_hoa_don where ma_hoa_don in (p||'005',p||'006') group by 1) x where h.ma_hoa_don=x.ma_hoa_don;
 update ban set trang_thai='Đang phục vụ' where ma_ban in ('B05','B07');
 update ban set trang_thai='Đặt trước' where ma_ban in ('B03','B10');
 update ban set trang_thai='Đã thanh toán' where ma_ban='B09';
 insert into dat_ban(ma_ban,ten_khach,so_dien_thoai,so_nguoi,gio_den) values
  ('B03','Anh Tuấn','0903123456',4,today+time '19:30'),('B10','Chị Lan','0912000111',8,today+time '20:00');
end $$;
