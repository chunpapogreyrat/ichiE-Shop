# Hướng dẫn triển khai & sao lưu — ichiE Shop

> Sprint D4. Tài liệu cho người đưa hệ thống lên một máy chủ Windows (IIS + SQL Server) và vận hành sao lưu/khôi phục.
> Chạy trên máy dev thì xem `README.md` §6 — tài liệu này chỉ nói phần **khác** khi triển khai thật.

---

## 1. Mô hình triển khai

```
 Trình duyệt ──HTTPS──► ichiE Web MVC (site 1, vd https://ichie.vn)
     │                        │ HTTP nội bộ (ApiClient, server-to-server)
     │                        ▼
     └──HTTPS (ảnh /uploads)─► API Gateway (site 2, vd https://api.ichie.vn) ──HTTP nội bộ──► Core API (site 3,
                                                                       chỉ localhost:5110) ──► SQL Server
```

- **Các ứng dụng**: Web MVC (giao diện khách + Admin), API Gateway (YARP — cửa vào duy nhất của các service), Core
  API (nghiệp vụ) và 3 service Identity / Catalog / Inventory (mỗi service một CSDL). MVC **không** chạm DB và **không** gọi thẳng service nào: mọi lời gọi đi qua Gateway. Lộ trình tách
  tiếp Identity / Catalog / Inventory thành service riêng: `docs/kien-truc-microservice.md`.
- **Trình duyệt có gọi thẳng Gateway ở một chỗ**: tải ảnh người dùng tải lên (`/uploads/...` — ảnh sản phẩm, banner,
  bài viết, ký gửi). Vì vậy Gateway phải có **địa chỉ công khai**; Core API chỉ cần nghe `localhost`.
  `App:SelfUrl` của Core API là địa chỉ công khai **của Gateway** (URL ảnh lưu trong CSDL dùng địa chỉ này).
- Một máy chủ duy nhất. Muốn chạy nhiều máy (web farm) thì phải làm thêm, xem §8.
- **Docker Compose** (`docker-compose.yml`, giai đoạn G5) là bản chạy thử cả cụm trên một máy (môi trường Development, http) —
  dùng để demo nhân bản / chịu lỗi, không thay cho hướng dẫn triển khai IIS ở tài liệu này. Xem `docs/kien-truc-microservice.md` §8.

## 2. Chuẩn bị máy chủ

| Thành phần | Phiên bản | Ghi chú |
|---|---|---|
| Windows Server + IIS | 2019/2022 | Bật vai trò Web Server (IIS) |
| ASP.NET Core Hosting Bundle | **.NET 10** | Cài **sau** IIS, rồi chạy `iisreset` |
| SQL Server | 2019 / 2022 (Express được) | Collation mặc định; DB tự tạo khi API chạy lần đầu |
| sqlcmd | bất kỳ | Cho script sao lưu (`SQL Server Command Line Utilities`) |

## 3. Đóng gói (publish)

Trên máy build (cần .NET 10 SDK), từ thư mục `ichiE_Shop_API`:

```bash
dotnet test IchiEShop.slnx
dotnet publish src/IchiEShop.WebApi -c Release -o publish/api
dotnet publish src/Services/Identity/IchiEShop.Identity.Api -c Release -o publish/identity
dotnet publish src/Services/Catalog/IchiEShop.Catalog.Api -c Release -o publish/catalog
dotnet publish src/Services/Inventory/IchiEShop.Inventory.Api -c Release -o publish/inventory
dotnet publish src/Gateway/IchiEShop.Gateway -c Release -o publish/gateway
dotnet publish src/IchiEShop.WebMvc -c Release -o publish/mvc
```

Chép `publish/api` → `D:\sites\ichie-api`, `publish/identity` → `D:\sites\ichie-identity`, `publish/catalog` → `D:\sites\ichie-catalog`, `publish/inventory` → `D:\sites\ichie-inventory`, `publish/gateway` → `D:\sites\ichie-gateway`, `publish/mvc` →
`D:\sites\ichie-mvc` trên máy chủ.

> Không chép `appsettings.Development.json`, `mail-outbox/`, `logs/`, `wwwroot/uploads/` từ máy dev.

## 4. Cấu hình

Đặt bằng **biến môi trường** (dấu `:` đổi thành `__`), không sửa `appsettings.json` trong gói — vừa tránh lộ bí mật,
vừa không bị ghi đè khi cập nhật phiên bản.

### 4.1. Web API

| Khóa | Bắt buộc | Ví dụ | Ý nghĩa |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | ✅ | `Production` | Tắt Swagger, bật HSTS, ẩn chi tiết lỗi |
| `ConnectionStrings__IchiEShopDb` | ✅ | `Server=.;Database=IchiEShopDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True` | Chuỗi kết nối SQL |
| `Jwt__MetadataAddress` | ✅ | `http://localhost:5111/.well-known/openid-configuration` | Nơi lấy khóa CÔNG KHAI của Identity để kiểm JWT (Core không giữ khóa ký). Thiếu → từ chối khởi động |
| `RabbitMq__Host` / `__Username` / `__Password` | ✅ | `localhost` | Nhận sự kiện tài khoản từ Identity (bản sao `UserDirectory`) |
| `App__SelfUrl` | ✅ | `https://api.ichie.vn` | Địa chỉ công khai **của Gateway** — dựng URL tuyệt đối cho ảnh tải lên |
| `Cors__AllowedOrigins__0` | nên | `https://ichie.vn` | Nguồn được phép gọi API từ trình duyệt |
| `Email__Smtp__Host` và các khóa `Email__*` | để gửi thư đơn hàng | `smtp.gmail.com` | Giống Identity (§4.1b) — Core gửi thư xác nhận đơn và thư báo đổi trạng thái. Để trống thì ghi thư ra file |
| `Jwt__ExpireMinutes` | không | `120` | Thời hạn phiên đăng nhập (cookie MVC hết hạn cùng lúc) |

### 4.1b. Identity service

| Khóa | Bắt buộc | Ví dụ | Ý nghĩa |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | ✅ | `Production` | |
| `ConnectionStrings__IdentityDb` | ✅ | `Server=.;Database=IchiE_Identity;Trusted_Connection=True;TrustServerCertificate=True` | CSDL riêng của Identity |
| `Jwt__SigningKey` | ✅ | khóa riêng RSA (base64 PKCS#8) | Tạo: `dotnet IchiEShop.Identity.Api.dll --generate-signing-key`. Thiếu / sai / < 2048 bit → **từ chối khởi động**. Đổi khóa = mọi người đăng nhập lại |
| `App__PublicUrl` | không | `https://ichie.vn` | Không còn dùng từ khi thư "quên mật khẩu" gửi mã OTP 6 số thay cho liên kết (PR #53) — để nguyên cũng không sao |
| `RabbitMq__Host` / `__Username` / `__Password` | ✅ | `localhost` | Phát sự kiện tài khoản (qua outbox — RabbitMQ tắt thì gửi bù sau) |
| `Email__OutboxPath` | không | `D:\ichie-data\mail-outbox` | Thư mục ghi thư khi CHƯA khai báo máy chủ SMTP |
| `Email__From` | nên | `ichiE Shop <no-reply@ichie.vn>` | Người gửi hiện trên thư |
| `Email__Smtp__Host` | để gửi thư thật | `smtp.gmail.com` | **Để trống = không gửi thật**, chỉ ghi thư ra file |
| `Email__Smtp__Port` | không | `587` | 587 (STARTTLS) hoặc 465 (SSL) |
| `Email__Smtp__User` | nếu máy chủ yêu cầu | `shop@ichie.vn` | Tài khoản đăng nhập máy chủ thư |
| `Email__Smtp__Password` | nếu máy chủ yêu cầu | — | **Mật khẩu — chỉ đặt bằng biến môi trường / user-secrets, KHÔNG ghi vào appsettings** |
| `Email__Smtp__Security` | không | `Auto` | `Auto` (mặc định), `None`, `StartTls`, `SslOnConnect` |

**Gửi thư thật — cách làm:**

1. Chuẩn bị một hộp thư để gửi. Với Gmail phải bật xác minh 2 bước rồi tạo **mật khẩu ứng dụng** (App password) —
   mật khẩu đăng nhập thường không dùng được cho SMTP.
2. Đặt cấu hình (ví dụ Gmail):
   ```
   Email__Smtp__Host=smtp.gmail.com
   Email__Smtp__Port=587
   Email__Smtp__User=tên-hộp-thư@gmail.com
   Email__From=ichiE Shop <tên-hộp-thư@gmail.com>
   ```
3. Mật khẩu đặt riêng, **không vào git**:
   - Máy mình: `dotnet user-secrets set "Email:Smtp:Password" "<mật khẩu ứng dụng>"` (chạy trong thư mục `IchiEShop.Identity.Api`)
   - Máy chủ: biến môi trường `Email__Smtp__Password`
4. Khởi động lại Identity service. Thư gửi xong được ghi vào nhật ký: *"Đã gửi thư tới … qua …"*.

**Chạy bằng Docker Compose:** mặc định Identity và Core gửi vào **Mailpit** (`mailserver:1025`) — thư thử, chỉ xem ở
<http://localhost:5080>, **không tới hộp thư thật** (nhật ký vẫn ghi "Đã gửi thư … qua mailserver:1025"). Chuyển sang Gmail:

1. Tạo mật khẩu ứng dụng Gmail như bước 1 ở trên.
2. Chạy `powershell -ExecutionPolicy Bypass -File scripts/docker/set-gmail-smtp.ps1` — script hỏi địa chỉ Gmail, mật khẩu
   ứng dụng (gõ ẩn) và tên người gửi, rồi ghi `SMTP_HOST`, `SMTP_PORT`, `SMTP_SECURITY`, `SMTP_USER`, `SMTP_PASSWORD`,
   `SMTP_FROM` vào `.env` (đã `.gitignore`). Có thể tự thêm các dòng đó vào `.env` thay cho script.
3. `docker compose up -d identity core` (không cần build lại). Kiểm: `docker compose exec identity printenv | findstr Email__Smtp__Host`
   phải ra `smtp.gmail.com`.
4. Quay lại Mailpit: `set-gmail-smtp.ps1 -Off` rồi lại `docker compose up -d identity core`.

Gmail chỉ cho gửi dưới tên chính tài khoản đó (`SMTP_FROM` phải là địa chỉ đăng nhập hoặc bí danh đã xác minh); thư đầu
tiên có thể vào mục **Spam** — bấm "Báo cáo không phải thư rác" một lần thì các thư sau dễ vào hộp chính hơn.

**Giao diện thư** (khung chung `MailLayout`: logo, màu website, khối hỗ trợ, bản chữ thường đi kèm). Ảnh sản phẩm được
tải về rồi **gắn thẳng vào thư** nên hiện được cả khi website chỉ chạy trên máy mình. Các khóa (đã đặt sẵn trong
`docker-compose.yml`, `.env` có thể ghi đè):

| Khóa `.env` | Biến | Mặc định | Ý nghĩa |
|---|---|---|---|
| `SHOP_PUBLIC_URL` | `Email__SiteUrl` | `http://localhost:5200` | Địa chỉ website cho nút "Xem chi tiết đơn hàng"… — đặt tên miền thật khi triển khai |
| `SHOP_HOTLINE` | `Email__Hotline` | trống | Số điện thoại in cuối thư (để trống thì không in) |
| — | `Email__AssetBaseUrl` | `http://mvc:8080` | Nơi Core tải ảnh `assets/images/…` (địa chỉ nội bộ Docker) |
| — | `Email__UploadBaseUrl` | `http://gateway:8080` | Nơi tải ảnh admin đã tải lên (`/uploads/…`) |
| — | `Email__EmbedImages` | `true` | `false` = thư chỉ chứa liên kết ảnh trên `SiteUrl` (nhẹ hơn, dùng khi đã có tên miền) |

Email hỗ trợ in cuối thư mặc định là địa chỉ trong `SMTP_FROM` (khách bấm "Trả lời" cũng tới đó); đổi bằng `Email__SupportEmail`. Gửi lỗi (sai mật khẩu ứng dụng…) thì người dùng vẫn thấy "đã gửi" (chống dò tài khoản) — xem
nhật ký `docker compose logs identity` tìm "Không gửi được email".

**Thư quảng cáo hàng loạt** (Core, mục `Newsletter` — mặc định đã đúng Nghị định 91/2020, thường không cần đổi):

| Biến | Mặc định | Ý nghĩa |
|---|---|---|
| `Newsletter__SubjectLabel` | `[QC]` | Nhãn bắt buộc ở đầu tiêu đề thư quảng cáo (`[QC]` hoặc `[AD]`) |
| `Newsletter__DailyLimit` | `300` | Tổng thư quảng cáo tối đa trong 24 giờ — Gmail cá nhân ~500 thư/ngày **tính cả thư đơn hàng, OTP** |
| `Newsletter__MaxPerSubscriberPerDay` | `3` | Tối đa thư quảng cáo tới một địa chỉ trong 24 giờ (luật: không quá 3) |
| `Newsletter__SendIntervalMs` | `1500` | Nghỉ giữa hai thư (gửi dồn dập dễ bị chặn / vào Spam) |
| `Newsletter__MaxAttempts` | `3` | Số lần thử một thư trước khi đánh dấu lỗi |
| `Newsletter__ConfirmResendMinutes` / `Newsletter__ConfirmPerHourLimit` | `10` / `60` | Chống lợi dụng form đăng ký để gửi dồn thư xác nhận |
| `Newsletter__WorkerEnabled` | `true` | `false` = tắt bộ gửi chạy nền (chiến dịch đứng ở "Đang gửi") |

Liên kết xác nhận / hủy nhận tin trong thư dùng `SHOP_PUBLIC_URL` — Gmail chỉ hiện nút "Hủy đăng ký" cạnh tên người gửi khi
địa chỉ này là **https công khai** (sau khi gắn tên miền / Cloudflare §11). Muốn thử mà không gửi thư thật qua Gmail: chạy Core
trỏ Mailpit một lần — `SMTP_HOST=mailserver SMTP_PORT=1025 SMTP_SECURITY=None SMTP_USER= SMTP_PASSWORD= docker compose up -d core`
(Git Bash), thử xong `docker compose up -d core` để quay lại cấu hình trong `.env`.

Chưa khai báo `Email__Smtp__Host` thì hệ thống **vẫn chạy bình thường**, chỉ ghi thư thành file HTML trong
`Email__OutboxPath` để mở bằng trình duyệt — đủ cho demo và chấm đồ án.

**Nâng cấp hệ thống đang chạy lên bản có Identity service:** tạo bảng cho `IchiE_Identity` rồi chép tài khoản cũ một lần
bằng `scripts/microservice/migrate-identity.sql` (giữ nguyên mật khẩu) — **trước** khi khởi động Identity lần đầu. Báo người
dùng đăng nhập lại một lần (token cũ ký bằng khóa đối xứng cũ không còn hợp lệ).

### 4.1c. Inventory service

| Khóa | Bắt buộc | Ví dụ | Ý nghĩa |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | ✅ | `Production` | |
| `ConnectionStrings__InventoryDb` | ✅ | `Server=.;Database=IchiE_Inventory;Trusted_Connection=True;TrustServerCertificate=True` | CSDL riêng của kho |
| `Jwt__MetadataAddress` | ✅ | `http://localhost:5111/.well-known/openid-configuration` | Khóa công khai của Identity (kiểm JWT) |
| `RabbitMq__Host` / `__Username` / `__Password` | ✅ | `localhost` | Saga đặt hàng + đồng bộ danh mục / tồn với Core |

**Nâng cấp hệ thống đang chạy lên bản có Inventory service:** tạo bảng cho `IchiE_Inventory` rồi chép tồn kho, nhà cung
cấp, lịch sử kho một lần bằng `scripts/microservice/migrate-inventory.sql` (in bảng đối chiếu tồn hai bên) — **trước** khi
khởi động Inventory lần đầu. Thiếu sản phẩm ở kho về sau: Admin gọi `POST /api/products/catalog-sync` (qua Gateway).
**Đơn đặt khi RabbitMQ hoặc Inventory đang tắt** vẫn được nhận (trạng thái Chờ xử lý) và được giữ hàng khi chúng chạy lại.

### 4.1d. Catalog service

| Khóa | Bắt buộc | Ví dụ | Ý nghĩa |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | ✅ | `Production` | |
| `ConnectionStrings__CatalogDb` | ✅ | `Server=.;Database=IchiE_Catalog;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True` | CSDL riêng của danh mục |
| `Jwt__MetadataAddress` | ✅ | `http://localhost:5111/.well-known/openid-configuration` | Khóa công khai của Identity (kiểm JWT) |
| `RabbitMq__Host` / `__Username` / `__Password` | ✅ | `localhost` | Phát sự kiện danh mục cho Core / Inventory; nhận tồn, lượt bán, điểm đánh giá |
| `App__SelfUrl` | ✅ | `https://api.ichie.vn` | Địa chỉ công khai **của Gateway** — URL tuyệt đối cho ảnh sản phẩm tải lên |

Ảnh đại diện nằm ở `wwwroot/uploads/avatars` của Identity (Gateway chuyển `/uploads/avatars/**`); Identity cũng cần `App__SelfUrl`
như Catalog và quyền ghi thư mục này, sao lưu cùng các thư mục ảnh khác.

Ảnh sản phẩm tải lên nằm ở `wwwroot/uploads/products` của Catalog (Gateway chuyển `/uploads/products/**` sang Catalog).

**Nâng cấp hệ thống đang chạy lên bản có Catalog service:** (1) chạy Core bản mới một lần — migration
`MicroserviceG4_CatalogReplica` tạo + đổ bản sao danh mục ở Core, giữ lại bảng danh mục cũ; (2) tạo bảng cho
`IchiE_Catalog` (`dotnet ef database update`); (3) chép danh mục bằng `scripts/microservice/migrate-catalog.sql` (in bảng
đối chiếu số dòng 3 bên) — **trước** khi khởi động Catalog lần đầu, nếu không Catalog thấy CSDL trống sẽ tự nạp dữ liệu
mẫu; (4) chép thư mục `D:\sites\ichie-api\wwwroot\uploads\products` sang `D:\sites\ichie-catalog\wwwroot\uploads\products`.

### 4.1e. Cổng thanh toán VNPay (Core)

**Luồng:** khách chọn "Cổng VNPay" ở trang Thanh toán → Web MVC xin Core đường dẫn đã ký → khách trả tiền trên trang
VNPay → VNPay gọi **IPN** (máy chủ tới máy chủ) và đưa khách về `/Checkout/VnPayReturn` → Core kiểm chữ ký HMAC-SHA512,
mã website, số tiền rồi mới đánh dấu đơn **đã thanh toán**, ghi lịch sử "Cổng VNPay" và gửi thư "Đã nhận thanh toán".
Mỗi lần bấm thanh toán là một dòng trong bảng `PaymentTransactions` (mã `vnp_TxnRef` riêng) — khách hủy hoặc thất bại thì
bấm "Thanh toán qua VNPay" ở trang đơn để thử lại, lần cũ vẫn giữ để đối soát. IPN và trang quay về đến cùng lúc chỉ
được ghi một lần.

| Khóa | Bắt buộc | Ví dụ | Ý nghĩa |
|---|---|---|---|
| `VnPay__TmnCode` | để bật VNPay | (trong email VNPay) | Mã website (Terminal ID) |
| `VnPay__HashSecret` | để bật VNPay | — | Chuỗi bí mật ký dữ liệu — **chỉ đặt bằng biến môi trường / user-secrets** |
| `VnPay__ReturnUrl` | ✅ khi triển khai | `https://ichie.vn/Checkout/VnPayReturn` | Trang của Web MVC mà VNPay đưa khách quay về |
| `VnPay__PaymentUrl` | không | `https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html` | Đổi sang địa chỉ chính thức khi ký hợp đồng với VNPay |
| `VnPay__ExpireMinutes` | không | `15` | Thời gian trang thanh toán còn hiệu lực (5–60) |

Để trống mã website/chuỗi bí mật thì hệ thống vẫn chạy: đơn chọn VNPay được ghi nhận, trang thành công báo "cổng chưa
được cấu hình" và admin xác nhận tiền bằng tay như trước.

**Đăng ký môi trường thử (sandbox) — chủ dự án tự làm:**
1. Vào `https://sandbox.vnpayment.vn/devreg/` (nay chuyển sang `pay.vnpaytest.vn/dev-registration`), đăng ký bằng email. Ô *Địa chỉ Website* không nhận `localhost` và báo "Email hoặc website đã được đăng ký" nếu tên miền đã có người dùng (vd. `github.com`) — điền một tên miền riêng, vd. `https://<tên-riêng>.example.com`; bấm link kích hoạt trong thư đầu (hạn 15 phút) thì thư thứ hai mới gửi khóa. VNPay gửi về email: **mã website** (`vnp_TmnCode`),
   **chuỗi bí mật** (`vnp_HashSecret`) và tài khoản vào trang quản lý merchant sandbox. **Không gửi chuỗi bí mật qua chat/email.**
2. Đặt khóa:
   - Chạy bằng `dotnet run`: trong thư mục `src/IchiEShop.WebApi` chạy
     `dotnet user-secrets set "VnPay:TmnCode" "<mã website>"` và `dotnet user-secrets set "VnPay:HashSecret" "<chuỗi bí mật>"`.
   - Chạy bằng Docker: thêm hai dòng `VNPAY_TMN_CODE=<mã website>` và `VNPAY_HASH_SECRET=<chuỗi bí mật>` vào `.env`
     (file đã có trong `.gitignore`), rồi `docker compose up -d core`.
3. Khởi động lại Core. Thanh toán thử bằng thẻ test VNPay cung cấp (ngân hàng NCB) trong email/tài liệu sandbox.

**IPN khi chạy máy cá nhân:** VNPay chỉ gọi được địa chỉ công khai, nên trên `localhost` sẽ không có IPN. Trang quay về
mang cùng bộ dữ liệu đã ký nên vẫn xác nhận được đơn — đủ để demo. Muốn có IPN thật: mở Web MVC qua Cloudflare Quick
Tunnel (§11.3b), rồi trong trang quản lý merchant sandbox khai báo IPN URL `https://<địa-chỉ-tunnel>/Checkout/VnPayIpn`
(Web MVC chuyển tiếp vào Core). Nếu API được mở công khai thì dùng thẳng `https://<api>/api/payments/vnpay/ipn`.

**Đối soát:** bảng `PaymentTransactions` (Core) lưu mỗi lần thanh toán: `TxnRef`, số tiền, trạng thái
(`Pending`/`Succeeded`/`Failed`), mã phản hồi VNPay, mã giao dịch VNPay (`ProviderTransactionNo`), ngân hàng, giờ trả tiền.
Khách trả tiền cho đơn đã hủy thì lịch sử đơn ghi "cần hoàn tiền cho khách" — hoàn tiền làm tay trên trang merchant.

### 4.1f. Đăng nhập bằng Google (Identity + Web MVC)

**Luồng:** trang `/Auth/Login` hiện nút "Tiếp tục với Google" (ô Đăng nhập) và "Đăng ký bằng Google" (ô Đăng ký). Khách bấm
→ cửa sổ Google → trình duyệt nhận **ID token** → Web MVC gửi `POST /api/auth/google` → Identity kiểm chữ ký token bằng
khóa công khai của Google, người phát `accounts.google.com`, đúng Client ID, còn hạn, email đã được Google xác minh, rồi:

| Trường hợp | Kết quả |
|---|---|
| Tài khoản Google đã liên kết | Đăng nhập luôn |
| Email chưa có tài khoản | Tạo tài khoản **Khách hàng** (tên đăng nhập = email, chưa có mật khẩu), liên kết, đăng nhập |
| Email đã có tài khoản đăng ký bằng mật khẩu | Ô Đăng nhập hỏi **mật khẩu tài khoản đó một lần** để liên kết (đăng ký ở ichiE không xác minh email, nên tự liên kết theo email sẽ để người tạo sẵn tài khoản bằng Gmail của người khác chiếm được tài khoản) — quên mật khẩu thì dùng "Quên mật khẩu" (mã OTP gửi về chính Gmail đó) |
| Tài khoản nhân viên / quản trị, tài khoản bị khóa | Từ chối — nhân viên đăng nhập bằng mật khẩu |

Tài khoản tạo bằng Google vào **Tài khoản → Đặt mật khẩu** (không hỏi mật khẩu cũ) nếu muốn đăng nhập cả bằng email + mật
khẩu. Liên kết lưu ở bảng `AspNetUserLogins` (CSDL Identity).

| Khóa | Đặt ở | Ví dụ |
|---|---|---|
| `Google__ClientId` | **cả** Identity **và** Web MVC (cùng giá trị) | `123456789012-abc….apps.googleusercontent.com` |

Client ID là mã **công khai** (nằm luôn trong trang web) — không phải bí mật, không cần client secret. Để trống = ẩn nút
Google, API báo "chưa bật".

**Tạo Client ID — chủ dự án tự làm (miễn phí):**
1. Vào `https://console.cloud.google.com`, đăng nhập Gmail của shop, tạo project (vd "ichiE Shop").
2. **Google Auth Platform → Branding** (màn hình đồng ý OAuth): tên ứng dụng "ichiE Shop", email hỗ trợ, đối tượng
   **External**. Ở mục **Audience**: khi còn "Testing" chỉ những Gmail khai báo ở *Test users* mới đăng nhập được — thêm
   Gmail của mình để thử; muốn mọi khách dùng được thì bấm **Publish app** (chỉ xin tên + email + ảnh nên không phải chờ
   Google duyệt).
3. **Clients → Create client → Web application**. Mục **Authorized JavaScript origins** thêm `http://localhost` và
   `http://localhost:5200` (khi có tên miền thêm `https://<tên-miền>`). **Không cần** Authorized redirect URIs.
4. Chép **Client ID** (đuôi `.apps.googleusercontent.com`).
5. Đặt khóa:
   - Docker: thêm dòng `GOOGLE_CLIENT_ID=<client id>` vào `.env` rồi `docker compose up -d identity mvc`.
   - `dotnet run`: đặt `Google:ClientId` cho cả `src/Services/Identity/IchiEShop.Identity.Api` và `src/IchiEShop.WebMvc`
     (appsettings hoặc `dotnet user-secrets set "Google:ClientId" "<client id>"`).

**Gặp lỗi:** nút báo *origin is not allowed* → kiểm lại bước 3 (đúng `http://localhost:5200`, không có `/` cuối), đợi
~5 phút cho Google cập nhật. API báo "Chưa kết nối được tới Google" → máy chủ Identity cần ra Internet tới
`accounts.google.com` / `www.googleapis.com` để tải khóa công khai.

### 4.1g. Đăng nhập bằng Facebook (Identity + Web MVC)

**Luồng:** trang `/Auth/Login` hiện nút "Tiếp tục với Facebook" (ô Đăng nhập) và "Đăng ký bằng Facebook" (ô Đăng ký), dưới
nút Google nếu có cả hai. Khách bấm → cửa sổ Facebook (Facebook JavaScript SDK, tiếng Việt) → trình duyệt nhận **access
token** → Web MVC gửi `POST /api/auth/facebook` → Identity hỏi Graph API: `GET /app` (token phải thuộc **đúng App ID của
shop** — chặn việc đem token khách cấp cho ứng dụng khác tới đây) rồi `GET /me?fields=id,name,email`. Sau đó xử lý tài
khoản **y như Google** (bảng §4.1f), thêm hai trường hợp:

| Trường hợp | Kết quả |
|---|---|
| Facebook không trả email (tài khoản Facebook chỉ có số điện thoại, hoặc khách bỏ tick quyền email) | Không tạo tài khoản; trang mời bấm lại và giữ quyền "Địa chỉ email" (lần bấm sau tự xin lại quyền), hoặc đăng ký bằng email. Tài khoản **đã liên kết** thì vẫn đăng nhập được dù không có email |
| Email đã có tài khoản tạo bằng Google (chưa có mật khẩu) | Không hỏi mật khẩu (khách không có) — chỉ đường: đăng nhập bằng Google → Tài khoản → Đặt mật khẩu → bấm Facebook và nhập mật khẩu đó để liên kết |

Một tài khoản liên kết được **cả Google lẫn Facebook** (mỗi loại một tài khoản). Facebook chỉ trả email chính **đã xác
nhận** của tài khoản Facebook nên tài khoản tạo ra đánh dấu email đã xác nhận như Google.

| Khóa | Đặt ở | Ghi chú |
|---|---|---|
| `Facebook__AppId` | **cả** Identity **và** Web MVC (cùng giá trị) | Mã công khai (nằm trong trang web). Trống = ẩn nút, API báo "chưa bật" |
| `Facebook__AppSecret` | chỉ Identity — **tùy chọn, BÍ MẬT** | Có thì mọi lời gọi Graph API kèm `appsecret_proof`; bắt buộc nếu bật "Require App Secret" trong cài đặt nâng cao của ứng dụng. Chỉ đặt qua `.env` / user-secrets, không gửi qua chat, không commit |
| `Facebook__GraphApiVersion` | Identity + Web MVC | Mặc định `v26.0` (bản mới nhất 07/2026). Meta giữ mỗi phiên bản ~2 năm — hết hạn thì đổi bản mới hơn |

Docker: `.env` thêm `FACEBOOK_APP_ID=<app id>` (và nếu muốn `FACEBOOK_APP_SECRET=<app secret>`) rồi
`docker compose up -d identity mvc`. `dotnet run`: `dotnet user-secrets set "Facebook:AppId" "<app id>"` cho cả Identity
và Web MVC.

**Tạo App ID — chủ dự án tự làm (miễn phí; giao diện Meta hay đổi, tên mục có thể hơi khác):**
1. Vào `https://developers.facebook.com` bằng tài khoản Facebook của chủ shop → đăng ký nhà phát triển nếu chưa có →
   **My Apps → Create App**. Tên "ichiE Shop", email liên hệ. Trường hợp sử dụng (use case): **"Authenticate and request
   data from users with Facebook Login"** (Xác thực người dùng bằng Đăng nhập Facebook). Chưa cần kết nối Business
   Portfolio.
2. **Use cases → Facebook Login → Customize → Permissions:** thêm **`email`** (`public_profile` có sẵn).
3. **Facebook Login → Settings:** bật **"Login with the JavaScript SDK"**. Ô "Allowed Domains for the JavaScript SDK"
   **bắt buộc có ít nhất một miền**: chạy trên máy điền `http://localhost:5200`; khi có tên miền thêm `https://<tên-miền>`.
4. **App settings → Basic:** *App Domains* **để trống** khi chạy trên máy (ô này không nhận `localhost`; có tên miền
   thì điền tên miền); **Add Platform → Website**, *Site URL* `http://localhost:5200/`. Chép **App ID** ở đầu trang
   (cũng là dãy số trên thanh địa chỉ `developers.facebook.com/apps/<App ID>/…`).
5. **Chế độ phát triển (Development):** chỉ tài khoản Facebook có vai trò trong ứng dụng (Admin / Developer / Tester ở
   **App roles → Roles**) đăng nhập được — đủ để thử trên máy. Muốn **mọi khách** dùng được phải chuyển **Live**, Meta
   yêu cầu: tên miền **https** công khai, *Privacy Policy URL* (dùng `https://<tên-miền>/Page/chinh-sach-bao-mat`),
   *User data deletion* (đường dẫn hướng dẫn xóa dữ liệu — có thể tạo trang tĩnh ở Admin → Trang tĩnh: khách liên hệ
   shop để xóa tài khoản), biểu tượng ứng dụng, danh mục. Quyền `email` + `public_profile` không phải qua App Review.

**Gặp lỗi:**
- Cửa sổ Facebook báo *"Tính năng không khả dụng"* / *Feature unavailable* → ứng dụng đang ở chế độ phát triển mà tài
  khoản Facebook đang dùng chưa có vai trò (bước 5).
- *"Không thể tải URL — tên miền không có trong miền ứng dụng"* → kiểm bước 4.
- *"JSSDK option is not toggled"* → bật "Login with the JavaScript SDK" (bước 3).
- Trang báo *"Chưa tải xong Facebook"* → trình chặn quảng cáo / mạng chặn `connect.facebook.net`.
- Trang báo *"Bạn chưa hoàn tất đăng nhập Facebook…"* ngay sau khi bấm → trình duyệt chặn cửa sổ Facebook (Brave:
  tắt Shields cho trang, bật "Allow Facebook logins" trong cài đặt chặn mạng xã hội) hoặc khách đóng cửa sổ.
- Bấm nút mà cửa sổ Facebook dừng ở **trang chủ Facebook**, kèm hộp thoại "Sign in to … with facebook.com" của trình duyệt → SDK đang dùng
  FedCM (chỉ xảy ra trên https). `FB.init` phải có `fedCM: false` (đã đặt sẵn trong `Views/Auth/Login.cshtml`).
- Trang hiện khung **"Email của bạn"** → Facebook không trả email (bỏ quyền email, tài khoản chỉ có SĐT, hoặc không trả dù đã
  cho quyền). Khách nhập email, nhận mã 6 số rồi đăng nhập tiếp; cần SMTP hoạt động. Nhật ký Identity ghi *"quyền email của
  khách: granted/declined"* để biết trường hợp nào.
- Giao diện Meta for Developers có thể là **tiếng Việt**: quyền ở *Trường hợp sử dụng → Tùy chỉnh → Quyền và tính
  năng*; "Login with the JavaScript SDK" = *Đăng nhập bằng JavaScript SDK*, bắt buộc điền ít nhất một *Miền được phép cho
  JavaScript SDK* (`http://localhost:5200`); ô *Miền ứng dụng* ở Thông tin cơ bản **không nhận `localhost`** — để trống.
- API báo *"Chưa kết nối được tới Facebook"* → máy chủ Identity cần ra Internet tới `graph.facebook.com`.
- Đăng nhập Facebook trên trang `http://` chỉ chạy ở `localhost`; bản chạy thật phải là `https://`.

### 4.1h. Ví ZaloPay (Core) — thay MoMo

**Vì sao:** MoMo đã đóng môi trường thử cho nhà phát triển (12/2026: `developers.momo.vn` trả 403, chứng chỉ sai tên miền;
`test-payment.momo.vn` 403). Trang thanh toán thay ô MoMo bằng **Ví ZaloPay**; mã `MOMO` vẫn giữ để đơn cũ hiện đúng nhãn.

**Luồng:** khách chọn "Ví ZaloPay" → Web MVC xin Core `POST api/payments/zalopay/{mã đơn}` → Core ghi `PaymentTransactions`
(Provider `ZALOPAY`, `TxnRef` = `app_trans_id` dạng `yyMMdd_<mã đơn><giờ>`), gọi API **tạo đơn** của ZaloPay (mac
HMAC-SHA256 bằng key1) và chuyển khách sang `order_url` (mã QR quét bằng app ZaloPay, thẻ ATM, thẻ quốc tế) → ZaloPay đưa
khách về `/Checkout/ZaloPayReturn` → Core kiểm **checksum** (key2) rồi **gọi API tra cứu** (`v2/query`) để lấy kết quả thật
→ đơn `Paid`, lịch sử "Đã xác nhận thanh toán · Cổng ZaloPay", thư "Đã nhận thanh toán". Vì Core tự hỏi lại ZaloPay nên
**chạy localhost vẫn xác nhận được đơn** dù không nhận callback. Có địa chỉ công khai thì ZaloPay còn gọi
`/Checkout/ZaloPayCallback` (Web MVC chuyển sang Core `api/payments/zalopay/callback/relay`); xử lý trùng chỉ ghi một lần.

| Khóa | Bắt buộc | Ví dụ | Ý nghĩa |
|---|---|---|---|
| `ZaloPay__AppId` | để bật ZaloPay | (trang merchant sandbox) | app_id của shop |
| `ZaloPay__Key1` | để bật ZaloPay | — | Ký yêu cầu tạo đơn / tra cứu — **chỉ đặt bằng biến môi trường / user-secrets** |
| `ZaloPay__Key2` | để bật ZaloPay | — | Kiểm checksum trang quay về và mac callback — **bí mật** |
| `ZaloPay__Endpoint` | không | `https://sb-openapi.zalopay.vn/v2/` | Chạy thật: `https://openapi.zalopay.vn/v2/` |
| `ZaloPay__RedirectUrl` | ✅ khi triển khai | `https://ichie.vn/Checkout/ZaloPayReturn` | Trang của Web MVC ZaloPay đưa khách về |
| `ZaloPay__CallbackUrl` | không | `https://<tunnel>/Checkout/ZaloPayCallback` | Trống → không gửi (localhost) |
| `ZaloPay__ExpireMinutes` | không | `15` | Thời hạn đơn ZaloPay (5–60 phút) |

Docker: `.env` thêm `ZALOPAY_APP_ID`, `ZALOPAY_KEY1`, `ZALOPAY_KEY2` (tùy chọn `ZALOPAY_CALLBACK_URL`), rồi
`docker compose up -d core`. Để trống `ZALOPAY_APP_ID` thì trang thanh toán **ẩn ví ZaloPay** (Web MVC đọc cùng biến qua `ZaloPay__AppId`); đặt khóa xong chạy
`docker compose up -d core mvc` là ví hiện lại.

**Lấy khóa sandbox — chủ dự án tự làm:** theo tài liệu ZaloPay, tài khoản sandbox do ZaloPay cấp: đăng ký ở trang merchant
sandbox `https://sbmc.zalopay.vn/mso-v3/register` (số điện thoại + OTP) hoặc gửi số điện thoại + email cho bộ phận kinh doanh
ZaloPay (`hotro@zalopay.vn`, 1900 545 436). Bộ khóa demo công khai cũ (app_id 2553) **không còn dùng được** (12/2026 trả
"Chữ ký không hợp lệ"). **Không gửi Key1/Key2 qua chat.**

**Ví thử trên điện thoại:** tài liệu ZaloPay (*Developer Tools → Test Instructions → Test wallets*) có app ZaloPay bản
sandbox cho Android (file .apk) và iOS (cần tin cậy nhà phát triển trong *Cài đặt → Quản lý thiết bị*). Đăng ký bằng số điện
thoại, mã xác minh `111111`, nạp tiền ảo trong app rồi quét mã QR trên trang ZaloPay. Một số điện thoại chỉ gắn được một ví
sandbox.

**Lỗi thường gặp:** "Chữ ký không hợp lệ" (-402) → sai Key1 hoặc AppId; trang quay về báo "không xác thực được" → sai Key2;
"đang xử lý" → ZaloPay chưa chốt, tải lại trang sau vài giây (đơn tự cập nhật khi có callback).

### 4.1i. Chuyển khoản tự xác nhận qua SePay (Core)

**Là gì:** SePay đọc biến động số dư tài khoản ngân hàng **của shop**; tiền về là shop biết. Không phải cổng trung gian — tiền
vào thẳng tài khoản shop. Gắn vào phương thức sẵn có **"Chuyển khoản ngân hàng"** (`BANK`): chưa cấu hình thì admin xác
nhận tay như cũ.

**Luồng:** đặt đơn chọn chuyển khoản → trang thành công / chi tiết đơn hiện **mã VietQR** (ảnh từ `qr.sepay.vn`, đúng số tiền,
nội dung = mã đơn `ICE…`) → khách quét bằng app ngân hàng bất kỳ → SePay ghi giao dịch. Shop biết qua hai đường, đều do shop
**chủ động hỏi** nên chạy localhost được (không cần webhook): (1) trang của khách gọi `POST /Checkout/BankTransferStatus` 5 giây
/lần → Core `api/payments/bank-transfer/{mã}/check` hỏi SePay theo mã đơn (chặn ≥4 giây/đơn); (2) dịch vụ nền `SePayPollingWorker`
quét giao dịch tiền vào 2 ngày gần nhất mỗi `PollSeconds` giây. Khớp mã đơn + đúng tài khoản + **số tiền ≥ tổng đơn** → đơn
`Paid`, lịch sử "SePay (chuyển khoản)", thư "Đã nhận thanh toán". Chuyển thiếu → lịch sử "Nhận chuyển khoản chưa đủ", trang
báo khách liên hệ shop. Mỗi giao dịch (theo mã tham chiếu ngân hàng) chỉ ghi một lần vào `PaymentTransactions` (Provider `SEPAY`).

| Khóa (.env) | Ví dụ | Ý nghĩa |
|---|---|---|
| `SEPAY_API_TOKEN` | — | Token Bearer (Cấu hình công ty → API Access). **Bí mật** — token Test mode chỉ chạy với sandbox |
| `SEPAY_API_BASE` | `https://userapi-sandbox.sepay.vn/v2/` | Chạy thật (Live): `https://userapi.sepay.vn/v2/` |
| `SEPAY_BANK` | `MBBank` | Tên ngân hàng cho ảnh VietQR (theo SePay) |
| `SEPAY_BANK_DISPLAY_NAME` | `MB Bank (Ngân hàng Quân Đội)` | Tên hiện cho khách |
| `SEPAY_ACCOUNT_NUMBER` | `0000000001` | Số tài khoản nhận tiền (giao dịch vào tài khoản khác bị bỏ qua) |
| `SEPAY_ACCOUNT_NAME` | `ICHIE SHOP` | Chủ tài khoản |
| `SEPAY_POLL_SECONDS` | `30` | Chu kỳ quét nền (10–600, 0 = tắt) |

**Đăng ký (chủ dự án tự làm):** `my.sepay.vn/register` → xác thực SĐT (Zalo) → gói **FREE 0đ** (50 giao dịch tiền vào/tháng)
→ bật **Test mode** (công tắc bình thí nghiệm ở menu trái) → **Ngân hàng** tạo tài khoản thử → **API Access** tạo token. Gọi
`GET {SEPAY_API_BASE}bank-accounts` để đọc lại ngân hàng/số tài khoản. **Thử:** đặt đơn chuyển khoản → trên SePay chọn
*Giao dịch → Mô phỏng giao dịch*, Tiền vào, đúng số tiền, nội dung = mã đơn → trang khách tự đổi "đã thanh toán" sau vài giây.
Test mode không có app điện thoại: demo trên điện thoại bằng cách mở my.sepay.vn trên trình duyệt điện thoại để mô phỏng.

**Chạy thật (Live):** tắt Test mode, liên kết tài khoản ngân hàng thật, tạo token Live, đổi `SEPAY_API_BASE`. Tiền là tiền thật.
Webhook (realtime, cần địa chỉ công khai) chưa làm — quét nền đủ cho shop nhỏ.

### 4.1j. Trợ lý AI trong khung chat (Core) — Cloudflare hoặc Gemini miễn phí, hoặc Claude

**Là gì:** khung chat góc phải có hai hướng. *Hỏi nhanh trợ lý AI* trả lời ngay và gợi ý tối đa 3 món đang bán. *Gặp nhân viên
hoặc chủ shop* mở thẳng Zalo / Messenger (địa chỉ ở `Web MVC/Helpers/ShopContact.cs`). Chưa có khóa API thì phần AI tự ẩn.

**Luồng:** trình duyệt → `POST /Home/AskAssistant` (MVC, chống CSRF, 6 câu/phút/IP) → Core `api/assistant/ask` → giữ một lượt
trong bảng `AssistantUsages` → gửi AI danh sách hàng đang bán + 3 trang chính sách → nhận lời đáp và **mã** sản phẩm.
Tên, giá, ảnh trên thẻ gợi ý lấy từ CSDL của shop, mã lạ bị bỏ. Gọi AI lỗi thì trả lại lượt cho khách.

| Khóa (.env) | Mặc định | Ý nghĩa |
|---|---|---|
| `ASSISTANT_API_KEY` | trống = tắt AI | Khóa Cloudflare, Gemini hoặc Claude. **Bí mật** — máy dev nhập bằng `scripts/docker/set-ai-key.ps1`, Azure bằng `deploy/azure/set-ai-key.sh` |
| `ASSISTANT_MODEL` | `gemini-3.5-flash-lite,gemini-3.6-flash` | Tên bắt đầu bằng `gemini` thì gọi Google, `@cf/` thì gọi Cloudflare, `claude` thì gọi Anthropic. Gemini và Cloudflare ghi được nhiều mô hình: cái đầu hết lượt hoặc quá tải thì dùng cái sau |
| `ASSISTANT_CLOUDFLARE_ACCOUNT_ID` | trống | Bắt buộc khi dùng mô hình `@cf/…`, thiếu thì AI tắt. Không bí mật |
| `ASSISTANT_DAILY_LIMIT` | `10` | Số câu mỗi khách mỗi ngày (giờ Việt Nam). Đăng nhập đếm theo tài khoản, khách vãng lai đếm theo IP |
| `ASSISTANT_SHOP_DAILY_LIMIT` | `100` | Tổng số câu cả shop mỗi ngày |

**Cloudflare Workers AI (dùng trên Azure, miễn phí, không cần thẻ):**
- **Lý do:** gọi được từ máy chủ ở Hồng Kông, nơi Google không phục vụ Gemini (thử bằng khóa thật 13/12/2026).
- **Bật:** `dash.cloudflare.com` → **AI → Workers AI → Use REST API** → **Create a Workers AI API Token**. Account ID nằm cùng trang. Không nâng lên gói Workers Paid.
- **Hạn mức:** 10.000 đơn vị (Neuron) mỗi ngày cho cả tài khoản, làm mới lúc 7 giờ sáng Việt Nam. Mô hình `@cf/google/gemma-4-26b-a4b-it` tốn khoảng 33 đơn vị/câu
  (tính từ số token đo được) → khoảng 300 câu/ngày, dư cho mức 100 câu/ngày của shop. Hết thì khách được mời sang Zalo / Messenger.
- **Tốc độ:** 2–5 giây/câu khi tắt phần suy nghĩ của mô hình; để bật thì 15–30 giây.
- **Riêng tư:** Cloudflare không giữ lại và không dùng câu hỏi để huấn luyện (`developers.cloudflare.com/workers-ai/platform/data-usage`). Không cần xác nhận tuổi.
- **Mô hình có thể bị gỡ** (gặp `qwen3-30b` trả 410): nhật ký Core ghi `trả lỗi 410`, khi đó đổi `ASSISTANT_MODEL`. SEA-LION, Mistral Small, GLM 4.7 đã thử nhưng tự bịa số ngày giao hàng.

**Gemini miễn phí (dùng trên máy dev; chủ shop chọn 13/12/2026, không có thẻ ngân hàng):**
- **Bật:** `https://aistudio.google.com/apikey` → đăng nhập Google → **Create API key** → chạy lệnh bên dưới. Không bật thanh toán cho dự án đó.
- **Hạn mức** Google không công bố, chỉ xem được ở `https://aistudio.google.com/rate-limit` sau khi đăng nhập. Tính theo dự án và theo từng
  mô hình, làm mới lúc nửa đêm giờ Thái Bình Dương (14–15 giờ Việt Nam). Hết lượt thì khách được mời sang Zalo / Messenger.
- **Điều khoản** (`https://aistudio.google.com/docs/terms`): người dùng phải từ 18 tuổi, và ứng dụng không được nhắm tới hoặc dễ có người dưới 18 tuổi
  dùng → khung chat hỏi tuổi trước câu đầu tiên, Core từ chối câu hỏi chưa xác nhận. Khách tự khai nên **chỉ giảm chứ không hết rủi ro** Google khóa API.
  Không được dùng bậc miễn phí cho khách ở EU, Anh, Thụy Sĩ.
- **Vùng đặt máy chủ:** Google xét nơi **máy chủ** gọi đi, không xét nơi khách ở. Danh sách: `https://aistudio.google.com/docs/available-regions`. Việt Nam, Nhật,
  Ấn Độ, UAE có; **Hồng Kông không có**, mà Azure `eastasia` nằm ở Hồng Kông → trên Azure hiện tại Gemini trả 400 `User location is not supported for the API use`
  dù khóa đúng (gặp thật 13/12/2026). Vì vậy trên Azure dùng Cloudflare.
- **Riêng tư:** ở bậc miễn phí Google được dùng câu hỏi để cải thiện sản phẩm và nhân viên có thể đọc. Core che số điện thoại, email trước khi gửi
  và gửi `store: false`; khung chat và trang Chính sách bảo mật nói rõ điều này.

```powershell
powershell -ExecutionPolicy Bypass -File scripts/docker/set-ai-key.ps1
docker compose up -d --no-deps core
```

**Claude (trả tiền, khi có thẻ):** `https://platform.claude.com` → nạp tiền → **API keys**, rồi chạy script với `-Model haiku` (hoặc `sonnet`, `opus`).
Không cần xác nhận tuổi trong khung chat. Nhớ sửa mục trợ lý AI ở trang Chính sách bảo mật. Chi phí ước tính, **chưa đo bằng khóa thật**:

| Mô hình | Giá mỗi 1 triệu token (vào / ra) | Một câu | Tối đa 100 câu/ngày |
|---|---|---|---|
| Haiku 5.5 | 0,10 / 0,50 USD | dưới 0,001 USD | dưới 0,1 USD |
| Sonnet 5.5 | 2 / 10 USD | khoảng 0,015 USD | khoảng 1,5 USD |
| Opus 5.5 | 4 / 20 USD | khoảng 0,03 USD | khoảng 3 USD |

**Tắt:** chạy script với `-Off`.

**Trên Azure** dùng bản cho máy chủ, chạy từ máy mình. Script hỏi khóa (chỉ hiện dấu `*`), thử khóa với Cloudflare, ghi vào `~/ichie/.env` rồi tự tạo lại container Core. Đổi khóa mới
cũng chạy lại đúng lệnh này; thêm `gemini`, `haiku` hoặc `off` ở cuối để đổi sang bên khác hoặc tắt:

```powershell
ssh -t -o ServerAliveInterval=30 ichie@ichie-shop.eastasia.cloudapp.azure.com bash ichie/deploy/azure/set-ai-key.sh
```

Shop không lưu nội dung câu hỏi, nhật ký chỉ ghi số token và mã lỗi. IP của khách vãng lai chỉ lưu dạng băm có khóa, đổi mỗi ngày, xóa sau 7 ngày.

### 4.1k. Tự hủy đơn trả trước quá hạn (Core)

Đơn chọn VNPay, ZaloPay hoặc chuyển khoản mà không trả tiền sẽ giữ hàng trong kho. Core quét định kỳ và hủy các đơn này:
trả hàng về kho, trả lượt mã giảm giá, gửi thư báo khách.

| Biến trong `.env` | Mặc định | Ý nghĩa |
|---|---|---|
| `ORDERS_UNPAID_EXPIRE_HOURS` | `24` | Số giờ giữ hàng kể từ lúc đặt. `0` = tắt, không tự hủy. |
| `ORDERS_UNPAID_CHECK_MINUTES` | `10` | Bao nhiêu phút quét một lần. Lần đầu chạy sau khi Core khởi động 2 phút. |

Không dùng Docker thì đặt `Orders:UnpaidExpireHours` và `Orders:UnpaidCheckMinutes` (xem `appsettings.json`).

**Không tự hủy:**
- Đơn COD, đơn đã thanh toán, đơn shop đã xác nhận hoặc đang giao.
- Đơn có lần thanh toán mở trong 90 phút gần nhất (khách có thể đang trả).
- Đơn đã nhận chuyển khoản nhưng thiếu tiền. Admin xử lý tay.
- Đơn chuyển khoản khi **chưa nối SePay**: lúc đó admin xác nhận tiền bằng tay, tự hủy có thể hủy nhầm đơn khách đã trả.

**Lần đầu bật trên một CSDL đã có dữ liệu:** mọi đơn trả trước cũ chưa trả tiền sẽ bị hủy ngay và khách nhận thư. Xem trước danh sách:

```sql
SELECT OrderCode, PaymentMethod, RecipientEmail, CreatedAt FROM Orders
WHERE PaymentStatus = 'Unpaid' AND OrderStatus = 'Pending' AND PaymentMethod <> 'COD'
  AND CreatedAt < DATEADD(hour, -24, SYSUTCDATETIME());
```

Theo dõi: log của Core ghi "Đã tự hủy N đơn quá hạn thanh toán."

### 4.2. Web MVC

| Khóa | Bắt buộc | Ví dụ |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | ✅ | `Production` |
| `ApiBaseUrl` | ✅ | địa chỉ **Gateway**: `http://localhost:5100` (gọi nội bộ cùng máy) hoặc `https://api.ichie.vn` |

### 4.2b. API Gateway

| Khóa | Bắt buộc | Ví dụ | Ý nghĩa |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | ✅ | `Production` | |
| `Yarp__Clusters__core__Destinations__core-1__Address` | nếu khác mặc định | `http://localhost:5110/` | Địa chỉ nội bộ của Core API. Các cluster `identity`, `catalog`, `inventory` đặt tương tự khi tách service (`docs/kien-truc-microservice.md`) |
| `ReverseProxy__Mode` | khi dùng Cloudflare | `Cloudflare` | Như Web MVC / Core API (§11.2) |

Bảng route (đường dẫn nào đi service nào) nằm trong `appsettings.json` của Gateway, mục `Yarp` — không cần sửa khi
triển khai.

### 4.3. Đặt biến môi trường trong IIS

Cách gọn nhất: thêm vào `web.config` (do publish sinh ra) của từng site, trong thẻ `<aspNetCore>`:

```xml
<aspNetCore processPath="dotnet" arguments=".\IchiEShop.WebApi.dll" hostingModel="inprocess">
  <environmentVariables>
    <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" />
    <environmentVariable name="App__SelfUrl" value="https://api.ichie.vn" />
    <!-- ... -->
  </environmentVariables>
</aspNetCore>
```

Riêng `Jwt__SigningKey` (Identity), mật khẩu RabbitMQ và chuỗi kết nối có mật khẩu: nên đặt ở **Application Pool** (không nằm trong file):

```bat
%windir%\system32\inetsrv\appcmd.exe set config -section:system.applicationHost/applicationPools /+"[name='ichie-identity'].environmentVariables.[name='Jwt__SigningKey',value='<khóa>']" /commit:apphost
```

## 5. Dựng site trong IIS

1. Tạo 5 Application Pool `ichie-identity`, `ichie-inventory`, `ichie-api`, `ichie-gateway`, `ichie-mvc`: **.NET CLR version = No Managed Code**, Identity = ApplicationPoolIdentity,
   **Load User Profile = True** (để ASP.NET Core lưu khóa Data Protection bền vững — nếu không, mỗi lần pool khởi động lại
   cookie đăng nhập và giỏ hàng cũ đều mất hiệu lực).
2. Tạo 3 site: `D:\sites\ichie-mvc` và `D:\sites\ichie-gateway` gắn binding HTTPS + chứng chỉ (`ichie.vn`,
   `api.ichie.vn`); `D:\sites\ichie-identity` (**chỉ** `http` `localhost:5111`), `D:\sites\ichie-inventory` (**chỉ** `localhost:5113`) và `D:\sites\ichie-api` (Core API, **chỉ** binding `http` `localhost:5110`) — không ai ngoài máy chủ
   gọi thẳng được, mọi request phải qua Gateway. Gateway cần quyền ghi `logs` như API.
3. **Quyền ghi thư mục** cho `IIS AppPool\ichie-api`: `wwwroot\uploads`, `logs`, thư mục `Email__OutboxPath`.
   ```bat
   icacls D:\sites\ichie-api\wwwroot\uploads /grant "IIS AppPool\ichie-api":(OI)(CI)M
   icacls D:\sites\ichie-api\logs /grant "IIS AppPool\ichie-api":(OI)(CI)M
   ```
4. **Quyền SQL** cho tài khoản pool API (nếu dùng Windows auth):
   ```sql
   CREATE LOGIN [IIS APPPOOL\ichie-api] FROM WINDOWS;
   -- Lần chạy đầu API tự tạo DB + chạy migration nên cần quyền tạo DB:
   ALTER SERVER ROLE dbcreator ADD MEMBER [IIS APPPOOL\ichie-api];
   -- Sau khi DB đã có: thu hẹp lại
   USE IchiEShopDb; CREATE USER [IIS APPPOOL\ichie-api] FOR LOGIN [IIS APPPOOL\ichie-api];
   ALTER ROLE db_owner ADD MEMBER [IIS APPPOOL\ichie-api];   -- migration ở các bản sau cần quyền DDL
   ALTER SERVER ROLE dbcreator DROP MEMBER [IIS APPPOOL\ichie-api];
   ```
5. Khởi động site API trước (`http://localhost:5110/health` → `Healthy`), rồi Gateway: mở
   `https://api.ichie.vn/api/products?pageSize=1` → phải trả JSON (đi qua Gateway tới Core). Cuối cùng mở site MVC.

## 6. Lần chạy đầu & việc phải làm ngay

Khi API khởi động lần đầu, `DbInitializer` tự: áp mọi migration → tạo vai trò → tạo tài khoản mẫu → nạp danh mục mẫu
(`seed-catalog.sql`, chỉ khi bảng sản phẩm còn trống).

**Ngay sau đó:**

1. Đăng nhập `admin` / `Admin@123` → **Hồ sơ admin → đổi mật khẩu**.
   Đừng xóa tài khoản `admin`: tài khoản mẫu bị xóa sẽ được **tạo lại với mật khẩu mặc định** ở lần khởi động sau.
2. Tài khoản demo `khach`: **Admin → Tài khoản → Sửa → Trạng thái: Đã khóa** (không xóa, cùng lý do trên).
3. Xóa/sửa dữ liệu mẫu không dùng (sản phẩm, coupon `GUNDAM15`…, banner, bài viết) qua trang Admin.
4. Chạy sao lưu đầu tiên (§7) và đặt lịch.

## 7. Sao lưu & khôi phục

Hai script PowerShell ở `ichiE_Shop_API/scripts/` (lưu UTF-8 có BOM để chạy được trên Windows PowerShell 5.1):

| Script | Làm gì |
|---|---|
| `backup-db.ps1` | `BACKUP DATABASE … WITH CHECKSUM` → `RESTORE VERIFYONLY` (chắc chắn đọc lại được) → nén `wwwroot/uploads` thành `.zip` → giữ `-Keep` bản mới nhất |
| `restore-db.ps1` | Kiểm bản sao lưu → khôi phục (sang tên mới, hoặc đè khi có `-Force`) → giải nén ảnh nếu truyền `-UploadsZip` |

**Phải sao lưu cả ảnh**: ảnh người dùng tải lên nằm trên đĩa của API, không nằm trong DB. Từ microservice G4 có hai thư
mục: `ichie-api\wwwroot\uploads` (banner, bài viết, ký gửi) và `ichie-catalog\wwwroot\uploads` (ảnh sản phẩm); mỗi service
cũng có CSDL riêng (`IchiEShopDb`, `IchiE_Identity`, `IchiE_Catalog`, `IchiE_Inventory`) — chạy script cho từng cặp. Khôi phục DB mà thiếu ảnh
thì sản phẩm/bài viết sẽ trỏ tới ảnh không tồn tại.

### 7.1. Sao lưu

```powershell
cd D:\sites\scripts
.\backup-db.ps1 -Database IchiEShopDb -UploadsDir D:\sites\ichie-api\wwwroot\uploads -UploadsOutDir D:\ichie-backup -Keep 14
```

- File `.bak` do **dịch vụ SQL Server** ghi → mặc định vào thư mục Backup của instance. Muốn ghi chỗ khác (nên là ổ khác /
  ổ mạng): `-OutDir D:\ichie-backup` và cấp quyền ghi cho tài khoản dịch vụ SQL (`NT SERVICE\MSSQLSERVER`).
- Thư mục Backup mặc định thường chỉ quản trị viên mới đọc/xóa được → chạy script bằng tài khoản thường thì phần
  xoay vòng `.bak` chỉ cảnh báo, không xóa. Chạy bằng tài khoản quản trị (hoặc dùng `-OutDir`) để xoay vòng chạy đủ.
- Tìm bản sao lưu gần nhất mà không cần quyền đọc thư mục:
  ```sql
  SELECT TOP 5 b.backup_finish_date, m.physical_device_name
  FROM msdb.dbo.backupset b JOIN msdb.dbo.backupmediafamily m ON m.media_set_id = b.media_set_id
  WHERE b.database_name = 'IchiEShopDb' ORDER BY b.backup_finish_date DESC;
  ```

**Đặt lịch hằng đêm (2:00)** bằng Task Scheduler, chạy với tài khoản quản trị:

```bat
schtasks /Create /TN "ichiE backup" /SC DAILY /ST 02:00 /RU SYSTEM /TR "powershell -NoProfile -ExecutionPolicy Bypass -File D:\sites\scripts\backup-db.ps1 -Database IchiEShopDb -UploadsDir D:\sites\ichie-api\wwwroot\uploads -UploadsOutDir D:\ichie-backup -Keep 14"
```

Mất tối đa 1 ngày dữ liệu nếu máy hỏng (sao lưu đầy đủ mỗi ngày). Muốn ít hơn: chuyển DB sang `FULL` recovery và
thêm sao lưu log định kỳ — chưa làm trong phạm vi đồ án.

### 7.2. Khôi phục

**Kiểm tra một bản sao lưu** (không đụng DB thật — nên làm định kỳ):

```powershell
.\restore-db.ps1 -BackupFile "D:\ichie-backup\IchiEShopDb-20261015-020000.bak" -Database IchiEShopDb_KiemTra
```

**Khôi phục thật** sau sự cố:

1. Dừng site API (IIS Manager → Stop, hoặc đặt file `app_offline.htm` vào thư mục site).
2. ```powershell
   .\restore-db.ps1 -BackupFile "D:\ichie-backup\IchiEShopDb-….bak" -Database IchiEShopDb -Force `
                    -UploadsZip "D:\ichie-backup\uploads-….zip" -UploadsDir D:\sites\ichie-api\wwwroot\uploads
   ```
   `-Force` ngắt mọi kết nối đang mở (`SINGLE_USER WITH ROLLBACK IMMEDIATE`) rồi khôi phục đè.
3. Bật lại site API. Nếu bản sao lưu cũ hơn phiên bản code đang chạy, migration còn thiếu tự áp dụng khi API khởi động.
4. Người dùng đăng nhập sau thời điểm sao lưu có thể phải đăng nhập lại (dấu bảo mật trong DB đã quay về cũ).

Script đã được chạy thử trên máy dev (15/10/2026): sao lưu `IchiEShopDb_Code` → khôi phục sang tên mới → số sản phẩm/đơn/
tài khoản khớp bản gốc; file vật lý được đổi tên, không giẫm lên DB gốc; chạy lại không `-Force` bị chặn; file ảnh xóa đi
được khôi phục từ `.zip`.

## 8. Giới hạn đã biết khi triển khai

| Vấn đề | Ảnh hưởng | Hướng làm nếu cần |
|---|---|---|
| Thư chỉ gửi thật khi khai báo máy chủ SMTP | Để trống `Email__Smtp__Host` thì thư (đơn hàng, quên mật khẩu) chỉ ghi file HTML vào `mail-outbox` | Khai báo SMTP theo §4.1b (vd Gmail + mật khẩu ứng dụng) |
| Giỏ hàng lưu trong cookie mã hóa bằng khóa Data Protection của MVC | Mất/đổi khóa (pool không "Load User Profile", chuyển máy) → giỏ đang có của khách thành trống (cũng như phải đăng nhập lại) | Bật **Load User Profile** (§5); nhiều máy MVC thì `AddDataProtection().PersistKeysTo…` vào nơi dùng chung |
| Ảnh tải lên lưu trên đĩa API | Không chạy được nhiều máy API | Đổi `IFileStorage` sang Azure Blob/S3 |
| Khóa Data Protection theo profile pool | Nhiều máy MVC không dùng chung cookie | `AddDataProtection().PersistKeysTo…` vào thư mục/Redis dùng chung |
| VNPay mới chạy môi trường thử (sandbox); MoMo vẫn ghi nhận tay | Chưa nhận tiền thật; đơn MoMo do admin xác nhận "đã thanh toán" | Ký hợp đồng với VNPay rồi đổi `VnPay__PaymentUrl` + khóa thật (§4.1e); MoMo tích hợp khi có tài khoản thử nghiệm |
| Giới hạn tần suất (rate limit) đặt ở MVC — gọi thẳng `/api/...` công khai không bị giới hạn **(xử lý bằng Cloudflare §11: Tunnel chỉ mở `/uploads` của API)** | Có thể bị spam form ký gửi/gửi bài/liên hệ bằng cách gọi thẳng API | Chỉ mở công khai `https://api.ichie.vn/uploads/*` (ảnh); chặn `/api/*` từ Internet bằng IIS IP and Domain Restrictions / URL Rewrite, chỉ cho máy MVC gọi (`ApiBaseUrl` dùng địa chỉ nội bộ) |

## 9. Cập nhật phiên bản mới

1. Chạy `backup-db.ps1` (bắt buộc trước mỗi lần cập nhật).
2. Đặt `app_offline.htm` vào cả hai thư mục site (IIS tự dừng ứng dụng, khách thấy trang bảo trì).
3. Chép đè nội dung publish mới — **giữ nguyên** `wwwroot\uploads`, `logs`, `web.config` (nếu đã chỉnh biến môi trường).
4. Xóa `app_offline.htm` của API trước → API khởi động, tự áp migration mới → kiểm `api/products?pageSize=1`.
5. Xóa `app_offline.htm` của MVC.
6. Nếu bản cập nhật có thay đổi đăng nhập/bảo mật (vd Sprint C3 thêm dấu bảo mật vào token): mọi người phải đăng nhập lại một lần — bình thường.

## 10. Danh sách kiểm sau triển khai

- [ ] `https://api.ichie.vn/swagger` trả **404** (Production tắt Swagger).
- [ ] Trang chủ, danh sách, chi tiết sản phẩm hiện đủ ảnh (ảnh seed + ảnh tải lên).
- [ ] Đăng nhập admin bằng **mật khẩu mới**; `admin/Admin@123` không còn vào được.
- [ ] Tài khoản `khach` đã khóa.
- [ ] Đặt thử 1 đơn → Admin thấy đơn, đổi trạng thái được → hủy đơn thử → tồn kho trả lại.
- [ ] Tải 1 ảnh sản phẩm ở Admin → hiện đúng ở trang khách → xóa ảnh thử.
- [ ] `logs\ichie-YYYYMMDD.log` có ghi; không có lỗi `Fatal`.
- [ ] Chạy tay `backup-db.ps1` một lần, thấy `.bak` + `.zip`; tác vụ lịch đã tạo.

## 11. Đặt site sau Cloudflare (khuyến nghị)

> **Lưu ý:** "1.1.1.1" là DNS/WARP của Cloudflare cho **người dùng** (duyệt web riêng tư hơn), **không** bảo vệ website.
> Thứ cần dùng là Cloudflare cho website (gói **Free** đủ cho đồ án): tên miền trỏ về Cloudflare, mọi truy cập đi qua
> Cloudflare trước khi tới máy chủ → HTTPS miễn phí, chống DDoS, tường lửa WAF, chặn bot, giới hạn tần suất, ẩn IP máy chủ.

### 11.1. Mô hình

```
Khách ──HTTPS──► Cloudflare (WAF, bot, rate limit, cache ảnh) ──Tunnel (mã hóa, máy chủ không mở cổng)──► máy chủ
                                                                   ├─ ichie.vn      → Web MVC  http://localhost:5200
                                                                   └─ api.ichie.vn  → CHỈ /uploads/* qua Gateway :5100
Web MVC ──http://localhost:5100 (nội bộ)──► API Gateway ──http://localhost:5110──► Core API ──► SQL Server
```

- **Cách A — Cloudflare Tunnel (khuyến nghị):** cài `cloudflared` trên máy chủ, nó tự kết nối ra Cloudflare. Máy chủ **không
  mở cổng 80/443 nào** ra Internet, IP thật không lộ, không cần chứng chỉ SSL trên máy chủ.
- **Cách B — DNS proxied + mở cổng 443:** dùng khi không cài được cloudflared. Bắt buộc chạy
  `deploy/cloudflare-firewall.ps1` để chỉ Cloudflare vào được cổng web, và cài chứng chỉ Origin của Cloudflare vào IIS.

### 11.2. Cấu hình ứng dụng (đã có trong code)

| App | Biến môi trường | Giá trị |
|---|---|---|
| Web MVC | `ReverseProxy__Mode` | `Cloudflare` |
| Web MVC | `ApiBaseUrl` | `http://localhost:5100` — gọi Gateway **nội bộ**, không vòng qua Cloudflare |
| API Gateway | `ReverseProxy__Mode` | `Cloudflare` — Gateway sửa IP/giao thức trước rồi mới chuyển tiếp, Core API thấy `https` + IP khách thật |
| Web API | `ReverseProxy__Mode` | `Cloudflare` |
| Web API | `App__SelfUrl` | `https://api.ichie.vn` (URL ảnh tải lên trình duyệt sẽ mở) |
| Web API | `App__PublicUrl` | `https://ichie.vn` |

**Vì sao bắt buộc `ReverseProxy__Mode=Cloudflare`:** sau Cloudflare, mọi request đến máy chủ mang IP của Cloudflare. Giới hạn
tần suất của web (8 lần/phút cho form, 10 lần/phút cho đăng nhập) đếm theo IP, nên nếu quên bước này **tất cả khách bị gộp
làm một** — vài người gửi form là cả shop bị chặn 1 phút. Bật lên thì app đọc IP thật từ header `CF-Connecting-IP`, **chỉ khi**
request đến từ dải IP Cloudflare (22 dải, `BuildingBlocks/IchiEShop.ServiceDefaults/ReverseProxy`, đối chiếu với cloudflare.com/ips ngày
16/10/2026) hoặc từ chính máy (cloudflared). Request từ nơi khác tự gắn header này bị bỏ qua. Cloudflare thêm dải mới thì
khai ở `ReverseProxy__ExtraTrustedNetworks__0`… không cần sửa code.

Khi chạy thật (không phải Development), cookie đăng nhập / giỏ hàng / chống CSRF luôn có cờ `Secure` (chỉ gửi qua HTTPS) —
vì vậy **phải** truy cập bằng `https://`; chạy thử bản Production qua `http://` thì sẽ không đăng nhập được.
Ở chế độ `Cloudflare`, app đặt cổng HTTPS = 443 cho bước tự chuyển hướng (app chỉ nghe http nội bộ nên không tự biết cổng
này): khách gõ `http://ichie.vn` nhận **307 → `https://`** thay vì lỗi 500 như trước 21/10/2026. Mở thẳng
`http://localhost:5200` bản Production trên máy chủ thì vẫn lỗi (cookie `Secure`) — bình thường, chỉ dùng qua Cloudflare.

Đã kiểm trên máy dev (16/10/2026, giả lập request đi qua Tunnel): khách A gửi 9 lần → lần 9 bị 429, khách B cùng lúc vẫn 200;
`X-Forwarded-Proto: https` được nhận (cookie có `Secure`); ở chế độ thường, tự đổi `CF-Connecting-IP` mỗi lần vẫn bị chặn ở
lần 9 (không lách được). Test: `ReverseProxyTests`.

### 11.3. Các bước trên trang Cloudflare

**Bước 1 — Thêm tên miền.** dash.cloudflare.com → *Add a domain* → nhập `ichie.vn` → gói **Free** → Cloudflare cho 2
nameserver → vào trang quản lý tên miền (nơi mua tên miền) thay nameserver → chờ trạng thái **Active** (vài phút đến 24 giờ).

**Bước 2 — Tạo Tunnel (cách A).**
1. *Zero Trust* → *Networks* → *Tunnels* → *Create a tunnel* → loại **Cloudflared** → đặt tên `ichie-shop`.
2. Chọn *Windows* → chạy lệnh cài đặt Cloudflare hiện ra (dạng `cloudflared.exe service install <token>`) bằng PowerShell
   quyền quản trị trên máy chủ. Trạng thái tunnel chuyển **Healthy**.
3. Tab *Public Hostname* → thêm:
   | Subdomain | Domain | Path | Service |
   |---|---|---|---|
   | *(trống)* | ichie.vn | *(trống)* | `HTTP` `localhost:5200` |
   | www | ichie.vn | *(trống)* | `HTTP` `localhost:5200` |
   | api | ichie.vn | `^/uploads/` | `HTTP` `localhost:5100` |
   Cloudflare tự tạo bản ghi DNS. Đường `/api`, `/swagger` của `api.ichie.vn` không khai nên trả 404 từ Internet.
4. Muốn quản lý bằng file thay vì trên web: xem `deploy/cloudflared/config.example.yml`.
5. Trong IIS chỉ cần binding `http` trên `localhost` (5200 MVC, 5100 Gateway, 5110 Core API); **không** mở cổng nào trên Windows Firewall.

**Bước 3 — SSL/TLS.** *SSL/TLS* → *Overview* → **Full (strict)**. *Edge Certificates* → bật **Always Use HTTPS**,
**Automatic HTTPS Rewrites**, *Minimum TLS Version* = **TLS 1.2**. Không bật *HSTS Preload* (app đã tự gửi HSTS ở Production).

**Bước 4 — Tường lửa (WAF).** *Security* → *WAF*:
- *Managed rules*: bật **Cloudflare Free Managed Ruleset** (thường bật sẵn).
- *Custom rules* (gói Free được 5 luật):
  | Tên | Biểu thức (Edit expression) | Hành động |
  |---|---|---|
  | API chỉ cho ảnh | `(http.host eq "api.ichie.vn" and not starts_with(http.request.uri.path, "/uploads/"))` | Block |
  | Uploads chỉ là ảnh | `(starts_with(http.request.uri.path, "/uploads/") and not (ends_with(http.request.uri.path, ".jpg") or ends_with(http.request.uri.path, ".png") or ends_with(http.request.uri.path, ".webp")))` | Block |
  | Admin thử thách | `(starts_with(http.request.uri.path, "/Admin"))` | Managed Challenge *(bỏ qua nếu dùng Access ở bước 7)* |

**Bước 5 — Giới hạn tần suất.** *Security* → *WAF* → *Rate limiting rules* (gói Free: 1 luật, chu kỳ 10 giây):
- Biểu thức: `(http.request.method eq "POST" and (http.request.uri.path in {"/Auth/Login" "/Admin/Login" "/Auth/ForgotPassword" "/Auth/Register" "/Home/TrackOrder"}))`
- Đếm theo *IP* · **5 request / 10 giây** · hành động **Block** 10 giây.
- Giới hạn của chính app (§11.2) vẫn chạy phía sau — luật này chặn sớm từ Cloudflare để máy chủ không phải xử lý.

**Bước 6 — Bot và mức bảo mật.** *Security* → *Bots* → bật **Bot Fight Mode**. *Security* → *Settings* →
*Security Level* = **Medium**; khi bị tấn công thì bật tạm **I'm Under Attack Mode**.

**Bước 7 — Bảo vệ trang Admin bằng Cloudflare Access (rất nên làm, miễn phí ≤ 50 người).** *Zero Trust* → *Access* →
*Applications* → *Add* → *Self-hosted* → Domain `ichie.vn`, Path `Admin` → Policy *Allow* → *Include: Emails* = email của chủ
shop và nhân viên → Login method **One-time PIN**. Từ đó muốn mở `/Admin` phải nhập mã gửi về email trước, rồi mới tới trang
đăng nhập của shop — mật khẩu admin có lộ cũng chưa vào được.

**Bước 8 — Bộ nhớ đệm.** *Caching* → *Cache Rules*:
- **Bypass cache**: `(starts_with(http.request.uri.path, "/Admin") or starts_with(http.request.uri.path, "/Account") or starts_with(http.request.uri.path, "/Cart") or starts_with(http.request.uri.path, "/Checkout") or starts_with(http.request.uri.path, "/Auth") or starts_with(http.request.uri.path, "/Home/TrackOrder"))` — trang chứa dữ liệu riêng từng người, **tuyệt đối không cache**.
- **Eligible for cache**, Edge TTL 1 ngày: `(starts_with(http.request.uri.path, "/assets/") or starts_with(http.request.uri.path, "/uploads/"))`.
- Không bật *Cache Everything* cho toàn site.

**Bước 9 (tùy chọn) — Turnstile.** Nếu form đăng ký/liên hệ/ký gửi bị spam bằng bot: tạo widget Turnstile (CAPTCHA miễn phí)
rồi gắn vào các form — cần thêm code (chưa làm).

### 11.3b. Chạy thử nhanh khi chưa có tên miền (Quick Tunnel)

Cloudflare cho mở tạm một link `https://<chữ-ngẫu-nhiên>.trycloudflare.com` mà không cần tên miền hay đăng nhập —
dùng để cho người khác xem thử. Đã chạy ngày 21/10/2026 trên máy dev:

1. Cài cloudflared: `winget install --id Cloudflare.cloudflared`.
2. Chạy Core API (`localhost:5110`) và Gateway (`localhost:5100`) như thường — **không** mở ra ngoài — và MVC ở chế độ chạy thật sau Cloudflare:
   `dotnet run --project src/IchiEShop.WebMvc --no-launch-profile --urls http://localhost:5200 --environment Production --ReverseProxy:Mode=Cloudflare`.
3. `cloudflared tunnel --no-autoupdate --url http://localhost:5200` → link in ra trong log (dòng `trycloudflare.com`).

Trước khi mở link: **khóa tài khoản `khach`** và **đổi mật khẩu admin** (mật khẩu mẫu ở README ai cũng biết).

Đã kiểm qua link: trang chủ 200, `server: cloudflare`, đủ header bảo mật (HSTS, nosniff, X-Frame-Options); `http://` → 307
`https://`; `/api/products` và `/swagger` → 404 (API không lộ); tra đơn 9 lần liên tục → 8 lần 200, lần 9 bị **429**; tự gắn
header `CF-Connecting-IP` giả → Cloudflare chặn luôn (403, error 1000) nên không giả được IP.

Giới hạn: link **đổi mỗi lần chạy lại**, chỉ sống khi máy và 2 server còn chạy; không có WAF / rate limit / Access của
Cloudflare (chỉ có giới hạn của app); ảnh **tải lên** nằm ở API nên người ở xa không xem được (ảnh mẫu trong `/assets` vẫn
hiện). Dừng: tắt tiến trình cloudflared. Không dùng cách này cho bán hàng thật — làm đủ §11.3 khi có tên miền.

### 11.4. Kiểm sau khi bật Cloudflare

- [ ] `curl -I https://ichie.vn` có dòng `server: cloudflare`; `http://ichie.vn` tự chuyển sang `https://`.
- [ ] `https://api.ichie.vn/api/products` và `/swagger` → **403/404**; ảnh `https://api.ichie.vn/uploads/...` vẫn hiện.
- [ ] Vào thẳng IP thật của máy chủ (cách B) → không kết nối được.
- [ ] Mở `/Admin` → Cloudflare hỏi mã email (bước 7) rồi mới tới trang đăng nhập.
- [ ] Đăng nhập, thêm giỏ, đặt hàng chạy bình thường (cookie `Secure` qua HTTPS).
- [ ] Gửi form tra đơn 10 lần liên tục → bị chặn; một máy khác vẫn gửi được (giới hạn tính theo từng người, không gộp).
- [ ] Log `logs\ichie-*.log` ghi IP thật của khách, không phải IP Cloudflare.

## 12. Chạy cả cụm trên máy ảo Azure (Azure for Students)

Bản công khai để demo / bảo vệ: `https://ichie-shop.eastasia.cloudapp.azure.com` (dựng 12/12/2026, dự kiến chạy tới 31/01/2027).

| Mục | Giá trị |
|---|---|
| Resource group / máy ảo | `ichie-rg` / `ichie-shop` — Ubuntu 24.04, `Standard_B2als_v2` (2 CPU, 4 GB RAM), ổ 30 GB Standard SSD, thêm 4 GB swap |
| Vùng | **East Asia**. Gói sinh viên chỉ cho: eastasia, japaneast, centralindia, uaenorth, indiasouthcentral (Southeast Asia bị chặn) |
| Chi phí | khoảng 0,0526 USD/giờ tiền máy, cộng ổ đĩa và IP ≈ 45 USD/tháng (ước tính), trừ vào 100 USD credit |
| Cổng mở | 22 (chỉ khóa SSH), 80, 443 |

**Mô hình:** Internet → Caddy (HTTPS tự động, Let's Encrypt) → Web MVC → Gateway → các service. SQL Server, RabbitMQ, Mailpit,
Gateway chỉ nghe ở `127.0.0.1` của máy ảo. `/uploads/*` đi Caddy → Gateway để xem ảnh tải lên; `/api` không mở ra ngoài.
File: `deploy/azure/docker-compose.azure.yml` (lớp phủ lên `docker-compose.yml`) và `deploy/azure/Caddyfile`.

**Các bước dựng lại từ đầu:**

1. Tạo máy ảo (Azure Cloud Shell, Bash):
   ```bash
   az group create -n ichie-rg -l eastasia
   az vm create -g ichie-rg -n ichie-shop --image Ubuntu2404 --size Standard_B2als_v2 --admin-username ichie \
     --ssh-key-values "<khóa công khai>" --storage-sku StandardSSD_LRS --public-ip-sku Standard \
     --public-ip-address-dns-name ichie-shop --nsg-rule SSH
   az vm open-port -g ichie-rg -n ichie-shop --port 80,443 --priority 900
   ```
2. Cài Docker Engine từ kho chính thức của Docker, thêm 4 GB swap.
3. Chép `docker-compose.yml` và `deploy/azure/` vào `~/ichie`. Build image trên máy dev rồi chép lên (máy ảo yếu, không build ở đó):
   ```bash
   docker compose build
   docker save ichie-mvc ichie-core ichie-identity ichie-catalog ichie-inventory ichie-gateway | gzip -1 | ssh ichie@<ip> 'gunzip | docker load'
   ```
4. Tạo `~/ichie/.env` (quyền 600): mật khẩu SQL/RabbitMQ và `JWT_SIGNING_KEY` **sinh mới**, không dùng chung với máy dev
   (`docker run --rm ichie-identity IchiEShop.Identity.Api.dll --generate-signing-key`), `SHOP_DOMAIN`,
   `SHOP_PUBLIC_URL`, `COMPOSE_FILE=docker-compose.yml:deploy/azure/docker-compose.azure.yml`, và các khóa bên ngoài
   (`SMTP_*`, `GOOGLE_CLIENT_ID`, `FACEBOOK_APP_ID`, `VNPAY_*`, `SEPAY_*`; khóa trợ lý AI nhập bằng `deploy/azure/set-ai-key.sh`, xem §4.1j).
5. `docker compose up -d --no-build` — **web chưa mở ra ngoài**. Đổi mật khẩu `admin` và khóa `khach` (mật khẩu mẫu có trong README).
6. Mở ra Internet: `docker compose --profile public up -d --no-build`.

**Vận hành** (SSH `ichie@ichie-shop.eastasia.cloudapp.azure.com`, thư mục `~/ichie`):

- Cập nhật phiên bản: build trên máy dev → chép image như bước 3 → `docker compose --profile public up -d --no-build`.
  Trong lúc Core/Identity khởi động lại, API trả 502; service lên xong thì Gateway tự gọi được sau vài giây, **không cần**
  `docker compose restart gateway` (Gateway mới từ PR #86 đã lên Azure 13/12/2026; xem bẫy 89 trong `docs/ban-giao-ui-mvc.md`).
  `docker-compose.yml` có đổi thì chép lên trước.
- Xem log: `docker compose logs --tail 100 core`. Xem Mailpit / RabbitMQ: `ssh -L 5081:localhost:5080 -L 15673:localhost:15672 ichie@…`
  rồi mở `localhost:5081`, `localhost:15673` trên máy mình.
- Tạm dừng để đỡ tốn credit: `az vm deallocate -g ichie-rg -n ichie-shop` (chỉ tắt bên trong Ubuntu thì **vẫn tính tiền máy**);
  bật lại: `az vm start -g ichie-rg -n ichie-shop`. Tên miền giữ nguyên, các container tự chạy lại.
- **Xong bảo vệ thì xóa hẳn:** `az group delete -n ichie-rg` (mất cả CSDL trên máy ảo).

**Phải khai báo tên miền mới ở nhà cung cấp:** Google (*Authorized JavaScript origins*), Facebook (*Miền được phép cho JavaScript
SDK*, *Miền ứng dụng*, *URL trang web*). VNPay, ZaloPay, SePay không cần: địa chỉ quay về gửi kèm từng giao dịch.
