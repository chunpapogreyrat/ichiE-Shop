# BÀN GIAO — ichiE Shop (Web API .NET 10 + MVC)

> Cập nhật: 2026-09-29 · `main` = `b036cc3` (đã gồm PR #1–#10: Sprint A + Sprint B1 + B2 + B3) · Nhánh đang làm: `feature/sprint-b4-product-images` (xong **B4 upload/quản lý ảnh sản phẩm**) · Người bàn giao: 01 (Claude)
> Đọc kèm: `docs/hien-phap-code.md` (Mục 6/7/8/9) · Đề cương ĐATN `docs/de-cuong/De_Cuong_Do_An_Tot_Nghiep_ichiE_Shop.docx` · Báo cáo ĐA CNPM `docs/de-cuong/DoAnMonHoc_ichiE_Shop.docx` · `ichiE_Shop_API/README.md` · `ichiE_Shop_API/docs/doi-chieu-de-cuong.md`

---

## 0. Tóm tắt cho người nhận (đọc trước)

- **Đã xong:** toàn bộ 15 trang khách + 13 trang admin (+ `admin/index.html` chỉ là trang chuyển hướng) của thiết kế tĩnh đã chạy trên MVC với dữ liệu thật; Web API 16 controller (~70 endpoint); **195/195 test pass** (162 unit + 33 integration); build 0 warning. Chi tiết §3–§4.
- **Chưa khớp đề cương:** 0/7 FR của đề cương ĐATN (tất cả 7 FR bắt buộc đã đủ) và 4/13 FR của báo cáo ĐA CNPM mới đạt **một phần** — thiếu banner, xác nhận thanh toán, báo cáo bán chạy/tồn kho. (Quên mật khẩu ở B1, lọc thương hiệu/series/trạng thái ở B2, phí vận chuyển theo phương thức ở B3, upload/quản lý ảnh sản phẩm ở B4 đã xong.) Chi tiết §6.
- **Sprint A (vá rủi ro bảo mật) đã xong** trên nhánh `feature/security-sprint-a`: tra đơn theo mã không còn lộ thông tin khách, đánh giá cần đăng nhập + đã mua, khóa JWT ra khỏi repo (**phải tự cấu hình `Jwt:Key`, xem README**), phiên MVC hết hạn cùng token và tự đưa về đăng nhập. Chi tiết §5. Còn mở: R5–R8, R10 (làm ở Sprint B/C).
- **Sprint B đã bắt đầu — B1 xong:** quên/đặt lại mật khẩu chạy thật (email **giả lập** ghi ra file `src/IchiEShop.WebApi/mail-outbox/`, liên kết dùng 1 lần, hết hạn 60 phút) và lỗi Identity đã Việt hóa. Chi tiết §4.4. B2 xong: lọc thương hiệu/series/trạng thái + toàn bộ lọc/sort/phân trang trang Sản phẩm chuyển hẳn sang server, sửa xong R10 (trước đây tải 100 SP rồi lọc bằng JS phía client). Chi tiết §4.5. B3 xong: phí vận chuyển tính theo phương thức đã chọn (tiêu chuẩn 30k, miễn phí ≥500k; hỏa tốc 55k, không bao giờ miễn phí) — sửa xong R5 (trước đây chọn hỏa tốc vẫn bị tính như tiêu chuẩn). Chi tiết §4.6. B4 xong: admin tải/xóa/đặt ảnh chính cho sản phẩm thật (trước đây form chỉ hiện ảnh seed, không sửa được) — hoàn tất FR-07 phần sản phẩm. Chi tiết §4.7. Còn lại B5–B7 (form cộng đồng dùng chung hạ tầng upload này CHƯA làm — xem R15).
- **Việc kế tiếp:** làm theo lộ trình Sprint A → B → C → D ở §7 (A = vá rủi ro, B = đóng khoảng trống đề cương ĐATN, C = khớp báo cáo CNPM, D = minh chứng bảo vệ).
- **Cần chủ dự án quyết:** 5 điểm ở §8 (47 file web tĩnh, phạm vi FR báo cáo CNPM, cách gửi mail, vai trò, nhánh lạ).

---

## 1. Nhiệm vụ & tiêu chí nghiệm thu

1. **Giai đoạn 1 — Port giao diện (ĐÃ XONG):** chuyển thiết kế tĩnh `E:\ichiE_Shop\*.html` + `admin\*.html` sang Razor/MVC ở `ichiE_Shop_API\src\IchiEShop.WebMvc` — **bê nguyên markup + class BEM + token CSS + hiệu ứng**, chỉ thay dữ liệu giả bằng **dữ liệu thật từ DB qua API**. Không bịa giao diện, không inline style.
2. **Giai đoạn 2 — Hoàn thiện theo đề cương (ĐANG LÀM):** tiêu chí nghiệm thu từ nay là **các mã FR/NFR** trong đề cương ĐATN (FR-01…FR-07) và báo cáo ĐA CNPM (FR-01…FR-13, NFR-01…NFR-08), không còn là "đủ trang". Mọi việc mới phải gắn với một mã yêu cầu (xem §6, §7).

---

## 2. Tiến độ tổng quan (đo thật 2026-09-24)

| Hạng mục | Trạng thái |
|---|---|
| Chrome dùng chung (`_Layout`, `_AdminLayout`) | ✅ 2/2 |
| Trang khách (public + tài khoản) | ✅ 15/15 (index, products, detail, cart, checkout, order-success, auth, community, post, 404, about, contact, profile, order-history, order-detail) |
| Trang admin | ✅ 13/13 (toàn bộ `admin/*.html`) |
| Web API | 16 controller, ~70 endpoint; envelope `ApiResponse<T>`, middleware lỗi, JWT, CORS hẹp, lockout |
| Test | ✅ 195/195 — unit 162 (Coupon 13, Review 13, Product 13, ProductImage 15, ShippingFee 16, CategorySupplier 12, OrderAccess 11, CsvBuilder 9, AddressWishlistCoupon 9, Dashboard 8, Contact 7, OrderCancel 7, Consignment 6, Revenue 6, AccountRecovery 15, VietnameseIdentityErrorDescriber 2) + integration 33 (gồm 3 ca khởi động thiếu/yếu khóa JWT, 3 ca quên/đặt lại mật khẩu, 1 ca lỗi mật khẩu tiếng Việt, 3 ca lọc/phân trang/facets sản phẩm, 1 ca đặt hàng hỏa tốc, 3 ca vòng đời ảnh sản phẩm) |
| Đề cương ĐATN (FR-01…07) | ✅ 7/7 đủ — **hết FR bắt buộc còn thiếu** |
| Báo cáo ĐA CNPM (FR-01…13) | ✅ 9 đủ · ⚠️ 4 một phần (FR-08, 09 [bài viết/ký gửi — xem R15], 12, 13) |
| NFR | ⚠️ NFR-03 responsive chưa test có hệ thống trên MVC · ❌ NFR-07 sao lưu DB chưa có kế hoạch |
| Tài liệu bảo vệ | ⚠️ `README.md` và `doi-chieu-de-cuong.md` **dừng ở 19/09** (ghi 36 test, thiếu ~10 chức năng mới) |

Ranh giới "đụng backend": đợt Account (Profile), Danh mục/NCC/Tài khoản, Doanh thu, Tài khoản khách **có thêm API/Service** (chỉ Application/Services/WebApi, không đụng Entity/Migration). Đợt Dashboard/Products/Orders/Coupon/Blog/2nd/Liên hệ/Đăng nhập & Hồ sơ admin **chỉ đổi UI** (backend có sẵn).

---

## 3. Đã làm

### 3.1 Commit theo đợt

| Commit | PR | Nội dung |
|---|---|---|
| `b6ceab0` | #1 | Web API .NET 10 (Clean Architecture) + MVC client ban đầu + test |
| `eccc72a` | #2 | Chrome + Home + Products + Cart-drawer + Cart/Index |
| `0dc60fb` | #2 | Checkout/Index + Checkout/Success |
| `b4afbe2` | #2 | Auth/Login (double-slider gộp 1 trang) |
| `037d91b` | #2 | Community/Index + Community/Post |
| `0afda03` | #2 | Home/About + Home/Contact (3 tab, 3 API submit thật) |
| `7fae2a4` | #2 | Account/Profile + MyOrders + OrderDetail (+ API cập nhật hồ sơ, đổi mật khẩu) |
| `fe2008d` | #2 | Admin/Dashboard + Products (modal CRUD) + Orders |
| `a237166` | #2 | Admin/Coupons (modal CRUD) + Blog + Consignment + Contact; JS modal vào `_AdminLayout`, `_AdminPagination` dùng chung |
| `1c75081` | #3 | Admin/Categories + Suppliers + Users (kèm API ghi mới, `api/users`), sửa lỗi `UnitOfWork.Dispose` |
| `d009b9d` | #4 | Admin/Revenue + `api/revenue` |
| `558c50c` | #5 | Admin/Login (`/Admin/Login`) + Admin/Profile + dropdown topbar; tách `CookieSignInService` |
| `2ea8cea` | *chưa push* | Khách tự hủy đơn `PUT api/orders/{code}/cancel` + hoàn kho |
| `2e80774` | *chưa push* | API sổ địa chỉ, yêu thích, voucher khả dụng + test |
| `1e55787` | *chưa push* | UI sổ địa chỉ/yêu thích/voucher ở Profile, Checkout, tim trên card |
| `732182b` | *chưa push* | `api/dashboard` + `api/dashboard/notifications` (số liệu Dashboard, chuông thông báo) + test |
| *(mới)* | *chưa push* | Dashboard bám thiết kế gốc, chuông thông báo ở topbar, nút "Xuất file" (CSV) cho 10 trang quản lý |
| `148a27d` | *chưa push* | **Sprint A1** — tra đơn theo mã cần chủ đơn/Staff/đúng SĐT; `userId` khi đặt hàng lấy từ token; mã đơn 6 số ngẫu nhiên |
| `809b3ab` | *chưa push* | **Sprint A2** — đánh giá cần đăng nhập + đã mua & nhận hàng + 1 lần/sản phẩm |
| *(mới)* | *chưa push* | **Sprint A3–A5** — khóa JWT ra khỏi repo (user-secrets), phiên MVC hết hạn cùng token + tự đăng xuất khi API trả 401, CSRF cho đăng xuất, xóa file rác |
| `cdb805c` | ✅ đã merge (PR #8) | **Sprint B1 + D6** — quên/đặt lại mật khẩu (API + email giả lập + trang đặt lại), Việt hóa lỗi Identity, test tích hợp chạy tuần tự để hết lỗi Serilog chập chờn |
| *(mới)* | *chưa push* | **Sprint B2** — lọc thương hiệu/series/trạng thái + `api/products/facets`; lọc/sort/phân trang trang Sản phẩm chuyển hẳn sang server (partial `_ProductGrid` + AJAX, không còn tải 100 SP về lọc bằng JS) |
| *(mới)* | *chưa push* | **Sprint B3** — `Application/Common/ShippingMethods` (nguồn chân lý duy nhất, dùng cả ở `OrderService` lẫn `CheckoutController`); phí vận chuyển tính theo phương thức đã chọn thay vì luôn theo tiêu chuẩn; trang Thanh toán xem trước cập nhật tức thì khi đổi phương thức |
| *(mới)* | *chưa push* | **Sprint B4** — `IFileStorage`/`LocalFileStorage` (lưu vào `WebApi/wwwroot/uploads/`, phục vụ qua `UseStaticFiles`), `api/products/{id}/images` (tải lên/xóa/đặt ảnh chính), gallery ảnh thật trong modal Sửa sản phẩm; helper `ImageUrl.Resolve` dùng chung ở 12 view để URL ảnh tuyệt đối (API, khác origin) và tương đối (ảnh seed, cùng origin) không bị lẫn |

### 3.2 Chrome dùng chung — `_Layout.cshtml`
- Khôi phục đủ chrome của các trang tĩnh: `scroll-progress`, `announce-bar`, `search-suggest`.
- **BEST SELLER** ở nav-rail: `NavDataService` (cache 10', top 5 theo `SoldCount` thật).
- Nút giỏ `#openCart` + `#cartBadge` mở cart-drawer (thay link thẳng `/Cart`).
- `ViewData["MainClass"]` gắn class trang vào `<main>` (pattern `.main.<page>-page`).
- `asp-append-version` cho `main.js`/`enhance.js` (cache-bust — xem §9 bẫy #3).
- Token CSRF ẩn dùng chung `#cartAntiForgeryForm`; `<body data-auth="1|0">` cho JS biết trạng thái đăng nhập.

### 3.3 Trang đã port (khách + admin)

| Trang tĩnh | View MVC | Data thật / điểm đáng chú ý |
|---|---|---|
| `index.html` | Home/Index | series-row (seed Icon 3 series), sale-carousel (`ProductStatus=="Sale"`); **hero banner vẫn là 3 ảnh tĩnh** (xem §6) |
| `products.html` | Products/Index | lấy `pageSize=100` rồi lọc/sort/phân trang **client-side**; lọc grade/tỉ lệ/khoảng giá (thiếu thương hiệu/series/trạng thái — §6) |
| `detail.html` | Products/Detail | gallery/tabs/review + sản phẩm tương tự |
| (drawer) | _Layout + main.js | giỏ đồng bộ session server qua AJAX, fly-to-cart, "Mua ngay"→Checkout |
| `cart.html` | Cart/Index | coupon thật (`api/coupons/validate`), gợi ý SP bán chạy thật |
| `checkout.html` | Checkout/Index | đặt hàng thật; điền sẵn địa chỉ mặc định + chọn nhanh từ sổ địa chỉ; nút "hỏa tốc 55k" **chỉ là nhãn** (§5) |
| `order-success.html` | Checkout/Success | đơn thật, tracker theo `OrderStatus` thật |
| `auth.html` | Auth/Login (Layout=null) | login/register AJAX thật, `UserName = Email`; "Quên mật khẩu" chạy thật: form gửi yêu cầu, liên kết trong email mở `/Auth/ResetPassword` (dùng lại chính ô "Quên mật khẩu" — không thêm giao diện) |
| `community.html` | Community/Index | hero/blog/chợ 2nd, lọc client-side |
| `post.html` | Community/Post | mục lục tự sinh, latest/topics/related thật |
| `404.html` | Shared/Error | sạch sẵn |
| `about.html` | Home/About | stats Sản phẩm/Danh mục thật từ `api/products` + `api/categories` |
| `contact.html` | Home/Contact | 3 tab AJAX thật: `api/contact`, `api/blog/submit`, `api/consignment/submit` |
| `profile.html` | Account/Profile | hồ sơ + đổi mật khẩu + **sổ địa chỉ, yêu thích, voucher khả dụng thật**; đã bỏ khối điểm thưởng/hạng (không có bảng loyalty) |
| `order-history.html` | Account/MyOrders | đơn thật `api/orders/mine`, lọc theo trạng thái; bỏ "Sắp xếp"/phân trang giả |
| `order-detail.html` | Account/OrderDetail | `.detail-tracker` 4 mốc theo `OrderStatus`; nút "Hủy đơn hàng" hủy thật khi `Pending` (hoàn kho) |
| `admin/dashboard.html` | Admin/Dashboard | **bám thiết kế gốc**: 4 thẻ (Doanh thu tháng — chỉ Admin, Đơn hàng mới, Sản phẩm còn bán, Khách hàng) + "Hiệu suất danh mục" + "Đơn gần đây"; toàn bộ số liệu thật từ `api/dashboard` (xem §4.3) |
| `admin/products.html` | Admin/Products | modal CRUD AJAX thật; **ảnh chỉ đọc, không thêm/sửa được** (§6) |
| `admin/orders.html` | Admin/Orders | danh sách/chi tiết/đổi trạng thái + timeline lịch sử; **chưa xác nhận thanh toán, chưa ghi người thao tác** (§5–§6) |
| `admin/coupons.html` | Admin/Coupons | modal CRUD thật |
| `admin/posts.html` | Admin/Blog | lọc trạng thái/nguồn/tìm kiếm; Duyệt & đăng / Từ chối; `@Model.Content` Razor-encode (chống XSS) |
| `admin/used-items.html` | Admin/Consignment | định giá & mở bán, từ chối, đánh dấu đã bán |
| `admin/contacts.html` | Admin/Contact | Bắt đầu xử lý / Đã xử lý / Mở lại; `Code` null ở seed → hiện `#Id` |
| `admin/categories.html` | Admin/Categories | modal CRUD; cột "Sản phẩm" là số thật; chặn xóa khi còn sản phẩm |
| `admin/suppliers.html` | Admin/Suppliers | modal CRUD; bỏ upload logo (không có cột logo) |
| `admin/users.html` | Admin/Users | chỉ Admin; lọc, tạo, đổi vai trò, khóa/mở khóa |
| `admin/revenue.html` | Admin/Revenue | doanh thu theo tháng từ đơn thật; chỉ Admin |
| `admin/login.html` | Admin/Login | chỉ Admin/Staff được tạo phiên; `returnUrl` chỉ nhận `/Admin/...` |
| `admin/profile.html` | Admin/Profile | hồ sơ + đổi mật khẩu qua modal; bỏ số liệu giả và "Hoạt động gần đây" |

### 3.4 Vá bảo mật đã làm
- `[ValidateAntiForgeryToken]` cho POST của Cart, Checkout, Auth Login/Register, Account, Wishlist, Admin (kể cả `POST /Auth/Logout`, `ForgotPassword`, `ResetPassword`).
- **Chặn stored XSS:** Community/Post chỉ `Html.Raw(Content)` khi `Source=="Team"`, bài cộng đồng luôn Razor-encode (đã test inject `<script>`); Admin/Blog/Detail luôn Razor-encode.
- Object-level ở `api/orders/mine`, `api/orders/{code}/cancel`, `api/addresses`, `api/wishlist` (luôn lọc theo `UserId` trong token).
- Chống open-redirect ở `/Admin/Login`; không cho tài khoản đang đăng nhập tự hạ quyền/tự khóa.
- **Quên mật khẩu (B1):** phản hồi luôn giống nhau dù email có hay không (chống dò tài khoản), tài khoản `Locked` không nhận thư, mỗi tài khoản chỉ được gửi lại sau 60 giây, token dùng 1 lần và chỉ hợp lệ với đúng tài khoản, địa chỉ website trong liên kết lấy từ cấu hình `App:PublicUrl` (không tin dữ liệu client), lỗi gửi thư không làm lộ tài khoản.

---

## 4. Ghi chú kỹ thuật theo khu vực

### 4.1 Trang khách
- Đổi id của form nếu main.js có hàm mock hijack submit (`#contactForm`→`#contactGeneralForm`, `#articleForm`→`#communityArticleForm`, `#sellForm`→`#contactSellForm`) — **giữ nguyên** mọi `name=` của input.
- Giữ nguyên `initContactTabs()`, `initProfileAccount()`, `initOrderHistoryTabs()` (dựa class/data-attribute, không đụng data giả).
- Pattern AJAX chung: controller trả `Json(new { success, message })`; CSRF bằng `@Html.AntiForgeryToken()` render tay trong từng `<form>`; fetch `application/x-www-form-urlencoded` + `X-Requested-With: XMLHttpRequest`.
- Upload ảnh ở form cộng đồng (`#articlePhotos`/`#sellPhotos`) — backend **chưa có** endpoint upload → chỉ đếm ảnh, không gửi server (sẽ dùng chung hạ tầng upload ở Sprint B4).
- **CSS trùng tên:** bản MVC chạy thật là `ichiE_Shop_API\...\WebMvc\wwwroot\assets\`. Bản ở root (`E:\ichiE_Shop\assets\`) thuộc workstream web tĩnh, chưa commit — **chỉ sửa và commit bản `wwwroot`**.
- **Không bịa dữ liệu, kể cả bố cục:** bỏ khối không có dữ liệu thật và sửa lưới CSS cho khớp (vd `.account-hero--dashboard{grid-template-columns:1fr}` khi bỏ khối điểm thưởng).
- **Ranh giới thêm API (đã cập nhật):** nếu **đề cương yêu cầu** và Entity đã có sẵn → dựng đủ Service/DTO/Controller + test (như Wishlist/Address/hủy đơn đã làm). Không dựng subsystem **ngoài đề cương** (loyalty, coupon theo khách…).
- Sau `location.reload()` ở Profile, tab đang mở được giữ qua `#hash` (main.js chỉ chuyển tab bằng click → mở lại ở sự kiện `load`).

### 4.2 Tài khoản khách (hủy đơn / sổ địa chỉ / yêu thích / voucher)
- **Tự hủy đơn:** `PUT api/orders/{code}/cancel` (Authorize) — chỉ đơn của chính mình (khác chủ/không tồn tại đều 404) và còn `Pending`; hoàn `StockQuantity`/`SoldCount` + lượt dùng coupon, ghi lịch sử. Admin hủy (`UpdateStatusAsync` → `Cancelled`) cũng hoàn kho; **đơn đã hủy không mở lại được**; tên trạng thái chuẩn hóa hoa/thường. Đơn khách vãng lai (không `UserId`) phải liên hệ shop.
- **Sổ địa chỉ:** `api/addresses` — tối đa 10; địa chỉ đầu tiên tự là mặc định; xóa mặc định → địa chỉ mới nhất còn lại lên thay. Entity không có cột "nhãn" (Nhà riêng/Văn phòng) → thẻ hiện tên người nhận. Tỉnh/Quận dùng cùng danh sách 4 giá trị như Checkout.
- **Yêu thích:** `api/wishlist` (`GET`, `GET ids`, `PUT {productId}` idempotent, `DELETE`), bỏ sản phẩm đã xóa mềm. Tim `.js-wish` qua partial `Shared/_CardQuick.cshtml` trên card Home/Products/Detail; `main.js initWishlist` đồng bộ `/Wishlist/Ids` + `/Wishlist/Toggle`; khách chưa đăng nhập → chuyển trang đăng nhập. `Controllers/WishlistController` (MVC) **cố ý không `[Authorize]`** để fetch nhận JSON `needLogin` thay vì HTML trang login.
- **Voucher khả dụng:** `GET api/coupons/available` (Authorize) — Active, chưa hết hạn, còn lượt; DTO gọn không lộ `UsedCount/UsageLimit`. Không có coupon gán riêng theo khách.

### 4.3 Admin
- **Dashboard (`api/dashboard`, Admin/Staff):** một lời gọi duy nhất trả về mọi số liệu. *Doanh thu tháng* = tổng đơn `Completed` của tháng hiện tại (dùng lại `RevenueService`), **chỉ Admin thấy** — Staff nhận `null` và thẻ bị ẩn (Staff còn 3 thẻ). *Đơn hàng mới* = đơn `Pending` (kèm "N đơn tạo hôm nay", theo ngày UTC). *Sản phẩm còn bán* = tồn kho > 0 (kèm "N mẫu sắp hết", ngưỡng `DashboardService.LowStockThreshold = 5`). *Khách hàng* = số tài khoản role `Customer` (kèm "+N trong 30 ngày"). *Hiệu suất danh mục* = % đơn (trừ đơn hủy) có chứa ít nhất một sản phẩm của danh mục → tổng các % có thể vượt 100 (đúng ý thiết kế: 72+54+46+33); thanh tiến trình đặt độ rộng bằng JS từ `data-progress` (không inline style). *Đơn gần đây* = 5 đơn mới nhất mọi trạng thái. Đã đối chiếu các số với DB thật.
- **Chuông thông báo (topbar):** `GET api/dashboard/notifications` (nhẹ) qua `Admin/Notifications/Summary`; chuông + chấm đỏ + menu 4 dòng: đơn `Pending`, liên hệ `New`, bài blog `Pending`, hàng 2nd `PendingPricing`, mỗi dòng dẫn tới danh sách đã lọc sẵn. JS trong `_AdminLayout` (một menu mở tại một thời điểm, cùng với menu hồ sơ). Lỗi mạng thì chuông giữ trạng thái ẩn, không chặn trang.
- **Nút "Xuất file":** ở 10 trang quản lý (Sản phẩm, Đơn hàng, Coupon, Blog, Hàng 2nd, Liên hệ, Danh mục, Nhà phân phối, Tài khoản, Doanh thu) — xuất **đúng bộ lọc đang áp dụng**, lấy toàn bộ các trang (API tối đa 100 dòng/trang, trần 20.000 dòng). Không có ở Dashboard/Hồ sơ/Đăng nhập (không phải danh sách). Logic chung: `Application/Common/CsvBuilder` (định dạng) + `WebMvc/Services/AdminExport` (lấy dữ liệu + trả file); mỗi controller chỉ thêm 1 action `Export`. **Định dạng:** UTF-8 có BOM, phân tách bằng **dấu chấm phẩy** (Excel máy đặt vùng Việt Nam mở đúng cột; Excel vùng Mỹ sẽ dồn 1 cột — dùng Data → Text to Columns hoặc Google Sheets), số không có dấu phân cách nghìn. **Chống CSV/formula injection:** ô văn bản bắt đầu bằng `= + - @` được thêm `'` phía trước (đã test end-to-end với liên hệ có tên `=HYPERLINK(...)`). Action Export thừa hưởng phân quyền của controller (Tài khoản/Doanh thu chỉ Admin).
- **Chỗ còn lệch thiết kế admin:** không còn. Đã bỏ có chủ ý các khối không có dữ liệu thật (điểm thưởng, "Hoạt động gần đây", "Cài đặt nhanh", số liệu giả) — xem bảng §3.3.
- **Đăng nhập admin:** `/Admin/**` chưa đăng nhập → `/Admin/Login?returnUrl=…`; đăng nhập nhưng không phải Admin/Staff → `/Admin/Login?denied=1` (Program.cs `OnRedirectToLogin`/`OnRedirectToAccessDenied`). Đăng xuất: `POST /Auth/Logout`.
- **Doanh thu (`api/revenue`, chỉ Admin):** doanh thu = tổng `GrandTotal` đơn `Completed` gom theo **tháng tạo đơn** (chưa có ngày hoàn tất riêng); doanh thu dự kiến = đơn `Pending/Confirmed/Delivering`; bảng liên tục theo tháng; `months` 1–24.
- **Danh mục / NCC / Tài khoản:** API ghi `[Authorize(Roles="Admin,Staff")]`; slug danh mục/tên NCC duy nhất; chặn xóa khi còn sản phẩm (kể cả xóa mềm — `IgnoreQueryFilters`) hoặc còn danh mục con; trạng thái NCC 4 giá trị khớp seed. `api/users` **chỉ Admin**: không xóa (khóa thay xóa), không sửa email/mật khẩu, không tự hạ quyền/tự khóa.
- **Sửa lỗi gốc `UnitOfWork.Dispose`:** trước đây dispose DbContext qua getter tạo lười → request lỗi *trước khi chạm DB* dựng context từ scope đã hủy → `ObjectDisposedException`. Nay chỉ dispose transaction.

**Pattern modal CRUD — tái dùng cho mọi CRUD admin mới (Banner, Brand, Series…):**
- `AdminBaseController` có `IsAjax()`, `FirstModelError()`.
- GET Create/Edit: `IsAjax() ? PartialView("_XxxForm", vm) : View(vm)` — gom vào helper `FormResult(vm)` như `CouponsController`.
- POST: `!ModelState.IsValid` → trả lại `PartialView` (giữ dữ liệu + lỗi); thành công → `IsAjax() ? Json(new { success = true }) : RedirectToAction(...)`.
- Partial `_XxxForm.cshtml` tự chứa `<form>` + `@Html.AntiForgeryToken()` + nút Lưu/Hủy (`<a asp-action="Index" data-close-modal>`); Create/Edit.cshtml chỉ còn `<partial>`.
- JS modal đã nằm trong `_AdminLayout.cshtml`: chỉ cần đặt `data-modal-url`/`data-modal-title` lên nút.
- Phân trang: `@await Html.PartialAsync("_AdminPagination", (Model.Page, Model.TotalPages, Model.TotalItems), new ViewDataDictionary(ViewData) { { "Unit", "…" } })`.
- Validation: dùng đúng class `admin-form-error`/`field-validation-error` (CSS đã ẩn `-valid`).

### 4.4 Quên / đặt lại mật khẩu (B1)

- **Luồng:** `auth.html` › "Quên mật khẩu" › `POST /Auth/ForgotPassword` (AJAX) › `POST api/auth/forgot-password` › `AccountRecoveryService` tạo token Identity (`GeneratePasswordResetTokenAsync`) › `IMailSender` gửi thư › khách bấm liên kết `http://…/Auth/ResetPassword?email=…&token=…#forgot` › MVC dựng lại `Login.cshtml` với **form đặt mật khẩu mới thế chỗ form quên mật khẩu** (cùng class `auth-view auth-view--forgot`, không có CSS/JS mới) › `POST /Auth/ResetPassword` › `POST api/auth/reset-password` › về `/Auth/Login#login`.
- **Email giả lập:** `FileMailSender` ghi mỗi thư thành một file `.html` trong `Email:OutboxPath` (mặc định `mail-outbox`, tính từ thư mục chạy của WebApi, tức `src/IchiEShop.WebApi/mail-outbox/`; đã `.gitignore`). Mở file bằng trình duyệt rồi bấm nút trong thư. Muốn gửi thật: viết một `IMailSender` dùng SMTP và đổi một dòng đăng ký trong `ServiceCollectionExtensions.AddIchiEShopServices` (chờ quyết định §8.3).
- **Cấu hình:** `App:PublicUrl` (mặc định `http://localhost:5200`, **bắt buộc** — thiếu thì API báo lỗi với mọi email); `Email:OutboxPath`. Hạn token = `AccountRecoveryService.TokenLifetime` (60 phút, dùng chung cho cấu hình Identity và câu chữ trong thư); chờ gửi lại = `ResendCooldown` (60 giây, lưu trong `IMemoryCache` nên mất khi khởi động lại và không chia sẻ giữa nhiều instance).
- **Đặt lại thành công** còn gỡ khóa "đăng nhập sai nhiều lần" của tài khoản (người dùng vừa chứng minh sở hữu email). Mật khẩu yếu bị từ chối **mà không đốt liên kết** (nhập lại với cùng liên kết được).
- **Không làm:** đặt lại mật khẩu **không** vô hiệu JWT đang lưu hành (R6/R13); chưa giới hạn tần suất theo IP.
- **D6 (làm kèm):** `Services/Identity/VietnameseIdentityErrorDescriber` (đăng ký bằng `.AddErrorDescriber<…>()`) — giữ nguyên `Code`, dịch `Description`; có test phản chiếu buộc phải dịch mọi lỗi mới nếu bản Identity sau này thêm. Lưu ý: ô nhập mật khẩu của thiết kế ghi "Tối thiểu 6 ký tự" nhưng chính sách Identity còn đòi chữ hoa + chữ số + ký tự đặc biệt — thông báo lỗi giờ nói rõ thiếu gì; chưa đổi placeholder vì đó là chữ của thiết kế gốc.

### 4.5 Lọc/sort/phân trang sản phẩm phía server (B2)

- **Vấn đề cũ (R10):** `Products/Index` gọi `api/products?pageSize=100` một lần, server-render cả trăm card vào DOM rồi JS ẩn/hiện bằng `data-*` — đúng với ≤100 sản phẩm, sai khi vượt quá.
- **Giờ:** `ProductQueryParams` (API) có thêm `BrandId`, `SeriesId`, `Status`, `Grade`, `Scale`, `MinPrice`, `MaxPrice`; `ProductService.GetPagedAsync` lọc/sắp thật trên EF Core (giá lọc/so sánh dùng **giá hiệu lực** `SalePrice ?? Price`, giống hiển thị trên card). Thêm `sort=rating` (giảm dần theo `Rating`, hòa thì theo `ReviewCount`).
- **Dropdown Grade/Scale** không thể lấy từ trang hiện tại nữa (chỉ còn 6 sản phẩm/trang) → `GET api/products/facets` trả `Distinct` toàn bộ danh mục (không tính sản phẩm đã xóa mềm).
- **Giữ cảm giác lọc tức thì** (đúng như thiết kế) mà không tải hết dữ liệu: `Views/Products/_ProductGrid.cshtml` tách riêng lưới + phân trang; `ProductsController.Grid` (mới, `GET /Products/Grid`) trả `PartialView` này. `Index.cshtml` render lần đầu bằng chính partial đó, các lần đổi lọc sau gọi `fetch('/Products/Grid?...')` rồi thay `#catalogGrid`/`#productPagination` bằng `outerHTML`-swap (không dùng `innerHTML` để giữ nguyên thuộc tính `id`).
- **3 khoảng giá cố định** của `#productPrice` (dưới 500k / 500k–1.5tr / trên 1.5tr) được `ProductsController.PriceBucket()` quy sang `minPrice`/`maxPrice` — API không biết khái niệm "khoảng giá", chỉ nhận số.
- **`?grade=dx` từ link trang chủ** (chữ thường) so khớp không phân biệt hoa/thường cả ở `ProductService` (SQL `UPPER()`) lẫn lúc chọn `<option selected>` trên server.
- **Nút "Thêm giỏ"/tim yêu thích vẫn hoạt động** sau khi lưới bị thay bằng AJAX vì cả hai đều là `document.addEventListener('click', …)` (ủy quyền sự kiện ở `main.js`) — không bind trực tiếp lên từng nút nên không "chết" khi DOM được thay. Riêng việc **tô sẵn trái tim đã yêu thích** thì KHÔNG tự nhiên đúng cho card mới (chỉ chạy 1 lần lúc tải trang) → tách `initWishlist()` thành `syncWishlistHearts(scope)` và export `window.ichiSyncWishlistHearts`, gọi lại sau mỗi lần thay lưới.
- **Nút phân trang** cũng bị thay nguyên khối mỗi lần lọc → nghe click ở `#productsCatalogSection` (phần tử **không bao giờ bị thay**) bằng ủy quyền sự kiện, không bind trực tiếp lên `#productPagination`.
- Trang Admin/Products **không đụng tới** (controller/API riêng, `ProductQueryParams` chỉ thêm field tùy chọn — không phá tương thích ngược); đã kiểm tay không lỗi.

### 4.6 Phí vận chuyển theo phương thức (B3)

- **Thiết kế chỉ có 2 phương thức** (không phải 3 như ghi nhầm ở bản trước của tài liệu này): "Giao hàng tiêu chuẩn" (30.000đ, 3-5 ngày) và "Giao hàng hỏa tốc" (55.000đ, 2-4 giờ nội thành) — `#shippingOptions` trong `checkout.html`/`Views/Checkout/Index.cshtml`.
- **`Application/Common/ShippingMethods`** là nguồn chân lý duy nhất cho tên phương thức + công thức tính phí — dùng được ở cả `IchiEShop.Services.Services.OrderService` (tính phí THẬT lúc đặt hàng) lẫn `IchiEShop.WebMvc.Controllers.CheckoutController` (xem trước ở MVC) vì `WebMvc` đã tham chiếu thẳng `Application` (không cần qua `Services`).
- **Quy tắc:** miễn phí ship (đơn ≥ 500.000đ) **chỉ áp dụng cho giao hàng tiêu chuẩn**; hỏa tốc là dịch vụ trả thêm để giao nhanh nên luôn tính phí đủ 55.000đ dù đơn lớn cỡ nào. Phương thức rỗng/không nhận diện được → coi như tiêu chuẩn (an toàn, không tính nhầm phí cao hơn).
- **`CheckoutController`** thêm `BuildTotalsAsync`/`ReRenderIndexAsync` dùng chung cho GET Index và cho các nhánh POST `Place` thất bại (validation hoặc API từ chối) — trước đây khi `Place` thất bại, trang render lại với `ViewBag.ShippingFee/Discount/Total` **không được set** nên hiện "0đ" sai; nay dùng đúng phương thức khách vừa chọn.
- **Xem trước tức thì phía client:** đổi phương thức vận chuyển cập nhật ngay `#checkoutShippingReal`/`#checkoutTotalReal` bằng JS (đọc `data-fee`/`data-freeship` trên nút + `data-subtotal`/`data-discount` trên `#checkoutSummary`) — công thức JS **phải khớp tay** với `ShippingMethods.CalculateFee` (có ghi chú trong code); server vẫn tính lại toàn bộ khi đặt hàng thật nên JS sai chỉ làm lệch số xem trước, không mất tiền.
- **Định dạng tiền tệ:** JS dùng `toLocaleString('vi-VN')` (dấu chấm phân cách hàng nghìn) trong khi Razor `ToString("N0")` phía server dùng văn hóa mặc định của máy (thường ra dấu phẩy) vì dự án **chưa cấu hình `CultureInfo`/`RequestLocalization`** — cùng kiểu lệch đã có sẵn ở `Views/Cart/Index.cshtml`, không phải lỗi mới của B3. Đã thêm R14 ở §5, chưa sửa (sửa đúng cách cần cấu hình culture cho toàn site, ngoài phạm vi B3).

### 4.7 Upload & quản lý ảnh sản phẩm (B4)

- **Vì sao ảnh tải lên phải là URL TUYỆT ĐỐI:** Web API (:5100) và WebMvc (:5200) là hai origin khác nhau và không dùng chung `wwwroot`. Ảnh seed là đường dẫn tương đối phục vụ từ `WebMvc/wwwroot`; ảnh admin tải lên (Sprint B4) được ghi vào `WebApi/wwwroot/uploads/products/{productId}/` và Web API tự phục vụ qua `app.UseStaticFiles()` — nên `ProductImage.ImageUrl` cho ảnh mới là URL tuyệt đối kèm host (`App:SelfUrl`, mặc định `http://localhost:5100`). `<img>` hiển thị URL khác origin bình thường, **không cần CORS** (CORS chỉ chặn `fetch`/XHR, không chặn thẻ ảnh).
- **`IFileStorage`** (Application) + **`LocalFileStorage`** (Services) là lớp duy nhất chạm ổ đĩa — `ProductService` gọi qua interface này nên có thể thay bằng S3/Azure Blob sau này mà không sửa nghiệp vụ. `Delete()` tự chặn path traversal (chỉ xóa file thật sự nằm trong `uploads/`) và bỏ qua URL không phải do chính nó quản lý (ảnh seed) — không bao giờ lỡ tay xóa nhầm ảnh thiết kế.
- **`ImageUploadPolicy`** (Application/Common): chỉ nhận `image/jpeg|png|webp`, tối đa 5MB — validate ở tầng Service (ném `BusinessException` → 400 qua `GlobalExceptionMiddleware`, giống mọi lỗi nghiệp vụ khác trong dự án), không phải ở Controller.
- **Ảnh đầu tiên của sản phẩm tự động là ảnh chính**; xóa ảnh chính thì ảnh còn lại có `Position` nhỏ nhất được tự đôn lên — sản phẩm còn ảnh không bao giờ bị "không có ảnh chính".
- **`ImageUrl.Resolve`** (`WebMvc/Helpers/ImageUrl.cs`, có trong `@using` mặc định của cả `Views/_ViewImports.cshtml` và `Areas/Admin/Views/_ViewImports.cshtml`): nhận diện `http(s)://` thì giữ nguyên, còn lại coi là tương đối và thêm `/`. **12 view** trước đó tự làm việc này bằng tay (`u.TrimStart('/')`, `"/" + u`…) — cách cũ biến URL tuyệt đối thành `"/http://…"` sai, đã thay hết bằng helper dùng chung (Products/Detail, Products/_ProductGrid, Home/Index, Cart/Index, Checkout/Index, Account/OrderDetail, Community/Index, Community/Post, Shared/_Layout, Admin/Orders/Detail, Admin/Products/Index, Admin/Products/_ProductForm).
- **Modal Sửa sản phẩm dùng hạ tầng modal-CRUD chung** (`_AdminLayout.cshtml`) nhưng ảnh KHÔNG đi qua submit của `#productForm` — script inline chèn qua `innerHTML` không tự chạy, nên toàn bộ JS xử lý tải lên/xóa/đặt ảnh chính nằm trong `_AdminLayout.cshtml` (ủy quyền sự kiện trên `#adminModalBody`, giống cách bell thông báo/dropdown đã làm), gọi 3 action mới của `Areas/Admin/Controllers/ProductsController` (`UploadImage`/`DeleteImage`/`SetPrimaryImage`) rồi nạp lại đúng form đang mở qua `modalBody.dataset.currentUrl`.
- **`ApiClient.PostFileAsync`** (mới): MVC không lưu file trực tiếp — chỉ chuyển tiếp `multipart/form-data` cho API xử lý, đúng nguyên tắc mọi ghi dữ liệu đi qua API.
- **Sản phẩm mới tạo (chưa có Id) không thêm được ảnh** — modal hiện "Lưu sản phẩm trước", đúng UX chuẩn (ảnh cần gắn vào một `ProductId` đã tồn tại). Sau khi lưu, mở lại modal Sửa để thêm ảnh.
- **Test tích hợp không ghi file thật:** `ApiTestFactory` thay `IFileStorage` bằng `FakeFileStorage` (cùng cách đã làm với `IMailSender`/`CapturingMailSender` ở B1) — test không đụng `wwwroot/uploads` thật trên máy chạy test.

### 4.8 Chỉnh giao diện theo yêu cầu chủ shop (2026-10-12)

Chủ dự án yêu cầu trực tiếp (ngoại lệ có chủ đích so với nguyên tắc "bê nguyên thiết kế" — đây là thay đổi do chủ shop quyết):
- **Thêm vào giỏ không tự mở ngăn giỏ hàng** — chỉ sao bay + nảy icon + tăng số (`main.js`: `flyToCart(btn)` không còn truyền `openCart`).
- **Thêm giỏ báo đúng kết quả (2026-10-13):** trước đây `enhance.js` bắn thông báo "Đã thêm vào giỏ hàng" ngay khi bấm, còn `postCart` nuốt lỗi → server tắt/token hỏng thì khách thấy báo "đã thêm" mà giỏ không đổi. Giờ `main.js` chỉ báo thành công khi server xác nhận, thất bại thì báo lỗi; gặp 400 (token CSRF trên trang đã cũ, vd đăng nhập ở tab khác) thì tự xin token mới qua `GET /Cart/Token` và thử lại 1 lần. **Bẫy khi vá JS bằng `String.replace`:** `$$` trong chuỗi thay thế bị hiểu là một dấu `$` — dùng hàm thay thế hoặc kiểm lại kết quả.
- **Tìm kiếm kiểu SKT shop:** ô tìm ở header thành nút mở lớp phủ `#searchOverlay` trượt từ trên xuống (nền mờ, ô nhập lớn, gợi ý + danh mục hiện lần lượt, nút X xoay; đóng bằng X / nền / Esc; phím `/` mở nhanh). Mọi phần tử có `data-open-search` đều mở được; mobile có thêm nút kính lúp ở header (trước đây mobile không có tìm kiếm). Bỏ `.search-suggest` cũ.
- **Logo to hơn + hiệu ứng** (lơ lửng, vệt sáng quét, nảy khi rê chuột) — phóng bằng `transform: scale` nên **không đổi chiều cao header** (các offset sticky phía dưới giữ nguyên).
- **Đã đăng nhập thì ẩn icon người ở header** (mục tài khoản nằm ở cuối thanh bên); chưa đăng nhập vẫn hiện để vào trang đăng nhập.
- **Best Seller ở thanh bên còn 3 sản phẩm** (`NavDataService`), màn hình thấp tự bớt dần bằng media query `max-height` để mục Tài khoản luôn nằm trong màn hình.
- **Trang chủ:** banner → Sale trong ngày → Hàng mới & Pre-order → thương hiệu. Khối cam kết dịch vụ + 3 lối tắt + "Mua theo series" **chuyển sang đầu trang Sản phẩm** (`Views/Products/_ShopHighlights.cshtml`); series giờ lọc thật bằng `?seriesId=` (trước là tìm theo tên), lối tắt Pre-order dùng `status=PreOrder`.
- **Link CSS có `asp-append-version`** — trước đó trình duyệt giữ CSS cũ trong cache sau khi sửa.
- Sửa test `ValidateCoupon_ActiveCoupon_ReturnsDiscount`: tự tạo mã riêng thay vì dùng mã seed `GUNDAM15` (hết hạn 30/09/2026 → test đỏ chỉ vì qua ngày). **Lưu ý dữ liệu seed:** `GUNDAM15`, `PREORDER5`, `FREESHIP` đã hết hạn; `ICHIE2024` hết hạn 31/12/2026 — demo mã giảm giá cần gia hạn trong admin.
- **Đang dở (chưa commit):** B5 Banner — đã có API (`BannerService`, `BannersController`), `ApiClient.PostFileAsync/PutFileAsync` nhiều field, `Areas/Admin/Controllers/BannersController`, `BannerFormVm`; **còn thiếu** 2 view admin (`Banners/Index`, `_BannerForm`), link menu admin, trang chủ đọc banner từ API, test.

### 4.9 Layout & component (2026-10-12)

- **Kế thừa layout:** `Views/_ViewStart.cshtml` gán `_Layout` cho mọi trang khách, `Areas/Admin/Views/_ViewStart.cshtml` gán `_AdminLayout` cho mọi trang quản trị. Chỉ 2 trang cố ý `Layout = null` vì thiết kế có khung riêng: `Auth/Login` và `Admin/Login`.
- **`_Layout` đã tách component** (trước là 1 file 244 dòng, giờ 47 dòng chỉ còn khung): `_SiteHeader` (thanh thông báo + brand bar), `_NavRail` (menu trái, Best Seller, khối tài khoản), `_SiteFooter`, `_CartDrawer` (kèm token CSRF cho AJAX giỏ hàng), `_SearchOverlay` — đều ở `Views/Shared`. Mỗi partial tự `@inject` service và tự tính biến của mình (không truyền qua layout).
- **`_AdminLayout` đã tách component** (411 → 66 dòng): `_AdminSidebar`, `_AdminTopbar`, `_AdminModal`; script nội tuyến ~200 dòng chuyển thành file tĩnh `wwwroot/assets/js/admin/admin-layout.js` (có `asp-append-version`).
- **Sửa lỗi menu trái:** "Về chúng tôi" và "Liên hệ" không bao giờ sáng, còn "Trang chủ" sáng nhầm — vì cả ba đều thuộc `HomeController` mà code chỉ so controller. `_NavRail` giờ so cả controller lẫn action (`activeIf("Home", "About")`).
- **Ràng buộc thứ tự trong `_Layout`:** `.rail-backdrop` phải nằm ngay sau header và ngay trước `.layout` — CSS dùng bộ chọn anh em kề nhau (`.brand-bar.is-scrolled + .rail-backdrop + .layout > .nav-rail`). Lớp phủ tìm kiếm từng bị chèn vào giữa (PR #12) làm bộ chọn này mất tác dụng; đã chuyển `_SearchOverlay` xuống cuối trang.
- **Chưa tách:** thẻ sản phẩm (product card) còn lặp ở `Home/Index` (2 kiểu), `Products/_ProductGrid`, `Cart/Index` — các bản hơi khác nhau về dòng mô tả/giá nên gộp lại sẽ đổi nhẹ giao diện, cần chủ dự án đồng ý trước.

### 4.10 Bộ lọc trang Sản phẩm kiểu Shopee (2026-10-12, theo yêu cầu chủ shop)

- **Bố cục:** cột "Bộ lọc tìm kiếm" bên trái (`.shop-filter`, dính khi cuộn) + thanh "Sắp xếp theo" (`.shop-sortbar`) + thẻ "Đang lọc" (`#activeFilters`, bấm × để bỏ từng điều kiện) + lưới sản phẩm. Thay hẳn thẻ lọc ngang cũ (`.product-filter-card` — CSS còn đó nhưng không dùng nữa).
- **Nhóm lọc:** danh mục, thương hiệu, series (danh sách > 5 mục thu gọn, có nút "Thêm"), khoảng giá (ô Từ–Đến + "Áp dụng" + 3 khoảng gợi ý; Từ > Đến thì báo lỗi), đánh giá ("từ N sao trở lên"), tình trạng, grade, tỉ lệ, "Xóa tất cả". Mỗi nhóm chọn **một** giá trị (API nhận một giá trị/nhóm); bấm lại ô đang chọn để bỏ.
- **Sắp xếp:** Mới nhất · Bán chạy · Đánh giá cao · Giá (thấp→cao / cao→thấp); bên phải có số kết quả và chuyển trang nhanh `1/4 ‹ ›`.
- **API mới:** `ProductQueryParams.MinRating` (lọc `Rating >= N`) và `sort=bestseller` (theo `SoldCount` giảm dần). MVC: `ProductFilterVm.MinPrice/MaxPrice/MinRating`; liên kết cũ `?price=under-500…` vẫn chạy (quy về ô Từ–Đến).
- **12 sản phẩm/trang** (trước là 6) vì cột lọc cao; lưới tự chia cột theo bề rộng (`auto-fill`).
- **Màn hình < 1200px:** cột lọc thành ngăn trượt từ trái, mở bằng nút "Bộ lọc" ở thanh sắp xếp.
- **Bẫy:** khối bọc `#shopBrowse` phải là `<div>`, không phải `<section>` — `main.js` tự gắn AOS (có `transform`) cho mọi `.main > section`, mà phần tử có transform trở thành khung chứa của `position:fixed` → ngăn lọc trượt bị lệch và không ẩn được.
- **Kiểm thử trên trình duyệt ẩn:** transition CSS không chạy khi pane không hiển thị (đo `getBoundingClientRect` ra vị trí cũ) — tắt transition tạm thời rồi mới đo.
- **Chỉnh lại cùng ngày (chủ shop):** cột lọc chuyển sang **bên phải** (thứ tự hiển thị do CSS grid quyết định, DOM vẫn để cột lọc trước), lưới sản phẩm cố định **3 cột** (màn hình < 768px còn 2 cột), ngăn lọc trên màn hình hẹp trượt từ phải. Khối cam kết / lối tắt / "Mua theo series" rời trang Sản phẩm, về **cuối trang chủ ngay trên footer** — partial chuyển thành `Views/Shared/_ShopHighlights.cshtml`. Trang chủ giờ: banner → Sale trong ngày → Hàng mới & Pre-order → thương hiệu → khối này.

---

## 5. Rủi ro & lỗi phát hiện khi rà (2026-09-24) — trạng thái xử lý

| # | Mức | Vấn đề (đã kiểm trong code) | Đề xuất |
|---|---|---|---|
| R1 | 🔴 Cao | ✅ ĐÃ SỬA (A1). **Tra đơn theo mã lộ thông tin khách.** `GET api/orders/{orderCode}` công khai; `Account/OrderDetail` (`AccountController.cs` ~dòng 146) và `Checkout/Success` (`CheckoutController.cs` ~dòng 130) lấy đơn theo mã **không kiểm chủ đơn**. Mã đơn `ICE`+`yyMMdd`+4 số (`OrderService.cs` ~dòng 305) → chỉ ~9.000 mã/ngày, dò được → lộ tên, SĐT, địa chỉ. Mâu thuẫn với mục "Object-Level Authorization" trong README và dòng 15 "chống IDOR" của bảng đối chiếu. | Đăng nhập: chỉ chủ đơn hoặc Admin/Staff xem được; khách vãng lai tra đơn phải kèm SĐT/email đặt hàng; Success chỉ hiện đơn vừa đặt trong session; mã đơn ngẫu nhiên dài hơn. Thêm integration test "user B xem đơn user A → 404". — **Đã làm: API kiểm quyền xem (Admin/Staff · chủ đơn · đúng SĐT người nhận, 404 nếu không đủ quyền); `Checkout/Success` chỉ hiện đơn vừa đặt trong phiên; mã đơn `ICE`+ngày+6 số. Chưa có giới hạn số lần thử (rate limit) — để Sprint D nếu cần** |
| R2 | 🟠 TB | ✅ ĐÃ SỬA (A2). **Đánh giá sản phẩm không cần đăng nhập và tự duyệt** (`ReviewsController` POST không `[Authorize]`; `ReviewService` gán `Status="Approved"`). Mở cửa cho spam; trái FR-08 báo cáo CNPM ("đánh giá sản phẩm **đã mua**"). | Bắt buộc đăng nhập; chỉ khách có đơn `Completed` chứa sản phẩm; 1 đánh giá/sản phẩm/khách; admin ẩn/hiện được. — **Đã làm: `[Authorize]`, chỉ khách có đơn `Completed` chứa sản phẩm, 1 đánh giá/khách/sản phẩm (kể cả đã ẩn), tên lấy từ tài khoản, rating ngoài 1–5 bị từ chối; endpoint `reviews/eligibility` cho giao diện. Việc ẩn/hiện đánh giá ở admin còn lại ở C2** |
| R3 | 🟠 TB | ✅ ĐÃ SỬA (A3). **Khóa ký JWT nằm trong `WebApi/appsettings.json` đã commit** (vi phạm Guardrail #8 "secret ở user-secrets"). | Chuyển sang user-secrets/biến môi trường, file chỉ để placeholder; **đổi khóa** vì khóa cũ đã lộ trên GitHub. — **Đã làm: `appsettings.json` để trống `Jwt:Key`; đọc từ user-secrets/biến môi trường `Jwt__Key`; API **từ chối khởi động** nếu thiếu/ngắn hơn 32 ký tự/là khóa cũ (có test). **Khóa cũ vẫn còn trong lịch sử git → coi như đã lộ, không dùng lại**; nếu repo từng public thì cần đổi khóa ở mọi môi trường đã dùng** |
| R4 | 🟠 TB | ✅ ĐÃ SỬA (A4). **Phiên MVC sống lâu hơn token.** Cookie `SlidingExpiration=true` (2h, gia hạn khi dùng) còn JWT cố định 120'. Token hết hạn → `ApiClient.GetAsync` nuốt lỗi 401 trả rỗng → trang tài khoản/admin **trống âm thầm** dù vẫn "đăng nhập". | Cookie hết hạn cùng token (tắt sliding hoặc `ExpiresUtc` = hạn token); `ApiClient` gặp 401 → đăng xuất + chuyển trang đăng nhập. — **Đã làm: cookie hết hạn cùng lúc với JWT (tắt gia hạn trượt); `ApiClient` ghi nhận 401 → `ExpiredSessionFilter` đăng xuất và chuyển về `/Auth/Login` hoặc `/Admin/Login` (kèm `?expired=1` và thông báo), AJAX nhận 401 JSON. Đã thử thật bằng cách đổi khóa JWT giữa chừng** |
| R5 | 🟠 TB | ✅ ĐÃ SỬA (B3). **Phí vận chuyển không theo lựa chọn.** Checkout cho chọn "Hỏa tốc 55k" nhưng server luôn tính 30k/miễn phí ≥500k; lựa chọn chỉ lưu nhãn. Trái FR-05 ("chọn vận chuyển"). | Bảng phí theo phương thức tính **server-side** trong `OrderService`, UI hiển thị đúng số server trả. — **Đã làm: xem §4.6.** |
| R6 | 🟡 Thấp | Khóa tài khoản không chặn phiên đang mở (token/cookie cũ còn hiệu lực). | JwtBearer `OnTokenValidated` kiểm `Status=="Locked"`; MVC kiểm lại khi 401 (R4). |
| R7 | 🟡 Thấp | `OrderStatusHistory.ChangedBy` **không bao giờ được ghi** → lịch sử đơn không biết ai thao tác (luồng 1.5 đề cương: "ghi nhận lịch sử thao tác"). | Ghi tên/ID người đổi trạng thái (admin hoặc "Khách hàng"). |
| R8 | 🟡 Thấp | `PaymentStatus` chỉ được gán `Unpaid` lúc tạo đơn, **không có đường nào đổi** → admin không "xác nhận thanh toán" được (FR quản trị đơn). | Thêm thao tác xác nhận thanh toán; COD tự `Paid` khi `Completed`. |
| R9 | 🟡 Thấp | ✅ ĐÃ SỬA một phần (A5). File rác `ichiE_Shop_API/0` (8 byte) đã bị commit. Role `Warehouse` được seed nhưng không dùng ở đâu. | Xóa file; quyết vai trò ở §8. — **Đã xóa file `0`; còn quyết định vai trò `Warehouse` ở §8** |
| R10 | 🟡 Thấp | ✅ ĐÃ SỬA (B2). Trang Sản phẩm tải `pageSize=100` rồi lọc phía client — ổn với 40 SP, sẽ sai khi >100 SP. | Chuyển lọc/sort/phân trang sang server (gộp với Sprint B2). — **Đã làm: xem §4.5.** |
| R11 | 🟡 Thấp | ✅ ĐÃ SỬA (A5). `POST /Auth/Logout` không có `[ValidateAntiForgeryToken]` (trang khác có thể ép người dùng đăng xuất). Các form đăng xuất đều đã render token sẵn. | Thêm attribute (gộp vào A5). — **Đã thêm `[ValidateAntiForgeryToken]` cho `POST /Auth/Logout` (mọi form đăng xuất đã có token)** |
| R12 | 🟠 TB | **`POST api/orders` tin `userId` do client gửi** → ai gọi API cũng gắn được đơn giả vào lịch sử/quyền hủy đơn của người khác. Phát hiện lúc làm A1. — **✅ ĐÃ SỬA (A1):** `UserId` luôn lấy từ token, bỏ qua giá trị trong body (có integration test). |
| R13 | 🟡 Thấp | **Quên mật khẩu (B1) còn 2 giới hạn:** (1) chỉ chống spam theo tài khoản (60 giây, bộ nhớ trong) — chưa có rate limit theo IP/tổng, và vì MVC gọi API nên IP thấy ở API luôn là của MVC, nếu làm rate limit theo IP phải lấy IP thật từ header chuyển tiếp; (2) đặt lại mật khẩu không thu hồi JWT đang lưu hành (chung gốc với R6). | Gộp vào C3 (kiểm `SecurityStamp`/`Status` khi validate token) và rate limit ở Sprint D nếu cần. |
| R14 | 🟡 Thấp | **Định dạng tiền tệ lệch giữa server và JS** (server ra dấu phẩy vì thiếu cấu hình culture, JS `toLocaleString('vi-VN')` ra dấu chấm) — thấy rõ nhất khi đổi phương thức vận chuyển ở Checkout (B3) nhưng đã có sẵn ở giỏ hàng trước đó. | Cấu hình `RequestLocalization` (culture `vi-VN`) cho WebMvc, làm ở Sprint D khi dọn toàn site — không sửa lẻ tẻ từng trang. |
| R15 | 🟡 Thấp | **Hạ tầng upload ảnh (B4) chưa dùng cho form cộng đồng** — ô chọn ảnh ở form gửi bài viết (`#articlePhotos`) và ký gửi (`#sellPhotos`) vẫn chỉ đếm số ảnh phía client, không gửi lên server (entity `BlogPostImage`/`ConsignmentImage` đã có sẵn, chỉ chưa nối). Không chặn FR bắt buộc nào (CNPM FR-09 chỉ đòi ảnh sản phẩm) nhưng roadmap B4 gốc có nhắc "dùng lại cho form cộng đồng" — để dành Sprint C/D nếu cần trọn vẹn. | Thêm `POST api/blog/{id}/images`, `api/consignments/{id}/images` dùng lại `IFileStorage`/`ImageUploadPolicy` sẵn có — phần khó (lưu trữ, validate) đã xong, chỉ còn nối controller + form. |

---

## 6. Đối chiếu đề cương — khoảng trống còn lại

**Nguồn:** ĐATN = đề cương đồ án tốt nghiệp (FR-01…07, bắt buộc); CNPM = báo cáo đồ án Công nghệ phần mềm (FR-01…13, NFR-01…08).

| Yêu cầu | Đã có | Còn thiếu | Sprint |
|---|---|---|---|
| ĐATN FR-01 / CNPM FR-04 — Tài khoản | đăng ký, đăng nhập, hồ sơ, địa chỉ, **quên/đặt lại mật khẩu (B1 ✅)** | — (đã đủ; SMTP thật là hướng phát triển) | ✅ B1 |
| ĐATN FR-03 / CNPM FR-02 — Tìm kiếm & lọc | tên, danh mục, grade, tỉ lệ, khoảng giá, sắp xếp, **thương hiệu, series, trạng thái (B2 ✅)**, lọc phía server | — (đã đủ) | ✅ B2 |
| ĐATN FR-05 / CNPM FR-06 — Thanh toán | thông tin nhận hàng, voucher, chọn phương thức thanh toán (mô phỏng), **phí theo phương thức vận chuyển (B3 ✅)** | — (đã đủ) | ✅ B3 |
| ĐATN FR-07 / CNPM FR-09 — Ảnh sản phẩm | hiển thị ảnh seed, **thêm/xóa/đặt ảnh chính trong admin (B4 ✅)** | — (đã đủ; form cộng đồng dùng lại hạ tầng này để sau — xem R15) | ✅ B4 |
| ĐATN FR-07 / CNPM FR-12 — Banner | entity `Banner` có sẵn | **API + trang admin + trang chủ đọc banner** (hiện 3 ảnh tĩnh) | B5 |
| ĐATN "Quản trị đơn hàng" / CNPM FR-11 | danh sách, chi tiết, đổi trạng thái, lịch sử, hủy | **Xác nhận thanh toán** (R8), **người thao tác** (R7) | B6 |
| ĐATN luồng 1.5 + "Báo cáo" / CNPM FR-13 | doanh thu theo tháng, phân quyền nhân viên | Dashboard (doanh thu tháng, cảnh báo sắp hết hàng) đã có; **còn thiếu báo cáo sản phẩm bán chạy + danh sách tồn thấp** (B7) | B7 |
| CNPM FR-09 — Thương hiệu, series | chỉ đọc (`api/brands`, `api/series`) | **CRUD admin** | C1 |
| CNPM FR-08 — Đánh giá | xem + gửi | **Chỉ khách đã mua**, kiểm duyệt (R2) | A2, C2 |
| CNPM FR-10 — Kho | sửa số tồn trong form sản phẩm; NCC đầy đủ | nhập/xuất/điều chỉnh có lịch sử | §8 (quyết) |
| CNPM FR-09 — Biến thể sản phẩm | — | không có entity | §8 (đề xuất ngoài phạm vi) |
| CNPM FR-12 — Trang tĩnh, góc trưng bày | — | không có entity | §8 (đề xuất ngoài phạm vi) |
| CNPM NFR-03 — Responsive | CSS responsive từ bản tĩnh | chưa test hệ thống trên MVC (375/768/1280) | D3 |
| CNPM NFR-07 — Sao lưu | — | kế hoạch + script sao lưu/khôi phục | D4 |
| CNPM NFR-08 — Tiếng Việt | UTF-8, NVARCHAR, JSON không escape, lỗi Identity đã Việt hóa (D6 ✅) | — | ✅ D6 |
| Sản phẩm bàn giao ĐATN | website, admin, CSDL, ERD/UML | **kịch bản kiểm thử + biên bản**, **hướng dẫn triển khai**, sơ đồ use case/activity/sequence, README/đối chiếu cập nhật | D1–D5 |

Phạm vi mở rộng mà đề cương **cho phép để sau** (ghi vào "hướng phát triển" của báo cáo, không làm): cổng thanh toán thật, đồng bộ đơn vị vận chuyển, gửi email tự động qua SMTP thật, phân quyền nhiều cấp chi tiết.

---

## 7. Phương án điều chỉnh — lộ trình để dự án đi đúng hướng

### 7.1 Nguyên tắc
1. **Đề cương là tiêu chí nghiệm thu.** Mọi việc mới phải gắn một mã FR/NFR ở §6. Không làm tính năng ngoài đề cương khi FR bắt buộc (ĐATN) còn thiếu.
2. **Bảo mật trước tính năng.** Xong Sprint A mới sang B.
3. **Definition of Done cho mỗi việc:** code + test (unit cho service, integration cho quyền) + kiểm trên trình duyệt + dọn dữ liệu test + **cập nhật README, `doi-chieu-de-cuong.md` và văn bản này** + PR vào `main`.
4. Giữ nguyên các quy tắc cũ: không bịa dữ liệu, 0 inline style, chỉ commit CSS bản `wwwroot`.
5. **Không tạo thiết kế mới, không sửa bản thiết kế.** `E:\ichiE_Shop` là **bản thiết kế** (HTML/CSS/JS tĩnh, chỉ đọc để tham chiếu); mọi việc code chạy thật chỉ làm trong `E:\ichiE_Shop\ichiE_Shop_API` (Web API + MVC). Phần lớn việc ở §7.2 **đã có giao diện trong thiết kế** — chỉ cần nối dữ liệu thật (xem cột "Giao diện"). Màn hình nào đề cương yêu cầu mà thiết kế chưa có (trang Banner, Thương hiệu/Series ở admin, ô lọc thương hiệu/series) thì **ghép từ component có sẵn** (`.admin-table`, modal CRUD, `.admin-upload`, `.filter-select`…) theo đúng cách đã làm cho Danh mục/Nhà phân phối — không vẽ bố cục mới.

### 7.2 Lộ trình (cỡ việc: S ≈ nửa ngày, M ≈ 1 ngày, L ≈ 2–3 ngày)

**Sprint A — Vá rủi ro & dọn (bắt buộc làm trước)**

| ID | Việc | Gắn với | Cỡ |
|---|---|---|---|
| A0 | Push nhánh `feature/customer-account-features`, mở PR #6, merge | — | S — *PR #6 đã mở (`feature/admin-dashboard-design`), **chờ bạn merge*** |
| A1 | ✅ Chặn lộ đơn theo mã (R1, R12) + integration test chủ/không chủ | NFR-01 | M |
| A2 | ✅ Đánh giá: bắt buộc đăng nhập + chỉ khách đã mua + 1 đánh giá/SP (R2) | CNPM FR-08 | M |
| A3 | ✅ JWT key sang user-secrets/biến môi trường, đổi khóa (R3) | NFR-01 | S |
| A4 | ✅ Đồng bộ hạn cookie–token, xử lý 401 trong `ApiClient` (R4) | NFR-01 | S |
| A5 | ✅ Xóa file rác `ichiE_Shop_API/0` (R9); thêm CSRF cho `POST /Auth/Logout` (R11) | NFR-01, NFR-05 | S |

**Sprint B — Đóng khoảng trống đề cương ĐATN (bắt buộc)**

| ID | Việc | Giao diện | Gắn với | Cỡ |
|---|---|---|---|---|
| B1 | ✅ Quên mật khẩu: Identity `GeneratePasswordResetTokenAsync`/`ResetPasswordAsync`; email **mô phỏng** ghi file vào `mail-outbox/` (SMTP thật để hướng phát triển) — xem §4.4 | ✅ dùng lại ô "Quên mật khẩu" của `auth.html` | ĐATN FR-01 | M |
| B2 | ✅ Lọc thương hiệu/series/trạng thái; chuyển lọc/sort/phân trang sang API (`brandId`, `seriesId`, `status`, `minPrice`, `maxPrice`) (R10) — xem §4.5 | ✅ đã làm: thêm ô thương hiệu/series dùng lại `.filter-select` | ĐATN FR-03 | M |
| B3 | ✅ Phí vận chuyển theo phương thức, tính server-side (R5) — xem §4.6 | ✅ có sẵn: 2 lựa chọn vận chuyển ở `checkout.html` (không phải 3 như ghi nhầm trước đây) | ĐATN FR-05 | S |
| B4 | ✅ Upload + quản lý ảnh sản phẩm (kiểm loại/kích thước, lưu `wwwroot/uploads/products`, đặt ảnh chính) — xem §4.7. **Form cộng đồng CHƯA nối** (R15) | ✅ đã làm: gallery + upload thật trong modal sản phẩm, dùng lại đúng class `.admin-upload` của thiết kế | ĐATN FR-07 | L |
| B5 | Banner: API + Admin/Banners (pattern modal CRUD) + trang chủ đọc banner đang bật | ⚠️ thiết kế chưa có trang → ghép `.admin-table` + modal + `.admin-upload`; trang chủ giữ nguyên slider hiện có | ĐATN FR-07 | M |
| B6 | Xác nhận thanh toán + ghi `ChangedBy` vào lịch sử đơn (R7, R8) | ✅ trang chi tiết đơn admin đã có | ĐATN quản trị đơn | S |
| B7 | *(Dashboard, chuông thông báo, xuất file: **đã xong**, xem §4.3)* Còn lại: Revenue thêm **top sản phẩm bán chạy** + **danh sách sản phẩm tồn thấp** (dùng chung ngưỡng `LowStockThreshold`) | ✅ có sẵn: bảng `.admin-table` | ĐATN FR-07 "báo cáo" | S |

**Sprint C — Khớp báo cáo ĐA CNPM (nên có)**

| ID | Việc | Gắn với | Cỡ |
|---|---|---|---|
| C1 | CRUD Thương hiệu, Series ở admin (thiết kế chưa có trang → tái dùng nguyên pattern + component của Danh mục) | CNPM FR-09 | M |
| C2 | Kiểm duyệt đánh giá ở admin (ẩn/hiện) | CNPM FR-08, FR-12 | S |
| C3 | Chặn phiên của tài khoản bị khóa (R6) | NFR-01 | S |
| C4 | Việc CNPM FR-10 (kho nhập/xuất) — **chỉ làm nếu §8 quyết làm** | CNPM FR-10 | L |

**Sprint D — Chất lượng & minh chứng bảo vệ (GATE 6)**

| ID | Việc | Gắn với | Cỡ |
|---|---|---|---|
| D1 | Cập nhật `README.md` + `doi-chieu-de-cuong.md` theo mã FR của **cả 2** văn bản (hiện dừng ở 19/09, 36 test) | GATE 6 | M |
| D2 | Kịch bản kiểm thử thủ công + biên bản (bảng test case ↔ FR, kết quả, ảnh chụp) | Sản phẩm bàn giao ĐATN | M |
| D3 | Kiểm responsive 375/768/1280 cho trang chính + admin, sửa lỗi vỡ layout | NFR-03 | M |
| D4 | Hướng dẫn triển khai (IIS/Kestrel) + script sao lưu/khôi phục DB | Sản phẩm bàn giao, NFR-07 | S |
| D5 | Sơ đồ chương 3–4: use case tổng quát, activity đặt hàng/xử lý đơn, sequence đặt hàng; cập nhật ERD/UML theo code | Chương 3–4 báo cáo | M |
| D6 | ✅ Việt hóa lỗi Identity (`IdentityErrorDescriber`) — làm kèm B1 | NFR-08 | S |

Thứ tự khuyến nghị: **A0 → A1–A5 → B1–B7 → D1–D2 (làm song song dần) → C → D3–D6**. D1 nên cập nhật sau mỗi sprint thay vì dồn cuối.

---

## 8. Cần chủ dự án quyết

1. **Lưu bản thiết kế hiện có vào git hay không** — *không phải làm thiết kế mới.* Trong `E:\ichiE_Shop` (bản thiết kế) có 47 file đã sửa/thêm nhưng chưa commit (`*.html`, `assets/`, `admin/`, `database/`, một phần `docs/`, `.gitignore`); bản trên GitHub (`main`, nhánh cũ `feature/static-ui-audit`) là bản thiết kế cũ hơn. Chọn: (a) commit nguyên trạng lên một nhánh riêng rồi PR để GitHub giữ đúng bản thiết kế đang dùng làm tham chiếu (đề xuất), hoặc (b) để nguyên ngoài git. Cả hai đều không ảnh hưởng web MVC.
2. **Phạm vi FR báo cáo CNPM** — biến thể sản phẩm, kho nhập/xuất/điều chỉnh (FR-10), trang tĩnh & góc trưng bày (FR-12): đề xuất **đưa vào "hướng phát triển"**, ưu tiên hoàn tất FR bắt buộc của ĐATN. Nếu thầy yêu cầu thì làm C4 và thêm migration.
3. **Quên mật khẩu:** hiện đang dùng email mô phỏng ghi file (B1 đã xong, đủ demo). Có cần SMTP thật không (cần tài khoản mail, lưu mật khẩu ở user-secrets; chỉ thêm 1 lớp `IMailSender`)?
4. **Vai trò:** đề xuất ánh xạ actor "Quản lý cửa hàng" ↔ role `Admin` (xem doanh thu, quản lý tài khoản), "Quản trị viên" ↔ role `Staff`. Role `Warehouse` đang seed nhưng không dùng — bỏ, hoặc gán cho việc kho nếu làm C4.
5. **Nhánh remote `feature/khoa-ten-viec`** chưa rõ nội dung/chủ — kiểm với nhóm trước khi xóa hay merge.

---

## 9. Bẫy đã gặp — đọc kỹ trước khi làm

1. **main.js ghi đè nội dung server-render.** Nhiều hàm init guard theo id/class rồi render data giả (rỗng vì MVC không nạp `products.js`) → xóa nội dung thật. Đã gặp: `#productGrid`, `#cartPageItems`, `#checkoutSubmit/#checkoutSubtotal…`, `#loginForm/#registerForm`, `#blogGrid/#usedGrid/#postArticle`. **Cách xử lý:** đọc hàm init → đổi **đúng** id phần nguy hiểm, **giữ** id phần an toàn (tab, toggle, carousel); grep CSS trước.
2. **Không feed `window.ICHIE` bằng data thật:** template main.js ghi thẳng `innerHTML` không escape → stored XSS.
3. **Browser cache main.js cũ:** kiểm `performance.getEntriesByType('resource')` (`transferSize:0` = cache). Đã fix gốc bằng `asp-append-version`.
4. **`@(...)` trong `<script>` bị HTML-encode** (`'` → `&#x27;`) → chuỗi JS dùng `@Html.Raw(JsonSerializer.Serialize(x))`.
5. **Thuộc tính `hidden` bị CSS đè** khi class có `display:flex` → dùng class/`.style.display`.
6. **`asp-for` + `value=` tay** trên cùng input có thể xung đột → hidden field dùng `name=` thuần.
7. **Tin server, không tin client:** tiền/phí luôn tính ở `OrderService`; UI chỉ hiển thị số server trả.
8. **0 inline style trong Razor** — cần style động thì render `data-*` rồi gán qua JS.
9. Console log tab cũ tồn đọng qua navigate → nghi lỗi đã fix vẫn hiện thì **mở tab mới**.
10. Sửa `.cshtml`/controller phải **dừng server** trước khi build (DLL bị khóa), rồi chạy lại.
11. **Endpoint AJAX của MVC không nên `[Authorize]`:** fetch đi theo redirect sang trang login và nhận HTML → parse JSON lỗi. Trả JSON `needLogin` thay vào (xem `WishlistController`).
12. **`ApiClient` nuốt lỗi** (trả `null`/rỗng khi 401/500) → trang trống mà không báo lỗi. Khi thấy trang trống, kiểm token hết hạn trước (R4).
13. **`PUT api/auth/me` ghi đè cả ngày sinh/giới tính** → form chỉ sửa họ tên/SĐT phải gửi lại giá trị hiện có (xem Admin/Profile).
14. **`UnitOfWork` không được đụng `DbContext` trong `Dispose`** (xem §4.3).
15. **Xóa user bằng `sqlcmd`** báo lỗi `QUOTED_IDENTIFIER` (bảng Identity có index lọc) → chạy `sqlcmd -I`.
16. **Seed đã có dữ liệu cho `khach`** (1 địa chỉ mặc định, 2 sản phẩm yêu thích, 2 đơn) → test đừng giả định rỗng; dọn dữ liệu test về đúng seed.
17. `asp-validation-summary`/`asp-validation-for` render class `-valid` khi không lỗi → không style class đó bằng `.admin-badge` (xem §4.3).
18. **`WebApplicationFactory` chỉ áp cấu hình ghi đè SAU khi builder chạy xong** → đọc `builder.Configuration["..."]` sớm trong `Program.cs` sẽ không thấy giá trị test (ví dụ khóa JWT: token ký bằng giá trị test nhưng kiểm bằng giá trị đọc sớm → 401 lạ). Đọc cấu hình lười (qua `Configure<IConfiguration>`/`app.Configuration` sau `Build()`).
19. **Git Bash đổi tham số bắt đầu bằng `/` thành đường dẫn Windows** (`/abc…` → `C:/Program Files/Git/abc…`): base64 ngẫu nhiên có thể bắt đầu bằng `/` nên khi truyền khóa vào `dotnet user-secrets set` hãy dùng hex (`randomBytes(48).toString('hex')`).
20. **Cờ bool trên query string (`?denied=1`) không bind được** vào tham số `bool` (chỉ hiểu `true/false`) → nhận `string?` rồi so sánh. (Lỗi này làm thông báo "không có quyền quản trị" ở `/Admin/Login` không hiện từ PR #5.)
21. **`JwtBearer` với token sai chữ ký trên endpoint công khai không trả 401** — request vẫn chạy như khách vãng lai. Vì vậy phiên hết hạn chỉ bị phát hiện ở endpoint cần đăng nhập (đã xử lý bằng `ExpiredSessionFilter`), không phải ở mọi lời gọi API.
22. **`AddIdentityCore` không tự thêm token provider** → `GeneratePasswordResetTokenAsync` ném lỗi "No IUserTwoFactorTokenProvider named 'Default'". Phải `.AddDefaultTokenProviders()`; hàm này (và `DataProtectionTokenProviderOptions`) nằm trong shared framework ASP.NET nên `IchiEShop.Services.csproj` có `<FrameworkReference Include="Microsoft.AspNetCore.App" />` (đã gỡ 2 `PackageReference` Extensions thừa vì sinh cảnh báo NU1510).
23. **Token đặt lại mật khẩu dựa vào Data Protection keys.** Mất/đổi khóa (chạy container không lưu keys, đổi máy, xóa `%LOCALAPPDATA%\ASP.NET\DataProtection-Keys`) thì mọi liên kết đã gửi thành vô hiệu — khách chỉ cần xin liên kết mới. Khi triển khai nên cấu hình `PersistKeysToFileSystem`.
24. **Test dựng `WebApplicationFactory` phải cùng `[Collection("Integration")]`.** `Program.cs` dùng Serilog bootstrap logger, chỉ "đóng băng" được một lần: hai host khởi động song song thỉnh thoảng nổ `The logger is already frozen` (test đỏ chập chờn). Từng gặp khi `JwtKeyStartupTests` chạy song song với `ApiIntegrationTests`.
25. **Trong cùng một tab, sau khi đăng nhập AJAX thì token CSRF của form cũ hết hiệu lực** (token gắn với danh tính) → khi thử bằng JS đừng POST lần hai bằng form cũ; tải lại trang hoặc gọi thẳng API bằng `curl`.
26. **Razor không có cú pháp rút gọn cho thuộc tính HTML boolean có điều kiện** (`disabled`, `checked`, `selected`) — viết `disabled="@(cond ? "disabled" : null)"` (giá trị `null` thì Razor **bỏ hẳn** thuộc tính, không in ra `disabled=""`); viết `@(cond ? "disabled" : "")` sẽ luôn in thuộc tính (dù rỗng), có thể vẫn kích hoạt tùy trình duyệt.
27. **Thay DOM bằng `outerHTML`-swap (không phải `innerHTML`) khi phần tử con có `id` mà code khác dùng `document.getElementById` để tìm** — `outerHTML` giữ nguyên `id` trên phần tử mới nên các lần gọi `getElementById` sau đó vẫn thấy đúng phần tử (nhưng listener gắn trực tiếp lên nó thì mất — phải ủy quyền sự kiện lên phần tử cha ổn định, xem §4.5).
28. **So khớp giá phải dùng "giá hiệu lực" (`SalePrice ?? Price`), không phải `Price`** — nếu không, sản phẩm đang giảm giá sẽ rơi vào sai khoảng lọc (giá hiển thị trên card là giá hiệu lực, lọc theo `Price` sẽ ra kết quả người dùng thấy vô lý).
29. **`WebMvc` tham chiếu thẳng `Application`** (không chỉ gọi API qua `ApiClient`) → hằng số/công thức nghiệp vụ đơn giản dùng chung cả hai phía (ví dụ `ShippingMethods`) nên đặt trong `Application/Common`, KHÔNG lặp lại công thức ở MVC — tránh lặp lại kiểu "Bám ĐÚNG công thức server thật" bằng comment nhắc nhở như đã làm với ngưỡng miễn ship trước Sprint B3.
30. **`ViewBag`/tổng tiền phải được set lại ở MỌI nhánh trả về cùng một View`** — `CheckoutController.Place` từng chỉ set `ViewBag.ShippingFee/Discount/Total` ở nhánh GET `Index`, quên set khi POST thất bại rồi `return View("Index", vm)`, khiến trang hiện "0đ" sai. Gộp logic dùng chung vào một hàm private là cách tránh lặp bẫy này.
31. **Script `<script>` chèn vào DOM qua `innerHTML` (kể cả qua `fetch().then(html => el.innerHTML = html)`) KHÔNG tự chạy** — trình duyệt không thực thi thẻ script được gắn theo cách này (khác với script có sẵn khi tải trang). Mọi tương tác của nội dung nạp qua modal AJAX (partial `_ProductForm`, …) phải xử lý bằng ủy quyền sự kiện đặt sẵn ở `_AdminLayout.cshtml` (nghe trên `#adminModalBody`), không đặt `<script>` trong chính partial.
32. **`<img src="~/@absoluteUrl">` (Razor tilde-slash) không nhận ra URL tuyệt đối** — `~/` chỉ thay bằng PathBase của ứng dụng rồi NỐI THẲNG phần còn lại, nên `~/http://host/x.jpg` ra `/http://host/x.jpg` (vỡ ảnh). Ảnh có thể ở origin khác (Web API, Sprint B4) phải qua helper chuẩn hóa (`ImageUrl.Resolve`) và bỏ hẳn `~/`, dùng `src="@resolved"` với đường dẫn `/`-tuyệt-đối hoặc URL đầy đủ.
33. **`<img>` hiển thị ảnh khác origin không cần CORS** (CORS chỉ áp dụng cho `fetch`/`XMLHttpRequest`/canvas readback) — không cần sửa `Cors:AllowedOrigins` chỉ vì thêm ảnh từ origin khác, dễ tưởng nhầm là phải cấu hình.

---

## 10. Quy trình chuẩn mỗi việc

1. Xác định mã FR/NFR (§6) và việc trong lộ trình (§7).
2. Đọc trang tĩnh + hàm init tương ứng trong `main.js`/`enhance.js` (nếu có UI).
3. Kiểm DTO/API có đủ field; kiểm dữ liệu thật trong DB (`sqlcmd -I`) — tránh lọc ra rỗng.
4. Backend: DTO ở `Application/DTOs`, interface ở `Application/Interfaces/Services`, service ở `Services/Services`, đăng ký DI ở `Services/Extensions/ServiceCollectionExtensions.cs`; lỗi nghiệp vụ ném `BusinessException`; API luôn lọc theo `UserId` trong token khi là dữ liệu cá nhân.
5. View bám nguyên markup, đổi id nguy hiểm, JS riêng trong `@section Scripts`; grep `style="` = 0.
6. Dừng server → `dotnet build` (0 warning) → `dotnet test` (hiện 144/144).
7. Chạy 2 app, kiểm bằng DOM/console + chụp ảnh; test luồng ghi thật rồi **dọn dữ liệu test**.
8. **Git:** tạo nhánh `feature/<việc>` từ `main` → commit phạm vi `ichiE_Shop_API/` + `docs/ban-giao-ui-mvc.md` (không kéo file tĩnh ở root) → push → PR vào `main` → merge (merge commit) → kéo `main` → xóa nhánh local + remote.
9. Cập nhật README, `doi-chieu-de-cuong.md`, văn bản này (Definition of Done §7.1).

**Chạy dev:** `.claude/launch.json` → `ichie-api` (:5100, Swagger `/swagger`), `ichie-mvc` (:5200, admin `/Admin`). DB: `IchiEShopDb_Code` (tự migrate + seed khi API khởi động); test integration dùng `IchiEShopDb_IntegrationTest`.
**Tài khoản demo:** `admin`/`Admin@123` (Admin) · `khach`/`Khach@123` (Customer).

---
*Bàn giao bởi 01 · Hiến pháp ichiE Shop v1.0 — Mục 6/7/8/9.*
