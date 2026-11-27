-- ===== SEED v2: thêm nhóm Tây Bắc + món Việt/Tây cao cấp =====
insert into loai_san_pham values('L08','Tây Bắc') on conflict do nothing;
insert into nguyen_lieu(ma_nguyen_lieu,ten_nguyen_lieu,don_vi_tinh,gia_nhap,so_luong_ton,muc_ton_toi_thieu) values
('NL047','Thịt trâu gác bếp','kg',650000,6,2),('NL048','Lạp xưởng Tây Bắc','kg',320000,8,2),('NL049','Gà ta thả vườn','kg',140000,20,5),
('NL050','Lợn bản (lợn cắp nách)','kg',260000,15,4),('NL051','Cá suối','kg',180000,10,3),('NL052','Bê Mộc Châu','kg',420000,8,3),
('NL053','Gạo nếp nương','kg',45000,30,8),('NL054','Mắc khén (hạt dổi)','kg',600000,1.5,0.5),('NL055','Rau dớn','kg',90000,6,2),
('NL056','Măng rừng','kg',80000,8,2),('NL057','Bò Wagyu','kg',1900000,4,1.5),('NL058','Bột ngàn lớp (puff pastry)','kg',120000,6,2),
('NL059','Gan ngỗng (foie gras)','kg',1800000,2,0.5),('NL060','Vịt','kg',160000,10,3),('NL061','Cá hồi hun khói','kg',520000,5,1.5),
('NL062','Chocolate đen','kg',280000,6,1.5),('NL063','Bột bánh xèo','kg',40000,12,3),('NL064','Cá lăng (chả cá)','kg',380000,6,2),
('NL065','Thì là & rau thơm','kg',60000,5,1.5)
on conflict do nothing;
insert into mon_an(ma_mon,ma_loai,ten_mon,gia_ban,mo_ta,hinh_anh) values
('M045','L08','Thịt trâu gác bếp',185000,'Thịt trâu hun khói gác bếp, thái mỏng, chấm chẩm chéo','🥩'),
('M046','L08','Lạp xưởng Tây Bắc nướng',125000,'Lạp xưởng hun khói nướng than hoa, thơm mắc khén','🌭'),
('M047','L08','Gà nướng mắc khén',285000,'Gà ta thả vườn ướp mắc khén, nướng than, da giòn','🍗'),
('M048','L08','Lợn cắp nách nướng',345000,'Lợn bản nướng nguyên miếng, ướp hạt dổi thơm lừng','🍖'),
('M049','L08','Cá suối nướng Pa Pỉnh Tộp',265000,'Cá suối kẹp tre nướng than, rau thơm Tây Bắc','🐟'),
('M050','L08','Bê chao Mộc Châu',295000,'Bê Mộc Châu chao nóng cùng gừng, sả, chấm tương','🥘'),
('M051','L08','Xôi nếp nương ngũ sắc',75000,'Xôi nếp nương nhuộm lá rừng năm màu','🍚'),
('M052','L08','Cơm lam nướng',65000,'Gạo nếp nương nấu trong ống tre, nướng than','🎋'),
('M053','L08','Rau dớn xào tỏi',95000,'Rau dớn rừng xào tỏi giòn ngọt','🌿'),
('M054','L08','Măng rừng xào mắc khén',110000,'Măng rừng xào mắc khén, thơm nồng đặc trưng','🎍'),
('M055','L02','Bánh xèo giòn tôm thịt',95000,'Vỏ bánh vàng giòn, nhân tôm thịt, cuốn rau rừng','🥞'),
('M056','L02','Chả cá Lã Vọng',185000,'Cá lăng nghệ nướng, thì là, hành, ăn cùng bún và mắm tôm','🐟'),
('M057','L01','Nem nướng Nha Trang',105000,'Nem nướng than hoa cuốn bánh tráng, rau sống, nước chấm đặc biệt','🍢'),
('M058','L02','Bún riêu cua',75000,'Riêu cua đồng, cà chua, đậu phụ, nước dùng thanh ngọt','🍜'),
('M059','L06','Cà phê trứng',55000,'Cà phê phin đậm đà phủ kem trứng đánh bông','☕'),
('M060','L07','Bò Wagyu nướng đá núi lửa',1850000,'Wagyu cao cấp tự nướng trên đá núi lửa, ăn cùng muối biển','🥩'),
('M061','L07','Beef Wellington',690000,'Thăn bò bọc nấm duxelles và bột ngàn lớp nướng vàng','🥩'),
('M062','L01','Foie gras áp chảo',420000,'Gan ngỗng áp chảo, sốt trái cây, bánh mì brioche','🦆'),
('M063','L01','Súp hành kiểu Pháp',95000,'Súp hành tây caramel phủ phô mai nướng','🍲'),
('M064','L02','Vịt confit sốt cam',320000,'Đùi vịt confit mềm, da giòn, sốt cam thơm','🦆'),
('M065','L01','Salad cá hồi hun khói',185000,'Cá hồi hun khói, rau xanh, sốt chanh dầu ô liu','🥗'),
('M066','L05','Crème brûlée',90000,'Kem trứng vani, lớp đường caramel giòn tan','🍮'),
('M067','L05','Chocolate fondant',95000,'Bánh chocolate nóng chảy, ăn kèm kem vani','🍫'),
('M068','L01','Tartare bò',280000,'Bò sống thái hạt lựu, lòng đỏ trứng, bánh mì nướng','🥩')
on conflict do nothing;
insert into cong_thuc_mon(ma_mon,ma_nguyen_lieu,dinh_luong,don_vi_tinh)
select split_part(l,':',1), split_part(l,':',2), split_part(l,':',3)::numeric, split_part(l,':',4)
from regexp_split_to_table($r$
M045:NL047:120:g M046:NL048:150:g M046:NL054:2:g M047:NL049:500:g M047:NL054:6:g M047:NL025:10:g
M048:NL050:400:g M048:NL054:5:g M049:NL051:400:g M049:NL054:4:g M049:NL003:10:g M050:NL052:300:g M050:NL025:8:g
M051:NL053:200:g M052:NL053:200:g M053:NL055:200:g M053:NL025:10:g M054:NL056:250:g M054:NL054:3:g
M055:NL063:100:g M055:NL004:60:g M055:NL005:50:g M055:NL019:50:g M056:NL064:250:g M056:NL065:30:g
M057:NL005:150:g M057:NL042:20:g M057:NL019:40:g M058:NL035:200:g M058:NL014:50:g M058:NL018:80:g
M059:NL022:20:g M059:NL008:1:quả M059:NL023:20:g M060:NL057:250:g M060:NL024:15:g
M061:NL001:250:g M061:NL058:150:g M061:NL027:80:g M062:NL059:80:g M062:NL024:10:g
M063:NL026:200:g M063:NL017:40:g M063:NL029:0.5:ổ M064:NL060:350:g M064:NL034:80:g M065:NL061:100:g M065:NL019:100:g
M066:NL020:120:ml M066:NL008:1:quả M066:NL023:20:g M067:NL062:80:g M067:NL008:1:quả M067:NL024:30:g
M068:NL001:120:g M068:NL008:1:quả
$r$, '\s+') l where l <> ''
on conflict do nothing;
