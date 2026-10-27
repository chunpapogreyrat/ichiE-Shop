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

  Cluster `identity` trỏ tới Identity service (:5111) từ G2, `inventory` tới Inventory service (:5113) từ G3;
  `catalog` **vẫn trỏ về Core** (:5110) cho tới G4. Tách service nào thì chỉ đổi `Address` của cluster đó — MVC, trình duyệt không biết gì về việc tách. Đây là lợi
  ích chính của Gateway: thay đổi phía sau không lan ra phía trước.
- **Health check:** mỗi tiến trình có `/health` (còn sống — Gateway/Docker dùng để quyết định khởi động lại) và
  `/health/ready` (đủ phụ thuộc, vd RabbitMQ). RabbitMQ tắt thì `/health/ready` 503 nhưng `/health` vẫn 200: service
  vẫn phục vụ, sự kiện nằm chờ trong outbox — không được coi là chết.
- **Header bảo mật** gắn cả ở phản hồi do chính Gateway tạo (404/502), không nhân đôi với phản hồi của service.
- **Sau Cloudflare** (`ReverseProxy:Mode = Cloudflare`): Gateway sửa IP/giao thức trước khi chuyển tiếp, nên service
  phía sau thấy `https` và IP khách thật.

### Phần dùng chung — `src/BuildingBlocks/IchiEShop.ServiceDefaults`

| Thành phần | Dùng ở | Việc |
|---|---|---|
| `UseIchiESerilog(service, file)` | Gateway, Core, Identity | Log console + file, mỗi dòng có tên service và mã tương quan |
| `AddIchiEApiControllers()` + `GlobalExceptionMiddleware` | Core, Identity | Phong bì `ApiResponse` (SharedKernel), lỗi nghiệp vụ → 400, xung đột → 409 |
| `AddIchiEJwtAuthentication()` | Core, Identity | Kiểm JWT RS256 bằng khóa công khai (JWKS của Identity hoặc `Jwt:PublicKey`) |
| `MapIchiEHealthChecks()` | Gateway, Core, Identity | `/health` (sống) + `/health/ready` (đủ phụ thuộc) |
| `UseCorrelationId()` + `CorrelationIdHandler` | Gateway, Core, MVC | Mã `X-Correlation-Id` đi theo một yêu cầu qua mọi service (xem dưới) |
| `UseIchiESecurityHeaders()` | Gateway, Core, MVC | `nosniff`, `X-Frame-Options`, `Referrer-Policy` |
| `AddIchiEForwardedHeaders()` + `ReverseProxy` | Gateway, Core, MVC | Chạy sau Cloudflare: chỉ tin IP chuyển tiếp từ dải Cloudflare/localhost |

**Mã tương quan (correlation id).** Khi một trang MVC gọi Gateway rồi Gateway gọi Core, cả ba nơi ghi log cùng một mã.
Tra log theo mã đó là thấy toàn bộ chuỗi xử lý — trong microservice đây là cách tìm lỗi khi một yêu cầu đi qua nhiều
tiến trình. Đã kiểm trên máy dev (26/10/2026): một request vào `/api/products` có cùng mã ở
`logs/gateway-*.log` và `logs/ichie-*.log`; request vào trang `/Products` của MVC mang mã sang Gateway và Core.
Mã do client gửi chỉ được nhận khi đúng dạng (chữ/số/gạch ngang, ≤ 64 ký tự), sai thì tạo mã mới.

## 4. Identity service (giai đoạn 2 — ✅ đã làm)

`src/Services/Identity/` — 4 project theo Clean Architecture: `Domain` (AppUser, vai trò, trạng thái), `Application`
(DTO, giao diện, quên/đặt lại mật khẩu), `Infrastructure` (CSDL `IchiE_Identity`, khóa ký, phát token, outbox, mail giả
lập), `Api` (controller, Program). Cổng 5111, chỉ nghe nội bộ; Gateway chuyển `/api/auth/**`, `/api/users/**` tới đây.
Route và định dạng JSON giữ nguyên như Web API cũ nên Web MVC **không phải sửa gì**.

### 4.1 Token: chỉ Identity ký được (RS256 + JWKS)

```
Identity ── ký bằng KHÓA RIÊNG RSA (Jwt:SigningKey, chỉ Identity có) ──► JWT { sub, role, sstamp, iat, … }
   │
   └─ công bố KHÓA CÔNG KHAI: /.well-known/openid-configuration → /.well-known/jwks.json
                                         ▲
Core (và Catalog/Inventory sau này) ─────┘ tải, lưu đệm, tự tải lại khi Identity đổi khóa (kid lạ)
```

Trước G2 mọi phần dùng chung một khóa đối xứng (HS256): ai có khóa để kiểm token thì cũng tự phát được token. Giờ service
khác chỉ có khóa công khai — kiểm được chữ ký nhưng **không giả được token**. Thiếu/sai/yếu (< 2048 bit) khóa riêng →
Identity từ chối khởi động; thiếu nguồn khóa công khai → Core từ chối khởi động.

### 4.2 Core giữ bản sao tài khoản (`UserDirectory`) — cập nhật bằng sự kiện

Mỗi khi tài khoản được tạo/sửa (đăng ký, sửa hồ sơ, đổi/đặt lại mật khẩu, admin đổi vai trò/khóa), Identity ghi sự kiện
`UserAccountChanged` (mang **toàn bộ** trạng thái: tên, email, vai trò, trạng thái, dấu bảo mật…) vào bảng outbox **cùng
giao dịch** với thay đổi; MassTransit đẩy lên RabbitMQ sau khi commit. Core nhận ở hàng đợi `core-user-account-changed`
(inbox chống xử lý lặp) và cập nhật bảng `UserDirectory` của mình. Core dùng bản sao này để kiểm phiên, ghi tên người
đánh giá, đếm khách trên dashboard — không bao giờ đọc CSDL của Identity.

Hai bảo đảm của bản sao:
- **Sự kiện cũ đến trễ / giao lặp bị bỏ qua** (so `ChangedAt`).
- **Không phụ thuộc thời điểm sự kiện tới:** tài khoản vừa đăng ký gọi Core ngay (sự kiện chưa tới) → Core thêm bản sao
  từ token (token đã được Identity ký nên đáng tin). Kiểm phiên (C3 — R6, R13) phân biệt token cũ bị thu hồi với token mới
  mà bản sao chưa biết bằng thời điểm: token phát **sau** lần đổi dấu bảo mật cuối Core biết → nhận và cập nhật; phát
  **trước** → từ chối. Khóa tài khoản: trạng thái `Locked` tới qua sự kiện → mọi token bị từ chối.

Đánh đổi: giữa lúc admin khóa/đổi mật khẩu ở Identity và lúc Core nhận sự kiện (thường vài trăm mili-giây; lâu hơn nếu
RabbitMQ đang tắt) token cũ vẫn dùng được ở Core. Ở chính Identity, thu hồi có hiệu lực ngay.

### 4.3 Chuyển dữ liệu

- Core: migration `MicroserviceG2_UserDirectory` bỏ khóa ngoại tới bảng tài khoản (đơn, địa chỉ, yêu thích, đánh giá,
  liên hệ chỉ giữ `UserId`), tạo `UserDirectory` + bảng outbox/inbox, chép tài khoản sẵn có vào bản sao. Bảng
  `AspNet*` cũ **không bị xóa** (nguồn để chép sang Identity; xóa sau khi đã đối chiếu).
- Identity: `scripts/microservice/migrate-identity.sql` chép tài khoản (giữ Id, mật khẩu, dấu bảo mật, trạng thái) và
  in bảng đối chiếu. Đã chạy trên máy dev 27/10/2026: 2/2 tài khoản, 2/2 vai trò, 0 lệch mật khẩu/trạng thái.

## 5. Giao tiếp giữa các service

- **Đồng bộ (HTTP qua mạng nội bộ):** khi cần câu trả lời ngay, ví dụ MVC → Gateway → service.
- **Bất đồng bộ (sự kiện qua RabbitMQ, thư viện MassTransit 8.5 — bản 8 giấy phép Apache-2.0, từ bản 9 là thương mại):**
  khi một việc xảy ra ở service này kéo theo việc ở service khác. Đang dùng:

  | Sự kiện | Phát | Nhận | Ý nghĩa |
  |---|---|---|---|
  | `UserAccountChanged` | Identity | Core, Inventory | Bản sao tài khoản (kiểm phiên) — §4.2 |
  | `ProductCatalogChanged` | Core (G4: Catalog) | Inventory | Tên/SKU/nhà cung cấp/biến thể + tồn ban đầu của sản phẩm mới |
  | `OrderPlaced` / `OrderCancelled` | Core | Inventory | Saga đặt hàng: giữ hàng / trả hàng |
  | `StockReserved` / `StockReservationFailed` | Inventory | Core | Kết quả giữ hàng: ghi lịch sử / đơn tự hủy |
  | `ProductStockChanged` | Inventory | Core | Bản sao tồn (hiển thị, lọc, báo cáo) — có số phiên bản |

  Cấu hình chung ở `BuildingBlocks/IchiEShop.Messaging`; hợp đồng sự kiện ở `BuildingBlocks/IchiEShop.Contracts`
  (chỉ thêm trường, không đổi/xóa). **Transactional Outbox**: sự kiện được ghi vào CSDL cùng giao dịch với dữ liệu, rồi mới gửi đi — không có
  chuyện đơn đã lưu mà sự kiện bị mất (hoặc ngược lại).

### Saga đặt hàng (choreography — giai đoạn 3 ✅)

```
Khách đặt hàng ─► Core: kiểm nhanh trên bản sao tồn → tạo đơn Pending + ghi OrderPlaced (outbox, CÙNG giao dịch)
                    │
                    ▼ RabbitMQ (hàng đợi inventory-order-placed)
               Inventory: đủ hàng cho MỌI dòng? (khóa lạc quan RowVersion, thử lại khi xung đột)
                 ├─ đủ   → trừ tồn + phiếu "Giữ hàng cho đơn" → StockReserved          → Core: lịch sử "Kho đã giữ hàng"
                 │                                           → ProductStockChanged    → Core: cập nhật bản sao tồn
                 └─ thiếu → không trừ gì                     → StockReservationFailed → Core: tự hủy đơn, ghi lý do,
                                                                                         hoàn coupon / lượt bán / món 2nd
Hủy đơn (khách/admin) ─► Core: OrderCancelled → Inventory trả đúng phần đã giữ (phiếu "Trả hàng") → ProductStockChanged
```

- **Mỗi đơn xử lý đúng một lần** ở kho: bảng `StockReservations` (Reserved / Failed / Released / Cancelled); inbox của
  MassTransit chặn thông điệp giao lặp. `OrderCancelled` đến trước `OrderPlaced` (lệch thứ tự) → kho ghi dấu "đã hủy" và
  không giữ hàng khi `OrderPlaced` tới sau.
- **Không bán quá tồn:** đã kiểm bằng test 6 đơn cùng lúc tranh món cuối (tồn 1) trên SQL Server thật → đúng 1 đơn giữ
  được, 5 đơn tự hủy, tồn về 0. Lúc đầu test này lộ lỗi: outbox của MassTransit mặc định giao dịch `RepeatableRead` →
  các consumer khóa chết lẫn nhau (deadlock) mãi; chuyển sang `ReadCommitted` + RowVersion thì một bên ghi được, các bên
  kia gặp xung đột, thử lại, thấy hết hàng.
- **Hàng 2nd (ký gửi)** không qua kho — vẫn chuyển "Sold" trong giao dịch của Core.
- **Tồn chỉ có một nơi quyết định:** sửa sản phẩm / biến thể ở Core không đổi tồn nữa (ô tồn kho chỉ dùng khi TẠO — thành
  phiếu "Tồn ban đầu" ở kho); nhập / điều chỉnh qua màn Kho hàng (Inventory). Core giữ `Products.StockQuantity` làm bản
  sao, cập nhật bằng `ProductStockChanged` (bỏ qua phiên bản cũ).
- **Cài mới:** Core nạp danh mục mẫu xong thì phát `ProductCatalogChanged` cho mọi sản phẩm (kèm tồn ban đầu). Thiếu sản phẩm
  ở kho (vd CSDL kho tạo sau) → Admin gọi `POST /api/products/catalog-sync` để phát lại.

Đánh đổi (ghi vào báo cáo): **nhất quán sau cùng** (eventual consistency). Trong vài trăm mili-giây giữa lúc đặt và lúc
Inventory xử lý, hai người cùng mua món cuối thì một đơn tự hủy — đổi lại, Inventory chết thì khách vẫn đặt được đơn và
đơn được giữ hàng khi Inventory chạy lại.

### Inventory service (giai đoạn 3 — ✅ đã làm)

`src/Services/Inventory/` — Domain / Application / Infrastructure / Api, cổng **5113**, CSDL `IchiE_Inventory`
(`StockProducts`, `StockVariants`, `StockMovements`, `Suppliers`, `StockReservations`, `UserDirectory`, outbox/inbox).
Chuyển từ Core: màn Kho hàng (`/api/inventory/movements|import|adjust`), nhà cung cấp (`/api/suppliers`). Route + JSON giữ
nguyên → MVC không phải sửa (chỉ thêm nhãn loại phiếu mới và khóa ô tồn kho khi sửa sản phẩm). Inventory kiểm phiên trên
bản sao tài khoản của riêng nó — phần bản sao tài khoản đã được tách thành thư viện dùng chung
`BuildingBlocks/IchiEShop.UserDirectory` (Core và Inventory cùng dùng).

## 6. Trạng thái các giai đoạn

| Giai đoạn | Nội dung | Trạng thái |
|---|---|---|
| G0 | Phần dùng chung; Docker Desktop (chủ dự án tự cài) | 🔶 `ServiceDefaults`, `SharedKernel`, `Contracts`, `Messaging` xong; Docker chưa cài (27/10/2026) |
| G1 | API Gateway YARP + mã tương quan + health check | ✅ 26/10/2026 |
| G2 | Identity service + JWT RSA/JWKS + `UserDirectory` ở Core | ✅ 27/10/2026 — sự kiện mới kiểm bằng bus trong bộ nhớ (test); chạy RabbitMQ thật khi có Docker |
| G3 | Inventory service + RabbitMQ + saga đặt hàng | ✅ 27/10/2026 — saga kiểm bằng bus trong bộ nhớ trên SQL Server thật; chạy RabbitMQ thật khi có Docker |
| G4 | Catalog service + `ProductSnapshots` ở Core | ⏳ |
| G5 | Docker Compose + demo `--scale catalog=3` + demo chịu lỗi | ⏳ |
| G6 | Tài liệu bảo vệ (sơ đồ, so sánh trước/sau) | làm dần |

## 7. Kiểm thử

- `test/IchiEShop.Gateway.Test` (27 test): Gateway chạy thật với bảng route trong `appsettings.json`, HttpClient chuyển
  tiếp được thay bằng "service giả" trả về tên cluster — kiểm từng đường dẫn đi đúng service (kể cả
  `/api/products/{id}/reviews` về Core, `/api/productsx` không bị nhầm thành Catalog), query giữ nguyên, `/health` do
  Gateway tự trả, mã tương quan được tạo / giữ / thay khi sai dạng, header bảo mật.
- `test/IchiEShop.Identity.Test` (33 test): API Identity chạy thật trên SQL Server, RabbitMQ thay bằng bus trong bộ nhớ
  của MassTransit (vẫn đi qua outbox thật) — đăng ký/đăng nhập, quản lý tài khoản, thu hồi phiên, quên/đặt lại mật khẩu
  (chuyển từ Core), token kiểm được bằng JWKS công khai còn token ký khóa khác thì không, mỗi thay đổi tài khoản có sự kiện
  đúng nội dung, khóa riêng thiếu/sai/yếu → không khởi động.
- `test/IchiEShop.Inventory.Test` (26 test): nhập/điều chỉnh/lịch sử, nhà cung cấp (chuyển từ Core), giữ hàng cả đơn hoặc
  không gì, trả hàng đúng một lần, sự kiện lệch thứ tự, đồng bộ danh mục (tồn ban đầu chỉ cho sản phẩm mới); tích hợp trên
  SQL Server: 6 đơn tranh món cuối → đúng 1 giữ được, tài khoản bị khóa qua sự kiện → 401.
- `test/IchiEShop.Test` (297 test): test của Core; token do test tự ký (đóng vai Identity). G2: token khóa lạ → 401, bản
  sao tài khoản (sự kiện / token). G3: đặt hàng phát `OrderPlaced` không tự trừ tồn, kho giữ được → lịch sử (một lần dù
  trùng), kho thiếu hàng → đơn tự hủy + hoàn coupon, hủy đơn → `OrderCancelled` một lần, bản sao tồn chỉ áp phiên bản mới,
  tạo/sửa/xóa sản phẩm phát `ProductCatalogChanged` và sửa không đổi tồn.
- `test/IchiEShop.Testing`: tiện ích dùng chung — `TestTokens` (tự ký JWT), `BusWait` (chờ sự kiện; không dùng
  `harness.Published/Consumed.Any` vì trả false ngay khi bus "nhàn rỗi"). Sự kiện do consumer phát qua outbox không hiện
  trong `harness.Published` → kiểm kết quả qua CSDL.
