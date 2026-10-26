# Kiến trúc microservice — ichiE Shop

> Đề tài: **"Xây dựng hệ thống bán hàng Toku Figure nhằm tối ưu mở rộng ứng dụng microservice"**.
> Tài liệu này mô tả kiến trúc đích, ranh giới từng service, cách các service nói chuyện với nhau và **trạng thái từng
> giai đoạn tách**. Cập nhật sau mỗi giai đoạn; dùng làm nguồn cho chương Cơ sở lý thuyết / Thiết kế của báo cáo.

## 1. Vì sao tách

Bản đầu tiên là một khối (monolith) theo Clean Architecture: 1 Web API (21 controller) + 1 Web MVC, **dùng chung 1 CSDL**
(23 bảng). Chạy tốt cho một cửa hàng nhỏ nhưng:

- **Không mở rộng riêng được phần chịu tải.** Lượt xem danh mục/sản phẩm nhiều gấp hàng chục lần lượt đặt hàng, nhưng
  muốn thêm sức cho phần xem hàng thì phải nhân cả khối (kèm admin, kho, đơn hàng…).
- **Một lỗi kéo sập cả hệ thống.** Phần kho chậm hay lỗi là cả trang đặt hàng, đăng nhập, xem hàng cùng chịu.
- **Mọi phần dính chặt qua CSDL.** Bảng `Product` được 8 service khác truy vấn thẳng; đổi một cột là phải sửa khắp nơi.

Hướng đã chọn (**hướng B**, 26/10/2026): giữ phần lõi (Core), tách 3 service tiêu biểu có lý do rõ ràng, đặt API Gateway
đứng trước, nối các service bằng sự kiện qua RabbitMQ, đóng gói bằng Docker Compose.

## 2. Kiến trúc đích

```
Trình duyệt → Web MVC :5200 → API Gateway (YARP) :5100 ─┬─ Identity  :5111 → IchiE_Identity
                                                        ├─ Catalog   :5112 → IchiE_Catalog     (chạy nhiều bản)
                                                        ├─ Inventory :5113 → IchiE_Inventory
                                                        └─ Core      :5110 → IchiEShopDb_Code
                    RabbitMQ (MassTransit + Transactional Outbox) nối các service bằng sự kiện
```

| Service | Sở hữu dữ liệu | Lý do tách |
|---|---|---|
| **Identity** | Tài khoản, vai trò, đăng nhập, phát JWT, quên/đặt lại mật khẩu | Ít phụ thuộc nhất; bảo mật cần tách biệt; các service khác chỉ cần **kiểm** token (khóa công khai), không ai khác **phát** được token |
| **Catalog** | Sản phẩm, ảnh, biến thể, danh mục, thương hiệu, series | Phần bị đọc nhiều nhất → **nhân bản riêng** để chịu tải (điểm "tối ưu mở rộng" của đề tài) |
| **Inventory** | Tồn kho, phiếu nhập/điều chỉnh, nhà cung cấp | Nơi duy nhất quyết định còn hàng hay không; giữ hàng cho đơn qua sự kiện (saga) |
| **Core** | Đơn hàng, mã giảm giá, địa chỉ, yêu thích, đánh giá, blog, ký gửi, liên hệ, banner, trang tĩnh, báo cáo | Phần còn lại — tách tiếp dần theo lộ trình khi cần |

**Nguyên tắc:** mỗi service **một CSDL riêng**, không service nào đọc thẳng bảng của service khác. Cần dữ liệu của nhau
thì: (1) gọi API qua mạng nội bộ khi cần câu trả lời ngay, hoặc (2) giữ **bản sao chỉ-đọc** (read model) được cập nhật
bằng sự kiện — ví dụ Core giữ `ProductSnapshots` (tên, giá, ảnh của sản phẩm) để dựng trang yêu thích, dashboard mà không
phải gọi Catalog cho từng dòng.

## 3. API Gateway (giai đoạn 1 — ✅ đã làm)

Project `src/Gateway/IchiEShop.Gateway`, dùng **YARP** (Yet Another Reverse Proxy của Microsoft).

- **Cửa vào duy nhất.** Web MVC (`ApiBaseUrl`) và trình duyệt (ảnh `/uploads`) chỉ biết địa chỉ Gateway. Gateway giữ
  **cổng 5100** — cổng cũ của Web API — nên MVC và các URL ảnh tuyệt đối đã lưu trong CSDL không phải đổi gì. Core API
  chuyển sang cổng **5110** và chỉ cần nghe nội bộ.
- **Bảng route** (`appsettings.json`, mục `Yarp`). `Order` nhỏ được xét trước:

| Đường dẫn | Service | Order |
|---|---|---|
| `/api/products/{id}/reviews/**` | Core (đánh giá thuộc Core dù nằm dưới `/api/products`) | 5 |
| `/api/auth/**`, `/api/users/**` | Identity | 10 |
| `/api/products/**`, `/api/categories/**`, `/api/brands/**`, `/api/series/**`, `/uploads/products/**` | Catalog | 10 |
| `/api/inventory/**`, `/api/suppliers/**` | Inventory | 10 |
| mọi đường dẫn còn lại | Core | 1000 |

  Ở giai đoạn 1 các cluster `identity`, `catalog`, `inventory` **vẫn trỏ về Core** (:5110). Tách service nào thì chỉ đổi
  `Address` của cluster đó — MVC, trình duyệt không biết gì về việc tách. Đây là lợi ích chính của Gateway: thay đổi
  phía sau không lan ra phía trước.
- **Health check riêng** `/health` của Gateway (không chuyển tiếp); Core cũng có `/health` để Gateway/Docker kiểm.
- **Header bảo mật** gắn cả ở phản hồi do chính Gateway tạo (404/502), không nhân đôi với phản hồi của service.
- **Sau Cloudflare** (`ReverseProxy:Mode = Cloudflare`): Gateway sửa IP/giao thức trước khi chuyển tiếp, nên service
  phía sau thấy `https` và IP khách thật.

### Phần dùng chung — `src/BuildingBlocks/IchiEShop.ServiceDefaults`

| Thành phần | Dùng ở | Việc |
|---|---|---|
| `UseIchiESerilog(service, file)` | Gateway, Core | Log console + file, mỗi dòng có tên service và mã tương quan |
| `UseCorrelationId()` + `CorrelationIdHandler` | Gateway, Core, MVC | Mã `X-Correlation-Id` đi theo một yêu cầu qua mọi service (xem dưới) |
| `UseIchiESecurityHeaders()` | Gateway, Core, MVC | `nosniff`, `X-Frame-Options`, `Referrer-Policy` |
| `AddIchiEForwardedHeaders()` + `ReverseProxy` | Gateway, Core, MVC | Chạy sau Cloudflare: chỉ tin IP chuyển tiếp từ dải Cloudflare/localhost |

**Mã tương quan (correlation id).** Khi một trang MVC gọi Gateway rồi Gateway gọi Core, cả ba nơi ghi log cùng một mã.
Tra log theo mã đó là thấy toàn bộ chuỗi xử lý — trong microservice đây là cách tìm lỗi khi một yêu cầu đi qua nhiều
tiến trình. Đã kiểm trên máy dev (26/10/2026): một request vào `/api/products` có cùng mã ở
`logs/gateway-*.log` và `logs/ichie-*.log`; request vào trang `/Products` của MVC mang mã sang Gateway và Core.
Mã do client gửi chỉ được nhận khi đúng dạng (chữ/số/gạch ngang, ≤ 64 ký tự), sai thì tạo mã mới.

## 4. Giao tiếp giữa các service (giai đoạn 3 trở đi — chưa làm)

- **Đồng bộ (HTTP qua mạng nội bộ):** khi cần câu trả lời ngay, ví dụ MVC → Gateway → service.
- **Bất đồng bộ (sự kiện qua RabbitMQ, thư viện MassTransit 8.x):** khi một việc xảy ra ở service này kéo theo việc ở
  service khác. **Transactional Outbox**: sự kiện được ghi vào CSDL cùng giao dịch với dữ liệu, rồi mới gửi đi — không có
  chuyện đơn đã lưu mà sự kiện bị mất (hoặc ngược lại).

### Saga đặt hàng (choreography)

```
Khách đặt hàng ─► Core: tạo đơn Pending + ghi OrderPlaced (outbox, cùng giao dịch)
                    │
                    ▼ RabbitMQ
               Inventory: trừ tồn (khóa lạc quan)
                 ├─ đủ hàng  → StockReserved          → Core: lịch sử "Đã giữ hàng";  Catalog: +SoldCount
                 └─ thiếu    → StockReservationFailed → Core: tự hủy đơn, ghi lý do "Hết hàng"
Hủy đơn ─► Core: OrderCancelled → Inventory trả tồn; Catalog −SoldCount
```

Đánh đổi (ghi vào báo cáo): **nhất quán sau cùng** (eventual consistency). Trong vài trăm mili-giây giữa lúc đặt và lúc
Inventory xử lý, hai người cùng mua món cuối thì một đơn tự hủy — đổi lại, Inventory chết thì khách vẫn đặt được đơn và
đơn được giữ hàng khi Inventory chạy lại.

## 5. Trạng thái các giai đoạn

| Giai đoạn | Nội dung | Trạng thái |
|---|---|---|
| G0 | Phần dùng chung `ServiceDefaults`; Docker Desktop (chủ dự án tự cài) | 🔶 `ServiceDefaults` xong cùng G1; Docker chưa cài |
| G1 | API Gateway YARP + mã tương quan + health check | ✅ 26/10/2026 |
| G2 | Identity service + JWT RSA/JWKS + `UserDirectory` ở Core | ⏳ |
| G3 | Inventory service + RabbitMQ + saga đặt hàng | ⏳ |
| G4 | Catalog service + `ProductSnapshots` ở Core | ⏳ |
| G5 | Docker Compose + demo `--scale catalog=3` + demo chịu lỗi | ⏳ |
| G6 | Tài liệu bảo vệ (sơ đồ, so sánh trước/sau) | làm dần |

## 6. Kiểm thử

- `test/IchiEShop.Gateway.Test` (27 test): Gateway chạy thật với bảng route trong `appsettings.json`, HttpClient chuyển
  tiếp được thay bằng "service giả" trả về tên cluster — kiểm từng đường dẫn đi đúng service (kể cả
  `/api/products/{id}/reviews` về Core, `/api/productsx` không bị nhầm thành Catalog), query giữ nguyên, `/health` do
  Gateway tự trả, mã tương quan được tạo / giữ / thay khi sai dạng, header bảo mật.
- `test/IchiEShop.Test`: toàn bộ test cũ của Core + test `/health` và mã tương quan.
