-- =====================  THỰC ĐƠN ẨM THỰC CHÂU ÂU (bổ sung cùng thực đơn hiện có)  =====================
insert into loai_san_pham(ma_loai_sp,ten_loai_sp,icon) values
('L01','Khai vị','salad'),('L02','Món chính','steak'),('L05','Tráng miệng','cake')
on conflict do nothing;

insert into mon_an(ma_mon,ma_loai,ten_mon,gia_ban,mo_ta,hinh_anh,trang_thai) values
('EU01','L02','Pizza Ý',159000,'Bánh pizza đế mỏng nướng lò củi, phô mai mozzarella kéo sợi, sốt cà chua và húng tây (Ý)','🍕',1),
('EU02','L01','Rösti Thụy Sĩ',99000,'Khoai tây bào sợi áp chảo, vỏ ngoài giòn rụm, bên trong bùi mềm (Thụy Sĩ)','🍟',1),
('EU03','L02','Goulash Hungary',189000,'Thịt bò hầm cùng rau củ, ớt paprika, lá nguyệt quế và húng tây (Hungary)','🥘',1),
('EU04','L02','Ức vịt sốt cam',259000,'Ức vịt áp chảo, ăn kèm sốt cam chua ngọt thơm dịu (Pháp)','🦆',1),
('EU05','L02','Sunday Roast',289000,'Thịt nướng ăn cùng rau củ, bánh pudding Yorkshire và nước sốt đậm vị (Anh)','🍖',1),
('EU06','L02','Carbonnade Flamande',249000,'Bò hầm hành tây với bia nâu, mù tạt và gia vị thảo mộc (Bỉ)','🥩',1),
('EU07','L02','Xúc xích Đức',129000,'Xúc xích nướng ăn kèm mù tạt và dưa cải chua (Đức)','🌭',1),
('EU08','L05','Bánh crepe Pháp',89000,'Bánh crepe mỏng mềm, nhân kem tươi, sô cô la hoặc hạnh nhân (Pháp)','🥞',1),
('EU09','L01','Súp tỏi Séc',79000,'Súp tỏi nấu cùng khoai tây, hành, phô mai và bánh mì đen (Cộng hòa Séc)','🍲',1),
('EU10','L01','Ốc sên nướng bơ tỏi',169000,'Ốc sên nướng bơ tỏi kiểu Burgundy (Pháp)','🐚',1)
on conflict do nothing;
