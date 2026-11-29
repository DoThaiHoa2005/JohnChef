# 🚀 Hướng dẫn Deploy chi tiết — John Chef (Web + Mobile App)

Tài liệu hướng dẫn từng bước từ lúc chạy trên máy cá nhân (Local) cho đến khi đưa lên Internet miễn phí (**Neon PostgreSQL + Render Docker + UptimeRobot**) và cài đặt/build ứng dụng **Mobile (PWA & Android APK)**.

---

## 1. Thông tin hệ thống & tài khoản mặc định

- **Trang mở đầu khi chạy**: Trang công khai `/` (thực đơn nhà hàng & đặt bàn trực tuyến). Nhân viên/quản lý bấm nút **Nhân viên** ở góc phải để vào trang đăng nhập `/dang-nhap`.
- **Tài khoản mặc định** (tự khởi tạo khi chạy lần đầu):

| Vai trò | Tên đăng nhập | Mật khẩu | Quyền hạn |
|---|---|---|---|
| **Admin** | `john` | `123456` | Toàn quyền + Tài khoản & phân quyền |
| **Quản lý** | `Hòa` | `12345` | Tổng quan, Bàn, Bếp, Hóa đơn, Thực đơn, Kho, Nhập hàng, NCC, Khách hàng, Voucher, Đánh giá, Báo cáo |
| **Nhân viên** | `Hân` | `12345` | Trang chủ mobile, Bàn & Order, Bếp (KDS), Hóa đơn |

- **Kiến trúc thư mục (`GUI – BUS – DAO – DTO`)**:
  - `web/GUI/` (`Controllers/`, `Views/` + `web/wwwroot/`): Tầng giao diện Web & API.
  - `web/BUS/`: Tầng xử lý nghiệp vụ (`PosService`, `CatalogService`, `ReportService`, `CrudService`, `ReviewService`, `ImageService`, `Bootstrap`, `Infra`).
  - `web/DAO/`: Tầng truy cập CSDL PostgreSQL (`Db.cs`).
  - `web/DTO/`: Đối tượng truyền dữ liệu & metadata (`Dtos.cs`, `Meta.cs`, `Nav.cs`, `IconMap.cs`).
  - `mobile/JohnChef.Mobile/`: App Android (.NET MAUI WebView) cũng chia theo `GUI/`, `BUS/`, `DAO/`, `DTO/`.
  - `database/`: `schema.sql`, `seed.sql`, `seed2.sql`, `seed3.sql`.

---

## 2. Chạy trên máy tính cá nhân (Local)

### Yêu cầu
- **.NET 8 SDK** (kiểm tra bằng `dotnet --version`).
- **PostgreSQL 15/16** chạy ở `localhost:5432` với database `johnchef`, user `postgres`, password `postgres` (hoặc chạy bằng Docker):
```bash
docker run -d --name johnchef-pg -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=johnchef -p 5432:5432 postgres:16
```

### Cách chạy Web
- **Cách 1 (Visual Studio)**: Mở `JohnChef.sln` → chọn Startup Project `JohnChef.Web` → chọn profile `Web - quan ly` → bấm ▶.
- **Cách 2 (File bat)**: Bấm đúp `chay-web.bat`.
- **Cách 3 (Dòng lệnh)**:
```bash
cd web
dotnet run --launch-profile "Web - quan ly"
```
Trình duyệt tự mở `http://localhost:5000/` (trang công khai). Lần chạy đầu app tự tạo toàn bộ bảng và nạp dữ liệu mẫu.

---

## 3. Deploy lên Internet miễn phí (Neon + Render + UptimeRobot)

Mô hình deploy production:
- **Neon**: Lưu trữ PostgreSQL vĩnh viễn trên cloud (miễn phí). *(Không dùng Render Postgres free vì bị xóa sau 30 ngày).*
- **Render**: Build & chạy container Docker từ `Dockerfile` (miễn phí).
- **UptimeRobot**: Ping `/healthz` mỗi 5 phút để Render không bị ngủ (miễn phí).

### Bước 1 — Tạo cơ sở dữ liệu PostgreSQL trên Neon
1. Truy cập https://neon.com → đăng nhập bằng GitHub hoặc Google → bấm **Create project**.
2. Đặt tên project (ví dụ `johnchef`), chọn **Region: Singapore (AWS ap-southeast-1)** để độ trễ về Việt Nam thấp nhất.
3. Tại màn hình Dashboard của Neon, bấm **Connect** → copy **Connection string** có dạng:
   ```text
   postgresql://neondb_owner:mat_khau@ep-xxxx.ap-southeast-1.aws.neon.tech/neondb?sslmode=require
   ```
   *(Giữ lại chuỗi này để dán vào Render ở Bước 3).*

### Bước 2 — Đưa mã nguồn lên GitHub
Mở terminal tại thư mục gốc `JohnChef` (nơi chứa `web/`, `database/`, `Dockerfile`, `render.yaml`):
```bash
git init
git add .
git commit -m "John Chef GUI-BUS-DAO"
git branch -M main
git remote add origin https://github.com/<ten-tai-khoan-github>/johnchef.git
git push -u origin main
```
*(Nếu đã có repo GitHub rồi thì chỉ cần `git add . && git commit -m "Update" && git push`).*

### Bước 3 — Deploy Web Service lên Render
1. Truy cập https://render.com → đăng nhập bằng GitHub.
2. Bấm **New + → Web Service** → chọn repository `johnchef` vừa đẩy lên.
3. Cấu hình các thông số:
   - **Name**: `johnchef` (hoặc tên bạn muốn)
   - **Region**: `Singapore`
   - **Branch**: `main`
   - **Language / Runtime**: `Docker` *(Render tự đọc file `Dockerfile` ở thư mục gốc)*
   - **Instance Type**: `Free`
4. Vào mục **Environment Variables**, thêm các biến sau:
   - `DATABASE_URL` = dán chuỗi kết nối Neon từ Bước 1 *(bắt buộc)*.
   - `ADMIN_PASSWORD` = `123456` *(hoặc mật khẩu >= 5 ký tự cho tài khoản `john`; nếu bỏ trống mặc định là `123456`)*.
   - *(Tuỳ chọn — để hiện mã QR chuyển khoản VietQR khi thanh toán)*:
     - `Bank__Id` = mã ngân hàng (vd: `vcb`, `mbbank`, `acb`, `tpb`, `bidv`, `techcombank`)
     - `Bank__Account` = số tài khoản ngân hàng
     - `Bank__Name` = TÊN CHỦ TÀI KHOẢN (không dấu)
5. Vào mục **Advanced**:
   - **Health Check Path**: `/healthz`
6. Bấm **Create Web Service**.
7. Chờ 5–8 phút để Render build Docker ReadyToRun và khởi động. Khi trạng thái chuyển sang **Live**, bạn sẽ có đường dẫn dạng:
   ```text
   https://johnchef-xxxx.onrender.com
   ```
   *(Mẹo: Bạn cũng có thể dùng **New + → Blueprint** và chọn repo để Render tự đọc file `render.yaml`, sau đó chỉ cần điền `DATABASE_URL`).*

### Bước 4 — Giữ web luôn thức với UptimeRobot
Gói Render Free sẽ ngủ nếu 15 phút không có truy cập (khi mở lại phải đợi ~40–60 giây).
1. Truy cập https://uptimerobot.com → đăng ký tài khoản miễn phí.
2. Bấm **Add New Monitor**:
   - **Monitor Type**: `HTTP(s)`
   - **Friendly Name**: `John Chef`
   - **URL (or IP)**: `https://johnchef-xxxx.onrender.com/healthz`
   - **Monitoring Interval**: `5 minutes`
3. Lưu lại. Endpoint `/healthz` trả về `ok` mà không truy vấn DB nên vừa giữ Render thức liên tục, vừa không tiêu tốn giờ compute của Neon khi vắng khách.

### Bước 5 — Cho tải APK không bị lag (khuyên dùng)
Render Free rất yếu (~0,1 CPU) và hay ngủ, nên phát file APK 17 MB từ Render dễ bị đứng/không bấm được. Hãy để APK nằm ở GitHub Releases:
1. Vào repo GitHub → **Releases** → **Draft a new release** → kéo file `JohnChef.apk` vào mục *Attach binaries* → **Publish release**.
2. Chuột phải vào file `JohnChef.apk` trong release → **Copy link address** (dạng `https://github.com/<user>/<repo>/releases/download/v1/JohnChef.apk`).
3. Render → service `johnchef` → **Environment** → thêm biến `APK_URL` = link vừa copy → **Save** (Render tự deploy lại).
4. Từ giờ nút **Tải APK** và mã QR sẽ chuyển thẳng tới GitHub; nếu không đặt `APK_URL` thì web vẫn phát file trong `web/wwwroot/apk/` như cũ.

> Khi cài bản web mới, trình duyệt sẽ tự nhận Service Worker `jc-v22`. Nếu máy đang giữ bản cũ, mở web rồi tải lại trang 2 lần.

> **In PDF**: dùng trên Chrome/Edge (máy tính hoặc điện thoại). App APK (WebView) không hỗ trợ in, app sẽ nhắc mở bằng Chrome.

---

## 4. Deploy & cài đặt App Mobile

App mobile và Web dùng chung 1 máy chủ & 1 database, nên đơn hàng / bàn / bếp / hóa đơn đồng bộ realtime giữa Web và Mobile.

### Cách A — Cài trực tiếp dạng PWA (khuyên dùng, chạy trên cả Android & iOS)
1. Trên điện thoại, mở link đã deploy `https://johnchef-xxxx.onrender.com` (hoặc dùng máy tính ở LAN mở `http://<IP-máy-tính>:5000`).
   - Có thể đăng nhập trên Web → bấm avatar góc trên phải → **Cài app điện thoại (QR)** → dùng camera quét để mở nhanh.
2. Cài ra màn hình chính:
   - **Android (Chrome)**: Menu `⋮` → **Cài đặt ứng dụng** / **Thêm vào màn hình chính**.
   - **iPhone (Safari)**: Nút **Chia sẻ** (`↑`) → **Thêm vào Màn hình chính**.
3. Sau khi mở qua một lần các trang *Bàn & Order*, *Bếp*, app tự lưu cache để hoạt động cả khi mất mạng và tự đồng bộ khi có mạng lại.

### Cách B — Build file `.apk` Android từ `.NET MAUI` (`mobile/JohnChef.Mobile`)
Yêu cầu máy tính đã cài Visual Studio workload **.NET Multi-platform App UI development** + Android SDK.
1. **Chạy thử trên Android Emulator (Debug)**:
   - Chạy Web ở local trước (`http://localhost:5000`).
   - Trong Visual Studio, đặt Startup Project = `JohnChef.Mobile`, chọn `Pixel 7 - API 34` (hoặc emulator bạn có), bấm ▶.
   - Địa chỉ mặc định của app là `http://10.0.2.2:5000` (tự trỏ về `localhost:5000` của máy tính).
2. **Build APK để cài lên điện thoại thật**:
   ```bash
   cd mobile/JohnChef.Mobile
   dotnet publish -f net8.0-android -c Release
   ```
   File `.apk` sẽ nằm trong thư mục `mobile/JohnChef.Mobile/bin/Release/net8.0-android/publish/` (file có đuôi `-Signed.apk`).
3. Chép file `-Signed.apk` vào điện thoại Android và cài đặt.
4. Khi mở app lần đầu, nếu kết nối tới máy chủ Render, bấm **Đổi địa chỉ máy chủ** (hoặc khi màn hình lỗi hiện ra) và nhập:
   ```text
   https://johnchef-xxxx.onrender.com
   ```
   *(Nếu test qua Wi-Fi nội bộ với máy tính chạy profile `Web - dien thoai that (LAN)`, nhập `http://<IP-máy-tính>:5000`).*

---

## 5. Cập nhật mã nguồn & Khắc phục sự cố

### Cập nhật sau khi sửa code
Chỉ cần push code mới lên nhánh `main` của GitHub (`git add . && git commit -m "..." && git push`), Render sẽ tự động build lại và deploy phiên bản mới mà không mất dữ liệu trong Neon.

### Sự cố thường gặp
| Hiện tượng | Nguyên nhân & Cách xử lý |
|---|---|
| Bị giữ lại cache cũ sau khi cập nhật | Mở trình duyệt nhấn **Ctrl + F5**, hoặc `F12 → Application → Service Workers → Unregister` rồi tải lại trang. |
| Lần đầu vào web chậm ~40s | Render Free đang khởi động lại từ trạng thái ngủ; hãy bật UptimeRobot ở Mục 3 - Bước 4. |
| Báo lỗi DB khi khởi động (`DB chưa sẵn sàng`) | Kiểm tra lại `DATABASE_URL` trên Render (phải có `?sslmode=require` với Neon) hoặc kiểm tra PostgreSQL local đã bật chưa. |
| App MAUI báo `Không kết nối được máy chủ` | Kiểm tra Web server đang chạy, đúng địa chỉ (`10.0.2.2:5000` cho emulator, IP LAN cho máy thật cùng Wi-Fi, hoặc link `https://...onrender.com`). Với LAN Windows, cho phép cổng `5000` qua Windows Firewall. |
| Muốn reset lại dữ liệu mẫu ban đầu | Trên Neon SQL Editor (hoặc PostgreSQL local) chạy: `drop schema public cascade; create schema public;` rồi khởi động lại Web server. |
