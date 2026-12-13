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
bằng sự kiện — ví dụ Core giữ `CatalogProducts` (tên, giá, ảnh của sản phẩm) để dựng trang yêu thích, dashboard mà không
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

  Cluster `identity` trỏ tới Identity service (:5111) từ G2, `inventory` tới Inventory service (:5113) từ G3,
  `catalog` tới Catalog service (:5112) từ G4. Mỗi lần tách chỉ đổi `Address` của cluster đó — MVC, trình duyệt không biết gì
  về việc tách. Đây là lợi ích chính của Gateway: thay đổi phía sau không lan ra phía trước. Chạy nhiều bản Catalog thì thêm
  `Destinations` vào cluster `catalog`, YARP tự chia tải (G5).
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
  | `ProductCatalogChanged` | Catalog | Core, Inventory | Thông tin / giá / ảnh chính / biến thể + tồn ban đầu của sản phẩm mới |
  | `CategoryCatalogChanged` | Catalog | Core | Tên / thứ tự danh mục (dashboard tỉ trọng theo nhóm) |
  | `OrderPlaced` / `OrderCancelled` | Core | Inventory | Saga đặt hàng: giữ hàng / trả hàng |
  | `StockReserved` / `StockReservationFailed` | Inventory | Core | Kết quả giữ hàng: ghi lịch sử / đơn tự hủy |
  | `ProductStockChanged` | Inventory | Core, Catalog | Bản sao tồn (hiển thị, lọc, báo cáo) — có số phiên bản |
  | `ProductSalesChanged` | Core | Catalog | Lượt bán +/− theo đơn (đặt / hủy) — Catalog sắp "Bán chạy" |
  | `ProductRatingAdjusted` | Core | Catalog | Đánh giá được duyệt / ẩn → Catalog cập nhật điểm + số đánh giá |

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
- **Cài mới:** Catalog nạp danh mục mẫu xong thì phát `ProductCatalogChanged` cho mọi sản phẩm (kèm tồn ban đầu) và
  `CategoryCatalogChanged` cho mọi danh mục. Thiếu sản phẩm ở kho / ở Core (vd CSDL tạo sau) → Admin gọi
  `POST /api/products/catalog-sync` (Catalog) để phát lại.

Đánh đổi (ghi vào báo cáo): **nhất quán sau cùng** (eventual consistency). Trong vài trăm mili-giây giữa lúc đặt và lúc
Inventory xử lý, hai người cùng mua món cuối thì một đơn tự hủy — đổi lại, Inventory chết thì khách vẫn đặt được đơn và
đơn được giữ hàng khi Inventory chạy lại.

### Gửi thư (dùng chung)

Phần gửi thư nằm ở thư viện dùng chung `BuildingBlocks/IchiEShop.Mail`. Hai service dùng nó:
**Identity** (thư quên mật khẩu) và **Core** (thư đơn hàng). Hệ thống tự chọn cách gửi theo cấu hình:

| Khai báo `Email:Smtp:Host` | Cách gửi | Dùng khi |
|---|---|---|
| Để trống | Ghi thư thành file HTML trong `mail-outbox/`, mở bằng trình duyệt | Chạy máy mình, chấm đồ án |
| Có giá trị | Gửi THẬT qua SMTP (thư viện MailKit) | Chạy thật, hoặc demo với máy chủ thư thử |

Cụm Docker có sẵn **máy chủ thư thử** (Mailpit): nhận thư thật qua SMTP rồi giữ lại cho xem ở
<http://localhost:5080>, không gửi ra internet. Nhờ vậy demo được luồng gửi thư thật mà không cần tài khoản mail thật.
Mật khẩu máy chủ thư (khi dùng máy chủ thật) chỉ đặt ở biến môi trường / user-secrets — xem `trien-khai.md` §4.1b.

**Thư đơn hàng đi qua outbox, không gửi thẳng.** Khi khách đặt hàng hoặc đơn đổi trạng thái, Core ghi sự kiện
`OrderMailRequested` vào outbox **trong cùng giao dịch với đơn**, rồi một consumer của chính Core nhận và gửi thư. Lý do:
máy chủ thư có thể chậm hoặc lỗi — khách không nên phải chờ, và nếu gửi thẳng mà lỗi thì mất luôn thư. Đi qua outbox thì
đơn đã lưu là thư chắc chắn được gửi (gửi bù khi máy chủ thư sống lại). Sự kiện chỉ mang mã đơn và loại thư; nội dung
được đọc lại từ CSDL lúc gửi nên luôn khớp trạng thái mới nhất.

Các thư đơn hàng: *đã nhận đơn* (khi đặt), *đã xác nhận*, *đang giao*, *đã giao thành công*, *đã hủy*. Trạng thái khác
không gửi thư. Khách vãng lai không để email thì bỏ qua, không coi là lỗi.

### Inventory service (giai đoạn 3 — ✅ đã làm)

`src/Services/Inventory/` — Domain / Application / Infrastructure / Api, cổng **5113**, CSDL `IchiE_Inventory`
(`StockProducts`, `StockVariants`, `StockMovements`, `Suppliers`, `StockReservations`, `UserDirectory`, outbox/inbox).
Chuyển từ Core: màn Kho hàng (`/api/inventory/movements|import|adjust`), nhà cung cấp (`/api/suppliers`). Route + JSON giữ
nguyên → MVC không phải sửa (chỉ thêm nhãn loại phiếu mới và khóa ô tồn kho khi sửa sản phẩm). Inventory kiểm phiên trên
bản sao tài khoản của riêng nó — phần bản sao tài khoản đã được tách thành thư viện dùng chung
`BuildingBlocks/IchiEShop.UserDirectory` (Core và Inventory cùng dùng).

### Catalog service (giai đoạn 4 — ✅ đã làm)

`src/Services/Catalog/` — Domain / Application / Infrastructure / Api, cổng **5112**, CSDL `IchiE_Catalog` (`Products`,
`ProductImages`, `ProductVariants`, `Categories`, `Brands`, `Series`, `UserDirectory`, outbox/inbox). Chuyển từ Core:
`/api/products` (lọc, facets, chi tiết, ảnh, biến thể), `/api/categories`, `/api/brands`, `/api/series` và ảnh tải lên
`/uploads/products/**`. Route + JSON giữ nguyên → MVC chỉ đổi một chỗ (hàng cũ, xem dưới).

- **Core giữ bản sao danh mục** `CatalogProducts` / `CatalogVariants` / `CatalogCategories` (`CatalogReplicaService`),
  thay cho việc 7 service của Core đọc thẳng bảng `Products`: đặt hàng (giá, biến thể, kiểm nhanh tồn), yêu thích, đánh
  giá, dashboard, doanh thu / sắp hết hàng, Chợ 2nd (kiểm slug). Đơn, đánh giá, yêu thích chỉ giữ `ProductId`, **không khóa
  ngoại** sang bản sao (sự kiện có thể tới sau). Quy tắc áp sự kiện:
  - sản phẩm mới: lấy hết, kể cả tồn ban đầu, lượt bán, điểm;
  - sản phẩm đã có: cập nhật thông tin / giá / ảnh / biến thể nhưng **giữ** tồn (chỉ `ProductStockChanged` của Inventory đổi,
    theo số phiên bản) và lượt bán / điểm (Core tự cập nhật vì đơn và đánh giá là dữ liệu của Core);
  - sự kiện cũ hơn bản đang có (`ChangedAt`) bị bỏ qua; xóa ở Catalog → bản sao ẩn bằng bộ lọc `IsDeleted`.
- **Lượt bán, điểm đánh giá đi ngược lại:** Core cộng/trừ `SoldCount` trên bản sao trong giao dịch đặt / hủy đơn rồi phát
  `ProductSalesChanged`; duyệt / ẩn đánh giá cập nhật điểm trên bản sao rồi phát `ProductRatingAdjusted`. Catalog áp vào bản
  gốc để lọc "đánh giá ≥ x" và sắp "Bán chạy".
- **Hàng cũ (Chợ 2nd)** là dữ liệu của Core nên chi tiết sản phẩm của Catalog không còn kèm `UsedOptions`. Core có
  endpoint công khai `GET /api/consignment/used-options?slug=`; MVC gọi thêm và ghép vào trang chi tiết / giỏ hàng
  (`ProductDetailLoader`). Core lỗi thì trang sản phẩm vẫn hiện, chỉ thiếu mục hàng cũ.
- **Không cache trong tiến trình:** bộ nhớ đệm `IchiEShop.Caching` (MemoryCache) cũ bị bỏ. Lý do: khi chạy 3 bản Catalog,
  mỗi bản một cache riêng → admin sửa ở bản này, bản kia vẫn trả dữ liệu cũ. Catalog giữ "không trạng thái" (stateless) —
  mọi bản đọc cùng CSDL — nên nhân bản bao nhiêu cũng nhất quán; cần cache thì đặt ở Gateway / Cloudflare (dùng chung).
- **Ảnh sản phẩm:** `LocalFileStorage` của Catalog lưu vào `wwwroot/uploads/products` của Catalog. Chạy nhiều bản thì thư
  mục này phải dùng chung (volume Docker ở G5).
- **Chuyển dữ liệu:** migration `MicroserviceG4_CatalogReplica` của Core bỏ khóa ngoại tới `Products`, tạo + đổ bản sao từ
  bảng cũ; các bảng danh mục cũ được **giữ lại** (EF không quản lý nữa) làm nguồn cho
  `scripts/microservice/migrate-catalog.sql` (chép sang `IchiE_Catalog` giữ nguyên Id, in bảng đối chiếu 3 bên). Máy dev
  27/10/2026: 5 danh mục, 7 thương hiệu, 10 series, 42 sản phẩm, 119 ảnh, 6 biến thể — khớp cả CSDL cũ, Catalog, bản sao.

## 6. Trạng thái các giai đoạn

| Giai đoạn | Nội dung | Trạng thái |
|---|---|---|
| G0 | Phần dùng chung; Docker Desktop (chủ dự án tự cài) | 🔶 `ServiceDefaults`, `SharedKernel`, `Contracts`, `Messaging` xong; Docker chưa cài (27/10/2026) |
| G1 | API Gateway YARP + mã tương quan + health check | ✅ 26/10/2026 |
| G2 | Identity service + JWT RSA/JWKS + `UserDirectory` ở Core | ✅ 27/10/2026 — sự kiện mới kiểm bằng bus trong bộ nhớ (test); chạy RabbitMQ thật khi có Docker |
| G3 | Inventory service + RabbitMQ + saga đặt hàng | ✅ 27/10/2026 — saga kiểm bằng bus trong bộ nhớ trên SQL Server thật; chạy RabbitMQ thật khi có Docker |
| G4 | Catalog service + bản sao danh mục ở Core | ✅ 27/10/2026 — sự kiện kiểm bằng bus trong bộ nhớ; chạy RabbitMQ thật khi có Docker |
| G5 | Docker Compose + demo `--scale catalog=3` + demo chịu lỗi | ✅ 30/10/2026 — đã chạy thật trên Docker Desktop: 8 container khỏe, 3 bản Catalog chia tải 20/20/20, demo chịu lỗi đạt (§8) |
| G6 | Tài liệu bảo vệ (sơ đồ, so sánh trước/sau) | ✅ 30/10/2026 — `so-do.md` vẽ lại theo microservice (saga, JWKS, ERD theo service, triển khai, trước/sau), §9 so sánh + đánh đổi, `doi-chieu-de-cuong.md` cập nhật theo tên đề tài. 12/12 sơ đồ Mermaid đã kiểm vẽ được |

## 7. Kiểm thử

- `test/IchiEShop.Gateway.Test` (28 test): Gateway chạy thật với bảng route trong `appsettings.json`, HttpClient chuyển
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
- `test/IchiEShop.Catalog.Test` (73 test): lọc / sắp / phân trang, facets, ảnh, biến thể, danh mục, thương hiệu, series
  (chuyển từ Core); sự kiện phát ra (sản phẩm, danh mục) và nhận vào (lượt bán, điểm); tích hợp trên SQL Server: CRUD +
  phân quyền, vòng đời ảnh, khởi động CSDL trống tự nạp và phát toàn bộ danh mục.
- `test/IchiEShop.Test` (238 test): test của Core; token do test tự ký (đóng vai Identity). G2: token khóa lạ → 401, bản
  sao tài khoản (sự kiện / token). G3: đặt hàng phát `OrderPlaced` không tự trừ tồn, kho giữ được → lịch sử (một lần dù
  trùng), kho thiếu hàng → đơn tự hủy + hoàn coupon, hủy đơn → `OrderCancelled` một lần, bản sao tồn chỉ áp phiên bản mới,
  tạo/sửa/xóa sản phẩm phát `ProductCatalogChanged` và sửa không đổi tồn (G4: chuyển sang Catalog.Test). G4: bản sao danh
  mục — sản phẩm mới / cập nhật giữ tồn + lượt bán + điểm / bỏ sự kiện cũ / ẩn khi xóa, danh mục thêm-sửa-xóa, đặt hàng
  trên bản sao (sản phẩm mới đặt được ngay, đã xóa thì không), đặt / hủy đơn phát `ProductSalesChanged` ±, hàng cũ theo slug.
- `test/IchiEShop.Testing`: tiện ích dùng chung — `TestTokens` (tự ký JWT), `BusWait` (chờ sự kiện; không dùng
  `harness.Published/Consumed.Any` vì trả false ngay khi bus "nhàn rỗi"). Sự kiện do consumer phát qua outbox không hiện
  trong `harness.Published` → kiểm kết quả qua CSDL.

- G5 (test mới): Gateway chia đều 30 yêu cầu cho 3 bản Catalog (10/10/10, đánh giá vẫn về Core); 3 lời gọi nạp dữ liệu cùng lúc trên
  CSDL trống chỉ nạp một lần (40 sản phẩm); header `X-Instance` chỉ có khi bật cấu hình. Chạy thật trong Docker: §8.1.

## 8. Chạy cả cụm bằng Docker Compose (giai đoạn 5)

```
                      ┌──────────── mạng nội bộ của Compose (tên service = tên máy) ─────────────┐
 Trình duyệt ─:5200─► mvc ──► gateway ─┬─► identity ─┐                                          │
 Trình duyệt ─:5100─────────► (YARP)   ├─► catalog ×3 ┼─► sqlserver (4 CSDL)   rabbitmq ◄─ mọi service
                                       ├─► inventory ─┤        :14333 (SSMS)    :15672 (trang quản lý)
                                       └─► core ──────┘                                          │
                      └──────────────────────────────────────────────────────────────────────────┘
```

Tệp: `Dockerfile` (một file cho mọi tiến trình .NET — Compose truyền `PROJECT` / `APP_DLL`), `docker-compose.yml`,
`.dockerignore`, `scripts/docker/{init-env,demo-scale,demo-fault}.ps1`.

```powershell
powershell -ExecutionPolicy Bypass -File scripts/docker/init-env.ps1   # một lần: sinh .env (mật khẩu sa, RabbitMQ, khóa ký JWT)
docker compose up -d --build                                           # cả cụm: ~3–5 phút lần đầu (tải image, build)
docker compose ps                                                      # đợi mọi service "healthy"
docker compose up -d --scale catalog=3                                 # nhân bản Catalog
powershell -ExecutionPolicy Bypass -File scripts/docker/demo-scale.ps1 -Requests 30
powershell -ExecutionPolicy Bypass -File scripts/docker/demo-fault.ps1
docker compose down            # dừng (giữ dữ liệu)   ·   docker compose down -v   # dừng + xóa sạch dữ liệu
```

- **Bí mật** chỉ nằm trong `.env` (đã `.gitignore`, `.dockerignore`) — Compose báo lỗi rõ nếu thiếu biến. Image không chứa
  bí mật nào; container chạy bằng người dùng thường (không phải root).
- **Chỉ Gateway (5100) và MVC (5200) mở ra máy** (kèm SQL Server 14333 và trang RabbitMQ 15672 để quan sát khi demo);
  Core / Identity / Catalog / Inventory chỉ nằm trong mạng nội bộ → mọi lời gọi từ ngoài bắt buộc qua Gateway.
- **Khởi động theo thứ tự nhờ health check:** sqlserver + rabbitmq khỏe → 4 service (mỗi service tự tạo CSDL riêng và nạp
  mẫu) → gateway → mvc. Mỗi container có `/health` (curl) và `restart: unless-stopped`.
- **Nhân bản Catalog:** service `catalog` không đặt tên container / cổng cố định nên Compose tạo được nhiều bản. Địa chỉ
  `http://catalog:8080/` trong Gateway là TÊN; bật `Gateway:DnsDiscovery` thì `ResilientDnsDestinationResolver` tách tên đó
  thành mọi IP (làm mới 10 giây/lần; tên nào chưa phân giải được thì tạm gọi theo tên và tra lại sau 2 giây, không kéo theo
  service khác — bộ phân giải có sẵn của YARP sẽ giữ địa chỉ cũ 5 phút), chia `RoundRobin`, kiểm chủ động `/health` mỗi
  5 giây để loại bản hỏng. Chính sách `ReadyFirst` (`ReadyFirstDestinationsPolicy`) chỉ chuyển khách tới bản đã qua một lần kiểm:
  DNS của Docker có tên ngay khi container vừa bật, trước khi ứng dụng nghe cổng vài giây. Mỗi phản hồi có `X-Instance` (mã container — chỉ bật khi `App:InstanceHeader=true`) để `demo-scale.ps1` đếm bản nào trả lời.
- **Vì sao nhân bản được an toàn:** Catalog không giữ trạng thái trong tiến trình (bỏ cache ở G4); ảnh tải lên nằm trên volume
  dùng chung `catalog-uploads`; các bản cùng đọc / ghi một CSDL; consumer RabbitMQ của 3 bản là "competing consumers" trên
  cùng hàng đợi (mỗi sự kiện chỉ một bản xử lý); outbox của MassTransit chạy được nhiều bản. Lần đầu cả 3 bản cùng gặp CSDL
  trống: khóa `sp_getapplock` (đặt trên `master`, kết nối không dùng pool) cho đúng một bản tạo CSDL + nạp mẫu. Khóa được nhả
  bằng `sp_releaseapplock`, không trông vào việc đóng kết nối: phiên SQL có thể còn sống sau khi kết nối đã mất.
- **Còn hạn chế khi tắt bớt bản:** Gateway chỉ biết một bản đã tắt ở lần kiểm kế tiếp, nên đang có tải thì vài giây đầu có lỗi 502
  (đo 13/12/2026: khoảng 1,6–2% số yêu cầu trong 30 giây, 3 lần).
- **Demo chịu lỗi (`demo-fault.ps1`):** dừng `inventory` → khách vẫn đặt được đơn (Core không gọi trực tiếp kho; `OrderPlaced`
  nằm chờ ở hàng đợi `inventory-order-placed`, xem trên trang RabbitMQ) → bật lại → kho xử lý bù, đơn có lịch sử "Kho đã
  giữ hàng". Script tạo một đơn thử thật — hủy ở trang Admin sau demo.
- **Môi trường `Development` (http, Swagger bật, tài khoản mẫu) — đây là bản demo trên máy. Triển khai thật: `docs/trien-khai.md`.

### 8.1 Kết quả chạy thật (30/10/2026, Docker Desktop 29.9.2 + WSL 3.0.3)

Cụm lên đủ 8 container (trạng thái *healthy*), mỗi service tự tạo CSDL riêng và nạp dữ liệu mẫu; Gateway định tuyến đúng:
sản phẩm / danh mục → Catalog, đánh giá / hàng cũ / banner → Core, route cần đăng nhập trả 401 (tới được service).

**Chia tải với `--scale catalog=3`** (`demo-scale.ps1`, đếm theo header `X-Instance`):

| Bản Catalog | 30 yêu cầu | 60 yêu cầu | Tỉ lệ |
|---|---|---|---|
| ichie-catalog-1 | 10 | 20 | 33,3% |
| ichie-catalog-2 | 10 | 20 | 33,3% |
| ichie-catalog-3 | 10 | 20 | 33,3% |

**Chịu lỗi** (`demo-fault.ps1`): tắt Inventory → khách vẫn đặt được đơn `ICE261029702081` (trạng thái *Chờ xử lý*, sự kiện
`OrderPlaced` nằm trong hàng đợi) → bật lại Inventory → đơn tự có thêm lịch sử **"Kho đã giữ hàng"** mà không phải đặt lại.

**Ghi chú:** trong lúc một service tắt, Gateway ghi một dòng lỗi `Failed to reload config … Failed to resolve host 'inventory'`
— bộ phân giải DNS không tìm thấy tên của container đã tắt. Gateway vẫn chạy bằng cấu hình đang có và tự nhận lại khi
service lên (đã kiểm: sau demo, mọi route trở lại bình thường). Đây là cảnh báo, không phải hỏng.

**Ba lỗi tìm ra khi chạy thật và đã sửa:**
1. 6 image build song song dùng chung bộ đệm gói NuGet → giẫm chân nhau, build hỏng
   (`Could not find file … /root/.nuget/packages/…`). Sửa: thêm `sharing=locked` cho bộ đệm.
2. **Mọi route trả 502.** Container khởi động qua `sh -c`, mà shell Linux (dash) **loại bỏ biến môi trường có tên chứa dấu
   gạch ngang** — đúng 4 biến địa chỉ `Yarp__Clusters__*__Destinations__*-1__Address`. Gateway không thấy chúng nên dùng
   `localhost:5110/5112/5113` trong `appsettings.json` và tự gọi vào chính container của nó. Sửa: `ENTRYPOINT ["dotnet"]`
   (dạng exec, không qua shell), tên file `.dll` truyền bằng `command` trong `docker-compose.yml`. Kiểm chứng bằng
   `/proc/1/environ`: trước sửa 5 biến `Yarp__*` tới nơi, sau sửa đủ 9.
3. `demo-scale.ps1` đọc header `X-Instance`: PowerShell 5.1 trả về mảng nên khóa đếm sai; đã lấy phần tử đầu.

### 8.2 Rà soát toàn hệ thống (30/10/2026)

Chạy lại cả cụm và đi qua mọi luồng. Kết quả: build 0 lỗi 0 cảnh báo, **407 test xanh**, không gói nào có lỗ hổng; 85 liên
kết và 77 tệp tĩnh của giao diện khách đều trả 200; 27 trang quản trị đều mở được; không trang nào tràn ngang ở 375px.

Các luồng xuyên service được kiểm bằng dữ liệu thật rồi trả lại nguyên trạng:

| Luồng | Kết quả |
|---|---|
| Sửa sản phẩm ở Catalog | Bản sao ở Core cập nhật tên và giá sau khoảng 5 giây |
| Nhập kho ở Inventory | Tồn 27 → 34 khớp ở cả Inventory, Catalog và Core |
| Đặt hàng (saga) | Lịch sử "Đã đặt hàng" → "Kho đã giữ hàng"; tồn 34 → 32 ở cả ba nơi; lượt bán đồng bộ sang Catalog |
| Hủy đơn | Tồn hoàn về 34, lượt bán về 0 ở cả hai nơi |
| Hàng đợi | Outbox của cả 4 CSDL đều rỗng — không sự kiện nào kẹt |

**Lỗi tìm ra và đã sửa — service chết khi khởi động lại cụm.** SQL Server trả lời được trên `master` (health check báo
"khỏe") **trước khi** các CSDL người dùng khôi phục xong. EF mở thử CSDL của service không được nên tưởng chưa có và phát
lệnh `CREATE DATABASE`; tới lúc lệnh chạy thì CSDL đã online → lỗi 1801 *"Database ... already exists"* và service
**chết**. Cả 4 service đều chết một lần (Docker tự chạy lại nên lần hai mới lên; trên IIS sẽ nằm im). Sửa bằng
`DatabaseStartup.MigrateWithRetryAsync` ở `BuildingBlocks/IchiEShop.Messaging`: thử lại khi gặp mã lỗi "CSDL chưa sẵn sàng"
(1801, 4060, 18401, hết giờ…), chờ tăng dần tối đa 10 giây, tối đa 12 lần. Kiểm chứng: khởi động lại cả cụm, số lần
container phải chạy lại **1 → 0** và không còn dòng lỗi nào. Thêm 9 test cho phần này.

## 9. Trước và sau khi tách — so sánh, đánh đổi

Sơ đồ hai bên cạnh nhau: `so-do.md` §9. Sơ đồ triển khai: `so-do.md` §8.

### 9.1 Bảng so sánh

| Tiêu chí | Trước (một khối) | Sau (microservice) |
|---|---|---|
| Số tiến trình chạy | 2 (Web API, Web MVC) | 6 (Gateway, Identity, Catalog, Inventory, Core, MVC) |
| Cơ sở dữ liệu | 1 (`IchiEShopDb`, 23 bảng) | 4, mỗi service một CSDL riêng |
| Mở rộng phần đọc nhiều | Phải nhân cả khối | `--scale catalog=3`, đo được chia đều 20/20/20 (§8.1) |
| Kho lỗi / tắt | Không đặt được hàng | Vẫn đặt được, kho xử lý bù khi chạy lại (§8.1) |
| Đổi một cột của `Products` | Phải sửa 8 chỗ dùng chung CSDL | Chỉ sửa trong Catalog; nơi khác nhận bản sao qua sự kiện |
| Ai phát được token đăng nhập | Bất kỳ phần nào giữ khóa đối xứng | Chỉ Identity (khóa riêng RSA); nơi khác chỉ kiểm bằng khóa công khai |
| Đặt hàng | 1 giao dịch duy nhất, trừ tồn tại chỗ | Saga qua sự kiện: tạo đơn → kho giữ hàng → báo lại |
| Triển khai một thay đổi nhỏ | Dừng và cập nhật cả khối | Chỉ dựng lại service liên quan |
| Số test tự động | 320 (một bộ) | 398, chia theo service (Core 238, Catalog 73, Identity 33, Gateway 28, Inventory 26) |
| Thứ phải vận hành thêm | SQL Server | + RabbitMQ, + Gateway, + 3 tiến trình, + Docker |

### 9.2 Những thứ phải trả giá

| Đánh đổi | Biểu hiện trong dự án này | Cách đã xử lý |
|---|---|---|
| **Nhất quán sau cùng** | Hai người cùng mua món cuối: cả hai đều đặt được, vài trăm mili-giây sau một đơn tự hủy | Kho là nơi quyết định cuối cùng nên **không bán quá tồn**; đơn tự hủy ghi rõ lý do cho khách |
| Dữ liệu trùng (bản sao) | Tên sản phẩm nằm ở Catalog, Core, Inventory | Bản sao **chỉ-đọc**, chỉ sửa qua sự kiện; sự kiện cũ đến trễ bị bỏ theo `ChangedAt` / số phiên bản |
| Khóa tài khoản chậm hơn | Phiên cũ bị đẩy ra chậm hơn monolith đúng bằng thời gian truyền sự kiện | Chấp nhận (dưới một giây); vẫn giữ được yêu cầu R6/R13 |
| Vận hành phức tạp hơn | Phải chạy 6 tiến trình + RabbitMQ thay vì 2 | `docker compose up -d` một lệnh; health check và tự khởi động lại |
| Khó lần theo lỗi | Một yêu cầu đi qua nhiều tiến trình | `X-Correlation-Id` xuyên suốt, cùng một mã trong log của mọi service |
| Mất sự kiện khi lỗi nửa chừng | Đơn đã lưu nhưng sự kiện chưa gửi | **Transactional Outbox**: ghi sự kiện cùng giao dịch với dữ liệu, gửi sau khi commit |
| Xử lý lặp | RabbitMQ có thể giao một thông điệp nhiều lần | Inbox của MassTransit + khóa lạc quan (RowVersion) + bảng `StockReservations` mỗi đơn một lần |

### 9.3 Những gì KHÔNG đổi

Giao diện và nghiệp vụ giữ nguyên với người dùng: đường dẫn API, hình dạng JSON (`ApiResponse<T>`), mọi trang của khách
và admin, và 13/13 chức năng theo báo cáo CNPM. Web MVC chỉ đổi hai chỗ nhỏ: địa chỉ gọi API trỏ về Gateway, và trang chi
tiết sản phẩm gọi thêm một lời gọi để lấy hàng cũ (Chợ 2nd) vì phần này ở lại Core. Ô "tồn kho" trong form sản phẩm của
admin chuyển thành chỉ dùng khi tạo mới — đây là thay đổi giao diện duy nhất, và là chủ ý: tồn kho chỉ có một nơi quyết
định.

### 9.4 Nếu làm tiếp

- Tách nốt **Ordering** (đơn hàng) và **Review** khỏi Core; Core còn lại nội dung (blog, trang tĩnh, banner).
- **Gộp log tập trung** (Seq / ELK) thay vì đọc file log từng service.
- **Theo dõi phân tán** (OpenTelemetry) để xem một yêu cầu đi qua các service hết bao lâu ở đâu.
- Chạy nhiều máy thật: thay Docker Compose bằng Kubernetes, bộ nhớ đệm dùng chung (Redis), lưu ảnh ở nơi dùng chung (S3/Blob).
- Giới hạn tần suất ở Gateway theo IP thật (quyết định R42, đang chờ chủ dự án).
