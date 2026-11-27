# Cấu trúc đồ án John Chef (Kiến trúc 3 tầng GUI – BUS – DAO)

## 1. Sơ đồ phân tầng & thư mục

```text
JohnChef/
├── JohnChef.sln                    # Solution mở bằng Visual Studio
├── web/                            # Máy chủ ASP.NET Core 8 MVC + API + PWA
│   ├── GUI/                        # [Tầng Giao diện - Presentation]
│   │   ├── Controllers/            # AuthController, PagesController, PublicController, ApiControllers
│   │   └── Views/                  # Razor Views (Account, Home, Pos, Kitchen, Invoices, Menu, Inventory, Reports, Crud, Mobile, Review, Shared)
│   ├── BUS/                        # [Tầng Nghiệp vụ - Business Logic]
│   │   ├── Bootstrap.cs            # Khởi tạo schema & dữ liệu mẫu lần đầu
│   │   ├── PosService.cs           # Nghiệp vụ bàn, order, bếp, đặt bàn, thanh toán, voucher
│   │   ├── CatalogService.cs       # Thực đơn, công thức món, nhập hàng
│   │   ├── ReportService.cs        # Tổng quan, trang chủ mobile, báo cáo doanh thu, hóa đơn
│   │   ├── ReviewService.cs        # Đánh giá QR & tự phát hành voucher
│   │   ├── CrudService.cs          # CRUD tổng quát theo metadata
│   │   ├── ImageService.cs         # Lưu/tải ảnh món ăn trong PostgreSQL
│   │   └── Infra.cs                # EventHub (SSE realtime), băm mật khẩu PBKDF2, DbXmlRepository
│   ├── DAO/                        # [Tầng Truy cập dữ liệu - Data Access Object]
│   │   └── Db.cs                   # Npgsql connection pooling, Session, Transaction (Tx), sinh mã NextId
│   ├── DTO/                        # [Đối tượng truyền dữ liệu & Metadata]
│   │   ├── Dtos.cs                 # Record DTO request/view-model
│   │   ├── Meta.cs                 # Metadata các bảng CRUD
│   │   ├── Nav.cs                  # Cấu hình menu điều hướng theo vai trò
│   │   └── IconMap.cs              # Ánh xạ icon SVG
│   ├── wwwroot/                    # Tài nguyên tĩnh GUI (css, js, fonts, icons, img, sw.js, manifest.webmanifest)
│   ├── Properties/launchSettings.json
│   ├── appsettings.json
│   ├── Program.cs
│   └── JohnChef.Web.csproj
├── mobile/
│   ├── README.md
│   └── JohnChef.Mobile/            # Ứng dụng Android (.NET MAUI WebView) theo GUI - BUS - DAO - DTO
│       ├── GUI/                    # MainPage.xaml, MainPage.xaml.cs
│       ├── BUS/                    # ServerConfigBus.cs (kiểm tra URL & điều hướng)
│       ├── DAO/                    # ServerConfigDao.cs (lưu/đọc Preferences trên thiết bị)
│       ├── DTO/                    # ServerConfig.cs
│       ├── Platforms/              # Cấu hình Android (AndroidManifest, MainActivity, MainApplication)
│       └── Resources/              # AppIcon, Splash
├── database/
│   ├── schema.sql                  # Cấu trúc bảng PostgreSQL
│   ├── seed.sql                    # Dữ liệu mẫu cơ bản & tài khoản
│   ├── seed2.sql                   # Dữ liệu món mở rộng
│   └── seed3.sql                   # Thực đơn châu Âu
├── Dockerfile
├── render.yaml
├── README.md
└── HUONG_DAN_DEPLOY.md             # Hướng dẫn deploy chi tiết
```

## 2. Luồng xử lý

`GUI (Views/JS hoặc MAUI App) → GUI/Controllers (MVC + API) → BUS (Service) → DAO (Db.cs) → PostgreSQL`

- Khi mở web hoặc app mobile, hệ thống hiển thị **trang công khai (`/`)** (thực đơn nhà hàng + đặt bàn trước) trước.
- Nhân viên / quản lý / admin bấm **Nhân viên** (`/dang-nhap`) để đăng nhập vào hệ thống quản trị & vận hành.
- Web và Mobile dùng chung một máy chủ, API và cơ sở dữ liệu PostgreSQL nên mọi thay đổi (bàn, order, bếp, hóa đơn) đồng bộ realtime qua SSE (`/api/events`).
- Tài khoản mặc định:
  - Admin: `john` / `123456`
  - Quản lý: `Hòa` / `12345`
  - Nhân viên: `Hân` / `12345`
