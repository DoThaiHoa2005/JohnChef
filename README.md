# 🍜 John Chef — Quản lý bán hàng nhà hàng (Web + Mobile)

ASP.NET Core 8 **MVC** · PostgreSQL · Kiến trúc **GUI – BUS – DAO** · PWA chạy offline · Realtime (SSE)

## Cấu trúc thư mục (GUI – BUS – DAO)

```text
JohnChef/
├── JohnChef.sln                 ← mở file này bằng Visual Studio
├── web/                         ← WEB & API (ASP.NET Core 8)
│   ├── GUI/
│   │   ├── Controllers/         ← Auth, Pages, Public, Mobile, API Controllers
│   │   └── Views/               ← Razor Views (Public, Account, Home, Pos, Kitchen, Menu, Reports, Crud...)
│   ├── BUS/                     ← Tầng nghiệp vụ (PosService, CatalogService, ReportService, CrudService, ReviewService, ImageService, Bootstrap, Infra)
│   ├── DAO/                     ← Tầng truy cập dữ liệu (Db.cs: Npgsql pooling, Session, Transaction)
│   ├── DTO/                     ← Dtos.cs, Meta.cs, Nav.cs, IconMap.cs
│   ├── wwwroot/                 ← css/ js/ fonts/ icons/ img/ sw.js manifest.webmanifest
│   └── Properties/launchSettings.json
├── mobile/
│   ├── README.md
│   └── JohnChef.Mobile/         ← App Android .NET MAUI (cũng chia GUI / BUS / DAO / DTO)
├── database/                    ← schema.sql, seed.sql, seed2.sql, seed3.sql
├── docs/CAU_TRUC_DO_AN.md       ← Sơ đồ kiến trúc GUI - BUS - DAO
├── Dockerfile · render.yaml
└── HUONG_DAN_DEPLOY.md          ← Hướng dẫn deploy chi tiết (Local, Neon, Render, UptimeRobot, Mobile/APK)
```

## Chạy bằng Visual Studio
> Dùng **File → Open → Project/Solution → JohnChef.sln** (không dùng "Open a local folder"). Dự án dùng **.NET 8** (`global.json`). Hoặc bấm đúp `chay-web.bat`.
1. Cài PostgreSQL (hoặc Docker: `docker run -d --name pg -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=johnchef -p 5432:5432 postgres:16`).
2. Mở `JohnChef.sln` → chọn cấu hình chạy:
   - **Web - quan ly**: mở **trang công khai (`/`)** trước, bấm **Nhân viên** để đăng nhập.
   - **Web - xem thu giao dien mobile**: mở `/mobile` (khung điện thoại 412px xem thử trên máy tính).
   - **Web - dien thoai that (LAN)**: điện thoại cùng Wi-Fi mở `http://<IP máy tính>:5000/mobile`.
3. Bấm ▶. Lần đầu app tự tạo bảng và nạp dữ liệu mẫu.

## Tài khoản đăng nhập
| Vai trò | Tài khoản | Mật khẩu |
|---|---|---|
| Admin | `john` | `123456` |
| Quản lý | `Hòa` | `12345` |
| Nhân viên | `Hân` | `12345` |

Xem hướng dẫn deploy chi tiết tại [HUONG_DAN_DEPLOY.md](HUONG_DAN_DEPLOY.md).
