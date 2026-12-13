# ichiE Shop — Nền tảng Thương mại Điện tử Mô hình & Đồ chơi Sở thích

> **Đồ án tốt nghiệp**: Hệ thống Web API & Web Client thương mại điện tử chuyên biệt cho mô hình lắp ráp, Figure và Tokusatsu (Gunpla, Scale Figure, Kamen Rider, Super Sentai...).

---

## Mục lục

1. [Giới thiệu](#1-giới-thiệu)
2. [Kiến trúc hệ thống](#2-kiến-trúc-hệ-thống)
3. [Công nghệ sử dụng](#3-công-nghệ-sử-dụng)
4. [Yêu cầu môi trường](#4-yêu-cầu-môi-trường)
5. [Cấu hình cơ sở dữ liệu & Tự động Seed](#5-cấu-hình-cơ-sở-dữ-liệu--tự-động-seed)
6. [Hướng dẫn chạy ứng dụng (Development)](#6-hướng-dẫn-chạy-ứng-dụng-development)
7. [Tài khoản demo](#7-tài-khoản-demo)
8. [Danh sách tính năng](#8-danh-sách-tính-năng)
9. [Giải pháp an toàn & Bảo mật](#9-giải-pháp-an-toàn--bảo-mật)
10. [Kiểm thử tự động (Unit & Integration Tests)](#10-kiểm-thử-tự-động-unit--integration-tests)
11. [Cấu trúc thư mục dự án](#11-cấu-trúc-thư-mục-dự-án)
12. [Triển khai, sao lưu & tài liệu khác](#12-triển-khai-sao-lưu--tài-liệu-khác)

---

## 1. Giới thiệu

**ichiE Shop** là giải pháp thương mại điện tử toàn diện được thiết kế chuyên biệt cho cộng đồng người sưu tầm mô hình và đồ chơi sở thích tại Việt Nam:
- **Backend**: Cung cấp RESTful Web API chuẩn hóa, hiệu năng cao, tích hợp xác thực JWT, ghi log Serilog, tài liệu Swagger tương tác và quản trị phân quyền đa tầng.
- **Frontend / Client**: Xây dựng trên nền ASP.NET Core MVC (Razor Views) kết nối Server-to-Server qua HTTP Typed `ApiClient` bảo mật, thân thiện với SEO và tối ưu trải nghiệm người dùng.
- **Tính năng đặc thù**: Ngoài mua sắm sản phẩm mới, hệ thống hỗ trợ **Ký gửi mô hình 2nd hand** (thẩm định chất lượng & định giá chuyên gia), **Blog cộng đồng chia sẻ kinh nghiệm lắp ráp & sơn mô hình**, cùng hệ thống **Mã giảm giá (Coupon)** và tra cứu đơn hàng realtime.

---

## 2. Kiến trúc hệ thống

Hệ thống đang chuyển sang **kiến trúc microservice** theo đề tài: API Gateway (YARP) đứng trước, các service tách dần khỏi phần lõi — lộ trình, ranh giới service và trạng thái ở `docs/kien-truc-microservice.md`. Bên trong mỗi service vẫn áp dụng chặt chẽ mô hình **Clean Architecture** (Onion Architecture) kết hợp các mẫu thiết kế hướng đối tượng: **Repository Pattern**, **Unit of Work**, **Service Layer** và **Event-carried state transfer** (bản sao dữ liệu cập nhật bằng sự kiện).

```
                           ┌───────────────────────────┐
                           │   IchiEShop.WebMvc        │ (MVC Razor Client)
                           └─────────────┬─────────────┘
                                         │ HTTP REST (ApiClient)
                                         ▼
                           ┌───────────────────────────┐
                           │   IchiEShop.Gateway       │ (API Gateway — YARP, cổng 5100)
                           └─────────────┬─────────────┘
                                         │ chuyển tiếp theo đường dẫn
                                         ▼
                           ┌───────────────────────────┐
                           │   IchiEShop.WebApi        │ (Core — Controllers, Filters, Serilog)
                           └─────────────┬─────────────┘   Identity / Catalog / Inventory service: cùng
                                         │                 khuôn Api → Application → Infrastructure → Domain
                     ┌───────────────────┴───────────────────┐
                     ▼                                       ▼
      ┌───────────────────────┐                 ┌──────────────────────────┐
      │  IchiEShop.Services   │                 │IchiEShop.Infrastructure  │
      └──────────┬────────────┘                 └────────────┬─────────────┘
                 │                                           │
                 └───────────────────────┬───────────────────┘
                                         ▼
                           ┌───────────────────────────┐
                           │   IchiEShop.Application   │ (DTOs, Interfaces, Exceptions)
                           └─────────────┬─────────────┘
                                         ▼
                           ┌───────────────────────────┐
                           │     IchiEShop.Entity      │ (Domain Models, Enums)
                           └───────────────────────────┘
```

### Nguyên tắc độc lập & Phụ thuộc 1 chiều:
1. **IchiEShop.Entity**: Tầng lõi chứa Domain Models thuần túy (`Order`, bản sao danh mục `CatalogProduct`, `Coupon`, `ConsignmentItem`, `ContactRequest`...), không phụ thuộc bất kỳ thư viện bên ngoài hay cơ sở dữ liệu nào.
2. **IchiEShop.Application**: Chứa Interfaces (`IRepository`, `IUnitOfWork`, `IProductService`...), DTOs, ViewModels và các ngoại lệ nghiệp vụ (`BusinessException`). **Tuyệt đối không tham chiếu Infrastructure**.
3. **IchiEShop.Infrastructure**: Hiện thực hạ tầng EF Core 10 DbContext (`IchiEShopDbContext`), cấu hình Fluent API, Repository, UnitOfWork, ASP.NET Core Identity và cơ chế Seed dữ liệu.
4. *(Bỏ ở microservice G4)* **IchiEShop.Caching** — bộ nhớ đệm trong tiến trình: khi chạy nhiều bản Catalog, mỗi bản giữ cache riêng sẽ trả dữ liệu cũ sau khi admin sửa ở bản khác, nên service được giữ "không trạng thái" (xem `docs/kien-truc-microservice.md`).
5. **IchiEShop.Services**: Hiện thực toàn bộ logic nghiệp vụ của Core (OrderService, CouponService, ConsignmentService, BlogService, ContactService...), thực hiện ánh xạ thủ công Entity ↔ DTO tại `Services/Mappings`.
6. **IchiEShop.WebApi**: Cổng giao tiếp REST API, tích hợp JWT Authentication, Global Exception Middleware, ApiResponse Envelope Wrapper, Serilog Logging và Swagger OpenAPI.
7. **IchiEShop.WebMvc**: Ứng dụng Web Client cho khách hàng và Area Admin cho ban quản trị, giao tiếp với API thuần túy qua `ApiClient` bằng HTTP Server-to-Server (không phụ thuộc DbContext hay Service trực tiếp).
8. **IchiEShop.Test**: Bộ kiểm thử tự động gồm Unit Tests (xUnit + EF InMemory) và Integration Tests (WebApplicationFactory + SQL Test Database).

---

## 3. Công nghệ sử dụng

- **Framework**: .NET 10 (C# 14 / C# 13 modern features)
- **ORM**: Entity Framework Core 10 (Code-First Migrations, SQL Server Provider)
- **Cơ sở dữ liệu**: Microsoft SQL Server (hỗ trợ Collation `Vietnamese_CI_AS` tìm kiếm tiếng Việt không phân biệt hoa thường và dấu)
- **Bảo mật & Danh tính**: ASP.NET Core Identity, JWT (JSON Web Token), Cookie Authentication (MVC Client)
- **Giao diện Client**: ASP.NET Core MVC (Razor Views + partial view làm component), CSS thuần theo design token (port từ bản thiết kế tĩnh, không dùng Bootstrap), FontAwesome, AOS, JavaScript thuần
- **Logging**: Serilog (`Serilog.AspNetCore`, `Serilog.Sinks.Console`, `Serilog.Sinks.File` rolling hàng ngày)
- **Tài liệu API**: Swashbuckle Swagger UI (OpenAPI v3) tích hợp nút Authorize Bearer JWT
- **Giao tiếp giữa service**: YARP (API Gateway), MassTransit 8 + RabbitMQ (Transactional Outbox / Inbox)
- **Kiểm thử**: xUnit, `Microsoft.EntityFrameworkCore.InMemory`, `Microsoft.AspNetCore.Mvc.Testing` (WebApplicationFactory)

---

## 4. Yêu cầu môi trường

- **.NET SDK**: Phiên bản 10.0 trở lên (`dotnet --version`)
- **Cơ sở dữ liệu**: Microsoft SQL Server 2019 / 2022 hoặc SQL Server Express / LocalDB đang hoạt động tại `localhost`
- **Công cụ dòng lệnh EF Core**:
  ```bash
  dotnet tool install --global dotnet-ef
  ```

---

## 5. Cấu hình cơ sở dữ liệu & Tự động Seed

Chuỗi kết nối mặc định được cấu hình trong `src/IchiEShop.WebApi/appsettings.json`:
```json
"ConnectionStrings": {
  "IchiEShopDb": "Server=localhost;Database=IchiEShopDb_Code;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
}
```

> [!NOTE]
> **Cơ chế Tự động Khởi tạo (Auto Migration & Seeding)**:
> Khi khởi động ứng dụng Web API lần đầu, lớp `DbInitializer` sẽ:
> 1. Tự động áp dụng tất cả các bản Migration EF Core chưa chạy (`db.Database.MigrateAsync()`).
> 2. Thêm bản sao 2 tài khoản mẫu vào bảng `UserDirectory` (tài khoản gốc, vai trò `Admin`, `Staff`, `Warehouse`,
>    `Customer` và mật khẩu do **Identity service** tạo khi nó chạy lần đầu — CSDL riêng `IchiE_Identity`).
> 3. (Identity service) Tạo tài khoản mẫu quản trị (`admin`) và khách hàng (`khach`).
> 4. Nạp dữ liệu danh mục ban đầu gồm **40 sản phẩm chuẩn**, 5 danh mục, 7 thương hiệu, banner trang chủ, coupon ưu đãi (`GUNDAM15`, `ICHIE2024`, `PREORDER5` hạn 31/12/2027; `FREESHIP` để mẫu "tạm dừng") từ tệp kịch bản `seed-catalog.sql`.
> 5. Tài khoản mẫu chỉ được tạo khi **chưa tồn tại** — đổi mật khẩu thì giữ nguyên, nhưng xóa tài khoản thì lần khởi động sau sẽ tạo lại với mật khẩu mặc định (khi triển khai thật: đổi mật khẩu / khóa, đừng xóa — xem `docs/trien-khai.md` §6).
> Bạn **không cần** phải chạy kịch bản SQL thủ công bằng tay.

---

## 6. Hướng dẫn chạy ứng dụng (Development)

Hệ thống gồm nhiều tiến trình (microservice), mỗi tiến trình một cửa sổ terminal.

### Bước 0: Khóa ký JWT cho Identity service (bắt buộc, chỉ làm một lần trên mỗi máy)

Chỉ **Identity service** phát token, ký bằng khóa riêng RSA (RS256). Khóa là bí mật nên **không nằm trong `appsettings.json`**;
thiếu / sai / yếu (< 2048 bit) thì Identity từ chối khởi động và báo lỗi `Jwt:SigningKey`. Các service khác (Core…) **không
giữ khóa**: chúng tải khóa CÔNG KHAI từ `http://localhost:5111/.well-known/jwks.json` (cấu hình `Jwt:MetadataAddress`).

```bash
cd src/Services/Identity/IchiEShop.Identity.Api
dotnet user-secrets set "Jwt:SigningKey" "$(dotnet run --no-launch-profile -- --generate-signing-key)"
```

- Môi trường Production: biến môi trường `Jwt__SigningKey` (hai dấu gạch dưới).
- Đổi khóa thì mọi phiên đăng nhập cũ mất hiệu lực (người dùng đăng nhập lại) — hệ thống tự đưa về trang đăng nhập.
- **Nâng cấp từ bản trước G2** (CSDL cũ đã có tài khoản): chép tài khoản sang Identity một lần — `scripts/microservice/migrate-identity.sql` (hướng dẫn ở đầu file). Mọi người phải đăng nhập lại một lần (token cũ ký bằng khóa khác).

**RabbitMQ (sự kiện giữa các service):** cần Docker. Chưa có RabbitMQ thì hệ thống vẫn chạy: sự kiện nằm chờ trong bảng
`OutboxMessage` và được gửi bù khi RabbitMQ chạy; `/health/ready` báo 503 cho tới lúc đó (`/health` vẫn 200).

**Quên mật khẩu (mã OTP qua email):** vào `/Auth/Login#forgot` (trang đăng nhập admin có liên kết "Quên mật khẩu?"), nhập email → Identity gửi **mã xác nhận 6 số** (hiệu lực 10 phút, sai 5 lần là hủy, gửi lại sau 60 giây) → nhập mã + mật khẩu mới ngay trong ô đó. Chạy bằng `dotnet run` mà chưa khai báo SMTP thì thư được ghi thành file HTML trong `src/Services/Identity/IchiEShop.Identity.Api/mail-outbox/` (thư mục đã `.gitignore`) — mở file mới nhất để lấy mã; chạy Docker thì xem thư ở hộp thư thử http://localhost:5080. Cấu hình: `Email:OutboxPath` hoặc `Email:Smtp:*` (docs/trien-khai.md §4.1b).

**Giao diện thư:** mọi thư (mã OTP, xác nhận đơn, báo đổi trạng thái, thư giới thiệu sản phẩm) dùng chung khung `MailLayout` trong `src/BuildingBlocks/IchiEShop.Mail` — logo + màu website, thanh tiến trình đơn (Đặt hàng → Xác nhận → Đang giao → Hoàn tất), ảnh sản phẩm gắn thẳng vào thư, bảng tiền, nút xem đơn, khối hỗ trợ; kèm bản chữ thường để thư ít bị coi là thư rác. Mẫu thư khuyến mãi: `PromoMailTemplate` (banner, mã giảm giá, lưới sản phẩm 2 cột có giá gạch / % giảm, liên kết hủy nhận tin).

**Thư quảng cáo hàng loạt** (Admin → "Thư quảng cáo"): khách đăng ký ở chân trang rồi **bấm xác nhận trong thư** mới nhận tin; admin soạn chiến dịch (chọn tối đa 6 sản phẩm, xem trước khi gõ, gửi thử), bấm gửi → bộ gửi chạy nền trong Core gửi từng thư có giãn cách. Đúng Nghị định 91/2020: tiêu đề tự gắn `[QC]`, mỗi thư có liên kết hủy riêng + header `List-Unsubscribe` (nút "Hủy đăng ký" của Gmail), tối đa 3 thư/địa chỉ/24 giờ, tổng 300 thư/ngày (cấu hình mục `Newsletter`).

**Đăng nhập bằng Google**: nút "Tiếp tục với Google" ở trang đăng nhập (chỉ cần OAuth Client ID — đặt `GOOGLE_CLIENT_ID` trong `.env`, cách tạo ở `docs/trien-khai.md` §4.1f). Email mới tự tạo tài khoản khách hàng; email đã có tài khoản mật khẩu phải nhập mật khẩu một lần để liên kết; tài khoản nhân viên/quản trị không đăng nhập bằng Google.

**Đăng nhập bằng Facebook**: nút "Tiếp tục với Facebook" ngay dưới nút Google (Facebook JavaScript SDK — đặt `FACEBOOK_APP_ID` trong `.env`, `FACEBOOK_APP_SECRET` tùy chọn; cách tạo ứng dụng ở `docs/trien-khai.md` §4.1g). Identity kiểm token thuộc đúng App ID của shop qua Graph API rồi xử lý tài khoản như Google; Facebook không trả email thì trang mời bấm lại và cho quyền email. Một tài khoản liên kết được cả Google lẫn Facebook.

**Ảnh tải lên:** ảnh sản phẩm do **Catalog service** lưu vào `src/Services/Catalog/IchiEShop.Catalog.Api/wwwroot/uploads/products/`; ảnh banner / bài viết / ký gửi do Web API (Core) lưu vào `src/IchiEShop.WebApi/wwwroot/uploads/` (đều đã `.gitignore`) và tự phục vụ qua Gateway `http://localhost:5100/uploads/...` — khác origin với Web MVC (:5200) nên URL ảnh tải lên là **tuyệt đối** (kèm host), không giống ảnh seed (đường dẫn tương đối). Cấu hình `App:SelfUrl` trong `appsettings.json` của Web API (mặc định `http://localhost:5100` — địa chỉ **Gateway**, không phải cổng riêng 5110 của Web API) dùng để dựng URL này — đổi khi triển khai. Chỉ nhận JPG/PNG/WebP, tối đa 5MB.

Hệ thống đang chuyển sang **microservice** (lộ trình và trạng thái từng giai đoạn: `docs/kien-truc-microservice.md`).
Hiện chạy 6 tiến trình, bật theo thứ tự: Identity → Catalog → Inventory → Web API (Core) → API Gateway → Web MVC.

### Bước 1a: Khởi chạy Identity service (Port 5111, chỉ dùng nội bộ)
```bash
cd src/Services/Identity/IchiEShop.Identity.Api
dotnet run --urls http://localhost:5111
```
- CSDL riêng `IchiE_Identity` (tự tạo + tạo tài khoản mẫu lần đầu). Swagger: `http://localhost:5111/swagger`.
- Khóa công khai: `http://localhost:5111/.well-known/jwks.json`. Nhật ký: `logs/identity-YYYYMMDD.log`.

### Bước 1a2: Khởi chạy Catalog service (Port 5112, chỉ dùng nội bộ)
```bash
cd src/Services/Catalog/IchiEShop.Catalog.Api
dotnet run --urls http://localhost:5112
```
- CSDL riêng `IchiE_Catalog` (tự tạo + nạp 40 sản phẩm mẫu lần đầu): sản phẩm, ảnh, biến thể, danh mục, thương hiệu, series.
- Phát `ProductCatalogChanged` / `CategoryCatalogChanged` cho Core + Inventory; nhận tồn (Inventory), lượt bán và điểm đánh giá (Core).
- **Nâng cấp từ bản trước G4** (CSDL cũ đã có sản phẩm): chép sang Catalog một lần, **trước** khi chạy Catalog lần đầu — `scripts/microservice/migrate-catalog.sql` (hướng dẫn ở đầu file).

### Bước 1b: Khởi chạy Inventory service (Port 5113, chỉ dùng nội bộ)
```bash
cd src/Services/Inventory/IchiEShop.Inventory.Api
dotnet run --urls http://localhost:5113
```
- CSDL riêng `IchiE_Inventory` (tự tạo + 4 nhà cung cấp mẫu lần đầu): tồn kho, phiếu kho, nhà cung cấp, phiếu giữ hàng theo đơn.
- Nhận `OrderPlaced` / `OrderCancelled` từ Core (saga đặt hàng), phát `StockReserved` / `StockReservationFailed` / `ProductStockChanged`.
- **Nâng cấp từ bản trước G3** (CSDL cũ đã có tồn kho): chép sang Inventory một lần — `scripts/microservice/migrate-inventory.sql`.

### Bước 1c: Khởi chạy Web API — Core service (Port 5110, chỉ dùng nội bộ)
```bash
cd src/IchiEShop.WebApi
dotnet run --urls http://localhost:5110
```
- **Kiểm sống**: `http://localhost:5110/health` → `Healthy` · đủ phụ thuộc (RabbitMQ): `/health/ready`
- **File nhật ký**: sinh tự động tại thư mục `src/IchiEShop.WebApi/logs/ichie-YYYYMMDD.log` (mỗi dòng có mã `X-Correlation-Id`)

### Bước 2: Khởi chạy API Gateway (Port 5100 — cửa vào duy nhất)
```bash
cd src/Gateway/IchiEShop.Gateway
dotnet run --urls http://localhost:5100
```
- **REST API Root**: `http://localhost:5100` (Gateway chuyển tiếp tới service phù hợp theo đường dẫn — bảng route ở `appsettings.json`, mục `Yarp`)
- **Tài liệu Swagger UI**: `http://localhost:5100/swagger`
- **File nhật ký**: `src/Gateway/IchiEShop.Gateway/logs/gateway-YYYYMMDD.log` — cùng mã tương quan với log của service phía sau

### Bước 3: Khởi chạy Web Client MVC (Port 5200)
```bash
cd src/IchiEShop.WebMvc
dotnet run --urls http://localhost:5200
```
- **Cửa hàng (Public)**: `http://localhost:5200`
- **Khu vực Quản trị (Admin Area)**: `http://localhost:5200/Admin`

*(Lưu ý: `ApiBaseUrl` trong `src/IchiEShop.WebMvc/appsettings.json` trỏ về **Gateway** `http://localhost:5100/` — MVC không gọi thẳng Web API ở 5110)*

### Cách khác: chạy cả cụm bằng Docker Compose (cần Docker Desktop)
```powershell
powershell -ExecutionPolicy Bypass -File scripts/docker/init-env.ps1   # một lần: sinh .env chứa bí mật (không đưa lên git)
docker compose up -d --build                                           # SQL Server, RabbitMQ, 4 service, Gateway, MVC
docker compose up -d --scale catalog=3                                 # demo mở rộng: 3 bản Catalog
powershell -ExecutionPolicy Bypass -File scripts/docker/demo-scale.ps1 # đếm mỗi bản nhận bao nhiêu yêu cầu
```
Mở `http://localhost:5200` (cửa hàng) · `http://localhost:15672` (RabbitMQ). Chi tiết, demo chịu lỗi và kết quả đo thật: `docs/kien-truc-microservice.md` §8.

---

## 7. Tài khoản demo

| Tên đăng nhập | Mật khẩu | Vai trò (Role) | Phạm vi truy cập |
|---|---|---|---|
| **admin** | `Admin@123` | **Admin** | Toàn quyền quản trị, gồm cả Doanh thu và Tài khoản (phân quyền nhân viên) |
| **khach** | `Khach@123` | **Customer** | Mua hàng, xem/hủy đơn của bản thân, sổ địa chỉ, yêu thích, đánh giá sản phẩm đã mua |

Vai trò `Staff` dùng được mọi trang Admin **trừ** Doanh thu và Tài khoản (chỉ `Admin`). Admin tạo tài khoản nhân viên ở **Admin → Tài khoản**.

> Sau khi đổi mật khẩu, khóa tài khoản hoặc đổi vai trò, mọi phiên đăng nhập cũ của người đó hết hiệu lực ngay (security stamp trong JWT) — người dùng phải đăng nhập lại.

---

## 8. Danh sách tính năng

> Đối chiếu từng mục với mã yêu cầu của đề cương: `docs/doi-chieu-de-cuong.md`.

### A. Phân hệ Khách hàng (Public & Customer)
- **Trang chủ**: slider banner do admin quản lý, Sale trong ngày (đồng hồ đếm ngược), Hàng mới & Pre-order (tab lọc), mua theo series, thương hiệu, tin cộng đồng.
- **Danh sách & bộ lọc sản phẩm**: lọc theo danh mục, thương hiệu, series, trạng thái, grade, tỉ lệ, khoảng giá; tìm theo tên/SKU; sắp xếp; phân trang — toàn bộ tính trên server (`api/products`).
- **Chi tiết sản phẩm**: gallery ảnh, thông số, mô tả, tồn kho, đánh giá; **chọn biến thể** (Màu × Phiên bản Standard/Limited — giá, tồn kho, ảnh theo biến thể) và **Tình trạng Mới / Cũ** (hàng cũ = món ký gửi đã định giá cùng mẫu).
- **Giỏ hàng**: thêm/bớt/xóa theo từng dòng sản phẩm + biến thể + món 2nd, ngăn giỏ trượt, không bắt buộc đăng nhập; giỏ + mã giảm giá lưu trong cookie đã mã hóa (Data Protection) 30 ngày — còn nguyên khi đóng trình duyệt hay khởi động lại server, ngưỡng freeship lấy từ server.
- **Thanh toán & đặt hàng**: địa chỉ theo **34 tỉnh/thành mới** + phường/xã chọn theo tỉnh, chọn nhanh từ sổ địa chỉ; vận chuyển tiêu chuẩn 30.000đ (miễn phí đơn ≥ 500.000đ) hoặc hỏa tốc 55.000đ (luôn tính phí) — tính server-side; voucher; COD / chuyển khoản / ví (mô phỏng). Đơn tạo trong transaction: giữ giá, trừ kho theo biến thể, khóa món 2nd.
- **Mã giảm giá**: kiểm hạn, lượt dùng, đơn tối thiểu; giảm theo % hoặc số tiền; gợi ý mã đang dùng được.
- **Đơn hàng của tôi**: lịch sử, chi tiết, dòng thời gian trạng thái; **hủy đơn** khi còn chờ xử lý (tự hoàn kho). Tra đơn theo mã chỉ cho chủ đơn hoặc người nhập đúng SĐT nhận hàng.
- **Tài khoản**: đăng ký, đăng nhập, quên/đặt lại mật khẩu (email mô phỏng ghi file), hồ sơ, đổi mật khẩu, **sổ nhiều địa chỉ + mặc định**, **danh sách yêu thích**.
- **Đánh giá**: chỉ khách đã có đơn hoàn thành chứa sản phẩm, 1 đánh giá/sản phẩm.
- **Cộng đồng**: đọc bài viết, Chợ 2nd; **gửi bài viết / ký gửi đồ cũ kèm tối đa 6 ảnh** (JPG/PNG/WebP ≤ 5MB) — chờ admin duyệt/định giá.
- **Liên hệ**: gửi yêu cầu hỗ trợ (sinh mã `LH-xxxxxx`).
- **Trang lỗi**: 404/500 theo thiết kế.

### B. Phân hệ Quản trị (Admin / Staff)
- **Dashboard**: số liệu nhanh, doanh thu tháng, cảnh báo sắp hết hàng, chuông thông báo (đơn mới, bài/ký gửi chờ, liên hệ mới).
- **Sản phẩm**: danh sách, tìm kiếm, modal thêm/sửa, xóa mềm; **ảnh** (tải lên, xóa, đặt ảnh chính); **biến thể** (màu, phiên bản, SKU, giá riêng, tồn kho riêng — tồn sản phẩm = tổng biến thể).
- **Danh mục, Thương hiệu, Series, Nhà phân phối**: CRUD (chặn xóa khi còn sản phẩm tham chiếu).
- **Kho hàng**: phiếu nhập (nhà phân phối, giá nhập), điều chỉnh theo kiểm kê (bắt buộc lý do), lịch sử biến động kho — bán hàng/hủy đơn tự trừ/hoàn.
- **Đơn hàng**: lọc, xuất CSV, chi tiết; đổi trạng thái `Pending → Confirmed → Delivering → Completed / Cancelled` có lịch sử **ghi người thao tác**; **xác nhận đã thanh toán**.
- **Trang tĩnh**: chính sách bảo mật, điều khoản, đổi trả, vận chuyển, hướng dẫn mua hàng — admin tự soạn (định dạng đơn giản: `## tiêu đề`, `- gạch đầu dòng`, `**đậm**`; không nhận HTML), bật/tắt, thứ tự, chọn hiện ở chân trang; khách xem ở `/Page/{slug}` có mục lục.
- **Banner**: thêm/sửa/xóa, bật/tắt, thứ tự, ảnh, liên kết (chọn trang hoặc nhập đường dẫn) — trang chủ chỉ hiện banner đang bật.
- **Mã giảm giá**: CRUD, chặn xóa mã đã dùng.
- **Cộng đồng**: duyệt/từ chối bài viết (xem ảnh khách gửi); hàng ký gửi — xem ảnh, định giá, gắn với sản phẩm gốc để hiện ở mục "Hàng cũ", đánh dấu đã bán/từ chối.
- **Đánh giá**: lọc theo trạng thái/số sao/từ khóa, ẩn/hiện — điểm trung bình sản phẩm tự cập nhật.
- **Liên hệ**: `New → Processing → Resolved`, ghi thời điểm xử lý.
- **Doanh thu** *(chỉ Admin)*: theo tháng, tăng trưởng, **top sản phẩm bán chạy**, **danh sách tồn thấp** (≤ 5).
- **Tài khoản** *(chỉ Admin)*: tạo/sửa, đổi vai trò Admin/Staff/Customer, khóa tài khoản.
- **Hồ sơ admin**: đổi thông tin, đổi mật khẩu.
- Mọi bảng có xuất CSV (giờ theo giờ Việt Nam).

---

## 9. Giải pháp an toàn & Bảo mật

- **Chuẩn hóa xác thực JWT**: Token chứa định danh `sub`, tên người dùng và danh sách `roles`, ký bằng khóa bí mật HMAC-SHA256.
- **Phân quyền đa tầng (RBAC)**: Phân định ranh giới rõ ràng giữa quyền Khách hàng (`Customer`) và quyền Ban quản trị (`Admin`, `Staff`).
- **Bảo mật cấp đối tượng (Object-Level Authorization)**: Khách hàng chỉ được phép truy vấn và xem lịch sử đơn hàng do chính tài khoản của mình tạo lập (`GET /api/orders/mine`).
- **Quên mật khẩu an toàn (mã OTP 6 số)**: Phản hồi luôn giống nhau dù email có tồn tại hay không (chống dò tài khoản), tài khoản bị khóa không nhận thư, giới hạn gửi lại 60 giây/tài khoản; mã sinh bằng bộ sinh số ngẫu nhiên mật mã, chỉ lưu bản băm SHA-256 gắn với tài khoản, hết hạn sau 10 phút, dùng một lần, nhập sai 5 lần là hủy (mọi lỗi trả cùng một thông báo), không đưa mã vào tiêu đề thư; **chống đoán mã theo từng tài khoản**: tối đa 5 mã/giờ, sai dồn 10 lần trong 24 giờ thì khóa quên mật khẩu của tài khoản đó 24 giờ (đăng nhập bằng mật khẩu cũ không ảnh hưởng).
- **Phòng chống tấn công dò mật khẩu (Account Lockout)**: Tự động khóa tài khoản tạm thời nếu nhập sai mật khẩu liên tiếp vượt ngưỡng cho phép.
- **Kiểm dữ liệu đầu vào ở cả API lẫn MVC**: độ dài khớp cột CSDL, định dạng SĐT, phương thức thanh toán chỉ nhận COD/BANK/MOMO/VNPAY, số lượng 1–99/dòng — dữ liệu xấu trả 400 kèm thông báo tiếng Việt, không bao giờ 500.
- **Chống chuyển hướng mở (open redirect)**: `returnUrl` sau đăng nhập chỉ nhận đường dẫn nội bộ.
- **Giới hạn tần suất** (MVC, theo IP): form liên hệ/gửi bài/ký gửi/tra đơn 8 lần/phút, đăng nhập/đăng ký/quên mật khẩu 10 lần/phút → 429.
- **Sẵn sàng chạy sau Cloudflare**: `ReverseProxy__Mode=Cloudflare` → IP khách lấy từ `CF-Connecting-IP`, chỉ tin khi đến từ dải IP Cloudflare/localhost (Tunnel) — giới hạn tần suất tính đúng theo từng khách, không lách được bằng header giả. Bản chạy thật: cookie luôn `Secure`. Hướng dẫn cấu hình Cloudflare (Tunnel, SSL, WAF, rate limit, Access cho /Admin, cache): `docs/trien-khai.md` §11; mẫu `deploy/cloudflared/config.example.yml`, `deploy/cloudflare-firewall.ps1`.
- **Header bảo mật**: `X-Content-Type-Options: nosniff`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy` ở cả API và MVC.
- **Xung đột ghi đồng thời** (`RowVersion`): trả 409 "dữ liệu vừa được cập nhật, thử lại" thay vì lỗi hệ thống.
- **Thu hồi phiên ngay lập tức**: JWT mang security stamp (`sstamp`); Identity so với CSDL tài khoản, Core so với bản sao `UserDirectory` cập nhật bằng sự kiện — khóa tài khoản, đổi mật khẩu, đổi vai trò làm token cũ hết hiệu lực. Cookie MVC hết hạn cùng token; gặp 401 thì tự đăng xuất về trang đăng nhập.
- **Chỉ Identity ký được token (RS256)**: khóa riêng RSA ≥ 2048 bit đọc từ user-secrets / biến môi trường `Jwt__SigningKey` (Identity từ chối khởi động nếu thiếu/yếu); service khác chỉ có khóa công khai (JWKS) nên không giả mạo được token.
- **Tải ảnh an toàn**: chỉ JPG/PNG/WebP ≤ 5MB, **kiểm chữ ký nội dung (magic bytes)** chứ không chỉ tin Content-Type, tên file do server sinh (GUID), kiểm toàn bộ ảnh trước khi lưu; nội dung người dùng gửi luôn được encode (không `Html.Raw`) để chống stored XSS.
- **Kiểm soát nguồn gốc chia sẻ tài nguyên (CORS)**: Cấu hình giới hạn chỉ các domain được phê duyệt mới được phép gọi API.
- **Phòng chống tấn công CSRF**: Mọi form gửi dữ liệu POST trong ứng dụng WebMvc đều được xác thực với `[ValidateAntiForgeryToken]` và ASP.NET Antiforgery Token.
- **Xử lý ngoại lệ tập trung**: `GlobalExceptionMiddleware` bắt toàn bộ lỗi phát sinh, chuyển hóa thành phản hồi chuẩn hóa `ApiResponse<T>`, che giấu stack trace nhạy cảm ở môi trường Production.
- **Toàn vẹn dữ liệu đồng thời**: Sử dụng trường `RowVersion` (Timestamp concurrency token) cho các thực thể nhạy cảm như `Product`, `Order`, `Coupon` để ngăn chặn tranh chấp ghi đè dữ liệu.

---

## 10. Kiểm thử tự động (Unit & Integration Tests)

Hệ thống được trang bị bộ kiểm thử tự động toàn diện, thực thi độc lập và nhanh chóng:

```bash
dotnet test IchiEShop.slnx
```

> Hiện có **427 test, 100% đạt** (02/11/2026): Core 256, Catalog 73, Identity 44, Gateway 28, Inventory 26. Số lượng đổi theo từng sprint; con số mới nhất ghi ở `docs/ban-giao-ui-mvc.md` §2. Integration test cần SQL Server tại `localhost` (tự tạo DB `IchiEShopDb_IntegrationTest`). Bên dưới là ví dụ các nhóm test tiêu biểu, không phải danh sách đầy đủ.

### Ví dụ các nhóm test tiêu biểu:
- **Unit Tests** (Tầng Service):
  - `ContactServiceTests` (7 tests): Kiểm tra tìm kiếm theo ID, chuyển trạng thái canonical (`New` → `Processing` → `Resolved`), cập nhật tự động `ResolvedAt`, xóa `ResolvedAt` khi quay lại trạng thái trước, bắt ngoại lệ với trạng thái không hợp lệ, chuẩn hóa chữ thường/hoa, lọc phân trang theo trạng thái.
  - `ConsignmentServiceTests` (6 tests): Kiểm tra quy trình định giá và duyệt bán (`ApproveAsync`), kiểm tra ràng buộc giá > 0, xử lý không tìm thấy, ngăn chặn chuyển `Selling` khi chưa có giá thẩm định, chuyển trạng thái `Rejected`, xử lý trạng thái không hợp lệ.
  - `CouponServiceTests` (13 tests): Kiểm thử kiểm tra hợp lệ coupon (chiết khấu phần trăm, chiết khấu cố định, mã không tồn tại, mã tạm dừng, mã hết hạn, mã vượt quá số lượt dùng, đơn hàng chưa đạt giá trị tối thiểu); kiểm thử tạo mới (tạo hợp lệ, trùng mã, phần trăm > 100%, loại giảm giá không hợp lệ); kiểm thử xóa (xóa thành công khi chưa dùng, ngăn chặn xóa khi đã có đơn hàng tham chiếu).
  - `ProductServiceTests` (13 tests): Lọc theo thương hiệu/series/trạng thái/grade/scale (không phân biệt hoa-thường)/khoảng giá (theo giá hiệu lực `SalePrice ?? Price`), kết hợp nhiều bộ lọc, sắp xếp theo đánh giá và theo giá hiệu lực, phân trang không lặp/không bỏ sót, loại sản phẩm đã xóa mềm, `GetFacetsAsync` trả Grade/Scale thật có trong toàn bộ danh mục.
  - `ProductImageTests` (15 tests): Ảnh đầu tiên tự động là ảnh chính, xóa ảnh chính đôn ảnh còn lại theo `Position`, chặn loại file/kích thước không hợp lệ (không lưu file khi bị chặn), không cho xóa/đổi ảnh chính của sản phẩm khác, sắp xếp ảnh chính lên đầu.
  - `ProductVariantTests` (Catalog) + `OrderVariantTests` (Core): giá/tồn theo biến thể, tồn sản phẩm = tổng biến thể, đặt/hủy đơn theo đúng biến thể và món 2nd.
  - `InventoryServiceTests`: nhập kho, điều chỉnh có lý do, sản phẩm có biến thể bắt buộc chọn biến thể, lịch sử lọc theo loại/sản phẩm.
  - `ReviewModerationTests`: ẩn/hiện đánh giá cập nhật điểm trung bình, không đếm trùng.
  - `SubmissionImageTests`: ảnh kèm bài viết/ký gửi — lưu đúng thứ tự, chặn sai định dạng/quá 6 ảnh trước khi lưu, lỗi ghi file giữa chừng thì dọn sạch.
  - `ShippingFeeTests` (16 tests): `ShippingMethods.CalculateFee` — tiêu chuẩn miễn phí đúng ngưỡng 500.000đ, hỏa tốc không bao giờ miễn phí, phương thức rỗng/lạ mặc định về tiêu chuẩn, không phân biệt hoa-thường; `OrderService.CreateAsync` đặt hàng thật với từng phương thức tính đúng `ShippingFee`/`GrandTotal`.
- **Integration Tests** (End-to-End API via `WebApplicationFactory`):
  - Chạy trên cơ sở dữ liệu SQL Server độc lập `IchiEShopDb_IntegrationTest` (tự động xóa và tái tạo seed sạch mỗi lần chạy).
  - Kiểm tra định dạng vỏ bọc phản hồi `ApiResponse<T>`, phân trang danh sách sản phẩm.
  - Kiểm tra mã phản hồi chi tiết sản phẩm tồn tại (200) và không tồn tại (404).
  - Kiểm tra xác thực Bearer token: không có token (401 Unauthorized), token khách hàng gọi API admin (403 Forbidden).
  - Kiểm tra Admin token tạo sản phẩm thành công (201 Created) và truy xuất lại ngay lập tức.
  - Kiểm tra tính năng Validation: thiếu tên sản phẩm trả về 400 Bad Request kèm chi tiết lỗi thuộc tính `Name`.
  - Kiểm tra đăng nhập thất bại khi sai mật khẩu (400/401).
  - Kiểm thử toàn vẹn quy trình Đặt hàng: kiểm tra tính toán tổng tiền `GrandTotal` (tiền hàng + phí ship tự động) và xác nhận tồn kho `StockQuantity` bị khấu trừ chính xác.
  - Kiểm tra xác thực Coupon `GUNDAM15` qua API trả về mức giảm giá hợp lệ.
  - Kiểm tra bảo vệ endpoint quản trị Coupon (401 khi chưa đăng nhập, 200 khi có Admin token).
  - Đối chiếu bộ lọc sản phẩm (thương hiệu/series/trạng thái/grade/khoảng giá/sắp theo đánh giá) trên HTTP thật với kết quả tính lại từ một lần gọi không lọc — không hardcode số lượng theo dữ liệu seed; kiểm tra phân trang trang 2 không trùng sản phẩm với trang 1; kiểm tra `api/products/facets` trả danh sách không lặp, đã sắp alphabet.
  - Vòng đời ảnh sản phẩm qua HTTP thật (multipart upload) — tải lên, đặt ảnh chính, xóa ảnh có đôn ảnh còn lại; chặn file sai định dạng (400); chặn khách không có quyền Admin/Staff (401/403).

---

## 11. Cấu trúc thư mục dự án

```
ichiE_Shop_API/
├── docs/                                  # Tài liệu kỹ thuật (xem mục 12)
│   ├── doi-chieu-de-cuong.md
│   ├── trien-khai.md
│   ├── so-do.md
│   └── kiem-thu-thu-cong.md
├── scripts/                               # backup-db.ps1, restore-db.ps1, microservice/ (chép dữ liệu), docker/ (init-env, demo)
├── Dockerfile · docker-compose.yml        # chạy cả cụm bằng Docker (G5)
├── deploy/                                # cloudflared/config.example.yml, cloudflare-firewall.ps1
├── src/
│   ├── IchiEShop.Entity/                  # Domain Models, AuditableEntity
│   ├── IchiEShop.Application/             # Interfaces, DTOs, BusinessException, ApiResponse
│   ├── IchiEShop.Infrastructure/          # DbContext, Migrations, Repositories, DbInitializer, SQL Seeds
│   ├── IchiEShop.Services/                # Business Services, Manual DTO Mappings
│   ├── BuildingBlocks/                    # ServiceDefaults, SharedKernel, Contracts (sự kiện), Messaging, UserDirectory
│   ├── Gateway/IchiEShop.Gateway/         # API Gateway YARP (:5100)
│   ├── Services/Identity|Catalog|Inventory/  # 3 service tách riêng, mỗi service một CSDL
│   ├── IchiEShop.WebApi/                  # Core service (:5110) — Controllers, Middleware, Serilog, Swagger
│   └── IchiEShop.WebMvc/                  # ASP.NET Core MVC Client (Public Views + Area Admin)
├── test/
│   ├── IchiEShop.Catalog.Test/ · IchiEShop.Identity.Test/ · IchiEShop.Inventory.Test/ · IchiEShop.Gateway.Test/ · IchiEShop.WebMvc.Test/
│   ├── IchiEShop.Testing/                 # Tiện ích test dùng chung (TestTokens, BusWait)
│   └── IchiEShop.Test/                    # Test của Core (Unit Tests & Integration Tests)
│       ├── Services/                      # Unit tests cho Service Layer
│       ├── Integration/                   # End-to-End API integration tests
│       └── TestSupport/                   # TestDbContext, TestUnitOfWork, InMemory Helpers
└── README.md                              # Tài liệu hướng dẫn tổng quan dự án
```

---

## 12. Triển khai, sao lưu & tài liệu khác

| Tài liệu | Nội dung |
|---|---|
| [`docs/doi-chieu-de-cuong.md`](docs/doi-chieu-de-cuong.md) | Từng mã FR/NFR của đề cương ĐATN và báo cáo CNPM ↔ route/màn hình đã làm |
| [`docs/trien-khai.md`](docs/trien-khai.md) | Đưa lên Windows Server + IIS + SQL Server: cấu hình bằng biến môi trường, quyền thư mục/SQL, việc phải làm sau lần chạy đầu, cập nhật phiên bản |
| [`scripts/backup-db.ps1`](scripts/backup-db.ps1), [`scripts/restore-db.ps1`](scripts/restore-db.ps1) | Sao lưu CSDL + ảnh tải lên (kiểm `VERIFYONLY`), khôi phục sang tên mới để thử hoặc đè khi có sự cố |
| [`docs/so-do.md`](docs/so-do.md) | Sơ đồ use case, activity, sequence (saga đặt hàng, đăng nhập), ERD theo service, **sơ đồ triển khai**, **trước/sau khi tách** — dạng Mermaid, khớp code hiện tại |
| [`docs/kien-truc-microservice.md`](docs/kien-truc-microservice.md) | Kiến trúc microservice: vì sao tách, ranh giới service, sự kiện + saga, Docker Compose, kết quả đo nhân bản/chịu lỗi, so sánh trước-sau và các đánh đổi |
| [`docs/kiem-thu-thu-cong.md`](docs/kiem-thu-thu-cong.md) | Kịch bản kiểm thử thủ công theo FR + kết quả chạy |
| `../docs/ban-giao-ui-mvc.md` | Văn bản bàn giao: nhật ký từng PR, rủi ro đã xử lý, bẫy kỹ thuật đã gặp |
