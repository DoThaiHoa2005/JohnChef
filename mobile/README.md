# Mobile — John Chef

Giao diện mobile là app nâu–cam (trang chủ, Bàn & Order, Bếp, Hóa đơn). Dùng chung máy chủ và CSDL với web. Khi mở app sẽ hiển thị **trang công khai (`/`)** trước, nhân viên bấm **Nhân viên** để đăng nhập.

## Cách 1 (khuyên dùng, không cần cài thêm): chạy trong Visual Studio
Chọn cấu hình **Web - xem thu giao dien mobile** → trình duyệt mở `/mobile` với khung điện thoại 412px.

## Cách 2: điện thoại thật
1. Chọn cấu hình **Web - dien thoai that (LAN)**, cho phép Windows Firewall khi được hỏi.
2. Điện thoại cùng Wi-Fi mở `http://<IP máy tính>:5000/mobile` (xem IP bằng `ipconfig`).
3. Android Chrome: ⋮ → *Cài đặt ứng dụng*. iPhone Safari: Chia sẻ → *Thêm vào Màn hình chính*.
Sau khi deploy lên Render, dùng link `https://...onrender.com` thay cho IP.

## Chạy emulator Android (app MAUI)
1. Chạy web trước (cấu hình **Web - quan ly**, rồi dừng hoặc để chạy nền bằng `chay-web.bat`).
2. Ở thanh công cụ Visual Studio chọn **Startup project = JohnChef.Mobile**.
3. Mục bên cạnh nút ▶ (Debug Target) chọn **Android Emulator → Pixel 7 - API 34**, rồi bấm ▶.

## Cách 3: build APK / app Android .NET MAUI — `JohnChef.Mobile/`
App bọc giao diện mobile trong WebView, có màn hình báo lỗi mạng và đổi địa chỉ máy chủ.
- Cần workload **.NET Multi-platform App UI** (Visual Studio Installer) và Android SDK/emulator.
- Địa chỉ mặc định `http://10.0.2.2:5000` (dùng cho Android Emulator khi Web đang chạy trên máy tính).
- Máy thật: bấm **Đổi địa chỉ máy chủ** và nhập IP máy tính (`http://<IP>:5000`) hoặc link Render (`https://...onrender.com`).
