# BÀN GIAO — Chuyển bản thiết kế tĩnh → MVC (ichiE Shop)

> Cập nhật: 2026-09-24 · Nhánh: `feature/customer-account-features` (sau khi PR #5 đã merge vào `main`) · Người bàn giao: 01 (Claude)
> Đọc kèm: `docs/hien-phap-code.md` (Mục 6/7/8/9).

---

## 0. Nhiệm vụ

Port thiết kế tĩnh `E:\ichiE_Shop\*.html` + `admin\*.html` sang Razor/MVC ở
`ichiE_Shop_API\src\IchiEShop.WebMvc` — **bê nguyên markup + class BEM + token CSS + hiệu ứng**,
chỉ thay dữ liệu giả bằng **dữ liệu thật từ DB qua API**. Không bịa giao diện, không inline style.

---

## 1. Tiến độ tổng quan (đo thật 2026-09-23)

| Khu vực | Đã xong | Còn lại |
|---|---|---|
| Chrome dùng chung (_Layout, _AdminLayout) | ✅ 2/2 | — |
| Public | ✅ 14/14 (toàn bộ web tĩnh publish) | — |
| Admin (13 trang) | ✅ 13/13 (toàn bộ `admin/*.html`: + **Hồ sơ**, **Đăng nhập**) | — |

Build 0 warning · test **76/76 pass**. Đợt "tài khoản khách" (hủy đơn, sổ địa chỉ, yêu thích, voucher) **có đụng backend** — xem §3.4.
Riêng đợt Account (Profile) có **đụng WebApi** một cách có chủ đích: mở rộng `AuthResponseDto` +
`AuthController` với 2 endpoint mới (`PUT api/auth/me`, `POST api/auth/change-password`) để expose
field thật đã có sẵn trên `ApplicationUser` (Phone/DOB/Gender/CreatedAt/EmailConfirmed) — không đụng
Entity/Migration, chỉ Application/DTOs + WebApi/Controllers. Xem §3.1 dòng cuối để biết ranh giới
"thêm API nhỏ hợp lý" vs "bịa cả subsystem mới".
Đợt Admin (Dashboard/Products/Orders) **không đụng WebApi/Entity** — 3 controller admin này đã có
sẵn logic thật từ trước (chỉ là UI đang mặc skin GitHub-tối ad-hoc), việc port chỉ là thay `<style>`
GitHub-tối bằng class thật của `admin.css` + gộp Create/Edit sản phẩm vào modal AJAX.

---

## 2. ĐÃ LÀM (đã commit + push)

| Commit | Nội dung |
|---|---|
| `eccc72a` | Chrome + Home + Products + Cart-drawer + Cart/Index |
| `0dc60fb` | Checkout/Index + Checkout/Success |
| `b4afbe2` | Auth/Login (double-slider gộp 1 trang) |
| `037d91b` | Community/Index + Community/Post |
| `0afda03` | Home/About + Home/Contact (3 tab, 3 API submit thật) |
| `7fae2a4` | Account/Profile + Account/MyOrders + Account/OrderDetail (kèm API mới: update profile, đổi mật khẩu) |
| `fe2008d` | Admin/Dashboard + Admin/Products (modal CRUD) + Admin/Orders — skin GitHub-tối → `admin.css` thật |
| *(mới)* | Admin/Coupons (modal CRUD) + Admin/Blog + Admin/Consignment + Admin/Contact — nốt 4 nghiệp vụ admin còn lại; JS modal chuyển vào `_AdminLayout`, thêm `_AdminPagination` dùng chung |
| *(mới)* | Admin/Categories + Admin/Suppliers (modal CRUD) + Admin/Users (chỉ Admin) — kèm API ghi mới cho Categories/Suppliers và `api/users` (+15 test), sửa lỗi `UnitOfWork.Dispose` |
| *(mới)* | Admin/Revenue — báo cáo doanh thu tính từ đơn thật, kèm `api/revenue` (chỉ Admin) |
| *(mới)* | Admin/Login (`/Admin/Login`) + Admin/Profile — trang đăng nhập admin riêng, hồ sơ + đổi mật khẩu, dropdown hồ sơ ở topbar; tách `CookieSignInService` dùng chung |
| *(mới)* | Tài khoản khách: tự hủy đơn (+ hoàn kho), sổ địa chỉ (Profile + Checkout), yêu thích (tim trên card + Profile), voucher khả dụng — backend + UI + test (§3.4) |

### 2.1 Chrome dùng chung — `_Layout.cshtml`
- Khôi phục đủ chrome của 14 trang tĩnh: `scroll-progress`, `announce-bar`, `search-suggest` (bị sót lần đầu).
- **BEST SELLER** ở nav-rail: `NavDataService` (cache 10', top 5 theo `SoldCount` thật).
- Nút giỏ `#openCart` + `#cartBadge` mở cart-drawer (thay link thẳng `/Cart`).
- `ViewData["MainClass"]` gắn class trang vào `<main>` (pattern `.main.<page>-page`).
- `asp-append-version` cho `main.js`/`enhance.js` (cache-bust — xem §4 bẫy #3).
- Token CSRF ẩn dùng chung `#cartAntiForgeryForm`.

### 2.2 Trang public đã xong
| Trang tĩnh | View MVC | Data thật / điểm đáng chú ý |
|---|---|---|
| `index.html` | Home/Index | series-row (seed Icon 3 series), sale-carousel (`ProductStatus=="Sale"`) |
| `products.html` | Products/Index | lọc/sort/phân trang client-side; Grade/Scale option lấy từ data thật |
| `detail.html` | Products/Detail | gallery/tabs/review + sản phẩm tương tự |
| (drawer) | _Layout + main.js | giỏ đồng bộ session server qua AJAX, fly-to-cart, "Mua ngay"→Checkout |
| `cart.html` | Cart/Index | coupon thật (`api/coupons/validate`), gợi ý SP bán chạy thật |
| `checkout.html` | Checkout/Index | đặt hàng thật, Province/District, coupon dùng chung |
| `order-success.html` | Checkout/Success | đơn thật, tracker theo `OrderStatus` thật |
| `auth.html` | Auth/Login (Layout=null) | login/register AJAX thật, `UserName = Email` |
| `community.html` | Community/Index | hero/blog/chợ 2nd, lọc client-side |
| `post.html` | Community/Post | mục lục tự sinh, latest/topics/related thật |
| `404.html` | Shared/Error | sạch sẵn |
| `about.html` | Home/About | stats `data-count` Sản phẩm/Danh mục lấy thật từ `api/products` (TotalItems) + `api/categories` (active count) |
| `contact.html` | Home/Contact | 3 tab AJAX thật: Liên hệ chung (`api/contact`), Gửi bài viết (`api/blog/submit`), Ký gửi đồ 2nd (`api/consignment/submit`) — select "Chủ đề"/"Danh mục" render từ `api/blog/categories`/`api/categories` |
| `profile.html` | Account/Profile | Hero + stats thật từ `api/auth/me` + `api/orders/mine`; tab "Thông tin cá nhân" và "Đổi mật khẩu" AJAX thật (2 API **mới**: `PUT api/auth/me`, `POST api/auth/change-password`); đã **bỏ hẳn** khối điểm thưởng/hạng thành viên giả (không có bảng loyalty trong DB) — xem §3.3 lý do. Sổ địa chỉ, yêu thích, voucher khả dụng nay đã thật (§3.4) |
| `order-history.html` | Account/MyOrders | danh sách đơn thật `api/orders/mine`, lọc theo trạng thái thật (Pending/Confirmed/Delivering/Completed/Cancelled) — đã bỏ nút "Sắp xếp" và phân trang giả (không có API hỗ trợ) |
| `order-detail.html` | Account/OrderDetail | `.detail-tracker` 4 mốc map theo `OrderStatus` thật (bám cách làm ở Checkout/Success); nút "Hủy đơn hàng" hủy thật (chỉ hiện khi `OrderStatus=="Pending"`, hoàn kho) — xem §3.4 |
| `admin/dashboard.html` | Admin/Dashboard | `.admin-stat-card` × 5, data thật đã có sẵn từ trước (chỉ reskin) |
| `admin/products.html` | Admin/Products (Index+Create+Edit+_ProductForm) | reskin `.admin-table`/`.admin-field`; **Create/Edit gộp vào modal AJAX thật** (`#adminModal`, fetch GET load form, fetch POST lưu, lỗi validate swap lại modal, thành công reload) — đã test full CRUD thật qua UI |
| `admin/orders.html` | Admin/Orders (Index+Detail) | reskin `.admin-table`/`.admin-timeline`/`.admin-kpi`; backend đã đúng từ trước, chỉ đổi UI. Timeline lịch sử đơn dùng đúng `.admin-timeline` có sẵn trong admin.css |
| `admin/coupons.html` | Admin/Coupons (Index+Create+Edit+_CouponForm) | modal CRUD thật (tạo/sửa/xóa, validate server swap lại modal) — cùng pattern Products; đã test CRUD thật qua UI rồi xóa dữ liệu test |
| `admin/posts.html` | Admin/Blog (Index+Detail) | lọc trạng thái/nguồn/tìm kiếm thật; Detail có Duyệt & đăng / Từ chối / chuyển trạng thái. `@Model.Content` vẫn Razor-encode (chống stored XSS). Bỏ 4 stat-card & cột thumbnail trong list của bản tĩnh vì list-API không trả tổng theo trạng thái/thumbnail (không bịa số) |
| `admin/used-items.html` | Admin/Consignment (Index+Detail) | định giá & mở bán (`SetPricing`), từ chối, đánh dấu đã bán; bỏ stat-card (không có API tổng hợp) và nút "Thêm tin 2nd" (tin chỉ đến từ form ký gửi của khách) |
| `admin/contacts.html` | Admin/Contact (Index+Detail) | Detail: Bắt đầu xử lý / Đã xử lý / Mở lại; `Code` có thể null với dữ liệu seed → hiển thị `#Id` |
| `admin/categories.html` | Admin/Categories (Index+Create+Edit+_CategoryForm) | modal CRUD thật; cột "Sản phẩm" là số thật (`ProductCount`); xóa danh mục còn sản phẩm bị chặn kèm thông báo |
| `admin/suppliers.html` | Admin/Suppliers (Index+Create+Edit+_SupplierForm) | modal CRUD thật; bỏ upload logo (không có cột logo) |
| `admin/users.html` | Admin/Users (Index+Create+Edit+_UserForm) | chỉ Admin; lọc vai trò/trạng thái/tìm kiếm, khóa/mở khóa qua modal sửa; xem §3.2 để biết ranh giới |
| `admin/revenue.html` | Admin/Revenue (Index) | 4 stat-card + bảng theo tháng từ đơn thật; bỏ "Thêm/Sửa/Xóa báo cáo" và cột "Ghi chú" của bản tĩnh (báo cáo là số liệu tính, không nhập tay); chỉ Admin |
| `admin/login.html` | Admin/Login (Layout=null, `/Admin/Login`) | AJAX đăng nhập thật; chỉ Admin/Staff được tạo phiên (khách đúng mật khẩu vẫn bị từ chối, không cấp cookie); `returnUrl` chỉ nhận URL nội bộ `/Admin/...`; không điền sẵn tài khoản/mật khẩu demo; nhận cả email lẫn tên đăng nhập |
| `admin/profile.html` | Admin/Profile (Index + modal Edit/Password) | hero + 3 stat-card + thông tin thật từ `api/auth/me`; sửa họ tên/SĐT (giữ nguyên ngày sinh/giới tính hiện có), đổi mật khẩu qua modal; bỏ số liệu giả "Phiên đăng nhập/Quyền quản lý/Tác vụ hôm nay", panel "Hoạt động gần đây" (không có audit log) và "Cài đặt nhanh"; ảnh đại diện = chữ cái đầu (không có upload) |

### 2.3 Vá bảo mật kèm theo
- `[ValidateAntiForgeryToken]` cho Cart Add/Update/Remove/ApplyCoupon, Checkout/Place, Auth Login/Register (trước đó token có emit nhưng không validate).
- **Chặn stored XSS** ở Community/Post: chỉ `Html.Raw(Content)` khi `Source=="Team"`; bài `Community` luôn Razor-encode. Đã test inject `<script>` thật → không chạy.

---

## 3. CHƯA LÀM

### 3.1 Public — 0/14, toàn bộ đã xong (xem §2.2)
Ghi chú kỹ thuật rút ra khi làm `about`/`contact`/`profile`/`order-history`/`order-detail` — tham khảo khi làm Admin:
- Đổi id của form nếu main.js có hàm mock hijack submit (`#contactForm`→`#contactGeneralForm`, `#articleForm`→`#communityArticleForm`, `#sellForm`→`#contactSellForm`) để hàm cũ early-return — nhưng **giữ nguyên** mọi `name=` attribute của input (JS tự map field khi build `URLSearchParams` cho fetch, không cần khớp PascalCase server).
- Giữ nguyên `initContactTabs()`, `initProfileAccount()`, `initOrderHistoryTabs()` (class/data-attribute-based, không đụng data giả) — không cần đổi gì, không cần "cần kiểm" như note cũ.
- Pattern AJAX dùng chung toàn bộ workstream: `Json(new { success, message })` phía Controller, CSRF qua `@Html.AntiForgeryToken()` render tay trong từng `<form>` (không dùng asp-* nên tag helper không tự sinh token), fetch `application/x-www-form-urlencoded` + header `X-Requested-With: XMLHttpRequest`.
- Upload ảnh (`#articlePhotos`/`#sellPhotos`) — backend **chưa có** endpoint upload file → giữ UI đếm ảnh (mock), không gửi lên server.
- **Lưu ý CSS trùng tên:** repo có 2 bản `assets/css/*` — bản gốc ở root (`E:\ichiE_Shop\assets\`, thuộc workstream web tĩnh, cố ý chưa commit) và bản MVC thật sự chạy ở `ichiE_Shop_API\...\WebMvc\wwwroot\assets\`. Sửa CSS phải áp cả 2 file hoặc chỉ áp bản `wwwroot` (bản MVC dùng) rồi bỏ qua bản root khi commit — **chỉ commit bản `wwwroot`**, đừng git add nhầm bản root.
- **Nguyên tắc "không bịa dữ liệu" áp cho cả bố cục, không chỉ nội dung text.** Ở `profile.html`, khối điểm thưởng/hạng thành viên (`.account-hero__progress`/`.account-hero__points-card`) không có bảng loyalty trong DB → **bỏ hẳn 2 khối** thay vì hiện số giả. Vì `.account-hero{grid-template-columns:160px 1fr auto}` gốc định sẵn cho 3 con, bỏ 2 khối làm layout vỡ (chỉ còn 160px, thừa 2 track trống) → phải thêm `.account-hero--dashboard{grid-template-columns:1fr}` trong `wwwroot/assets/css/components.css`. Cùng lý do đã bỏ nút "Sắp xếp"/phân trang giả ở `order-history.html` (API không hỗ trợ).
- Khi 1 phần thiết kế thật sự cần dữ liệu nhưng chưa có API (VD trang cá nhân thật cần đổi mật khẩu/cập nhật hồ sơ), **cân nhắc thêm API mới nếu field đã có sẵn trên Entity** (VD `ApplicationUser.PhoneNumber/DateOfBirth/Gender/CreatedAt/EmailConfirmed` đã tồn tại nhưng `AuthResponseDto` chưa expose) — khác với việc bịa hẳn 1 subsystem mới (Wishlist/Address book) chỉ vì Entity có sẵn field nhưng **chưa có Service/Controller nào cả** → trường hợp đó giữ UI + note "đang phát triển" thay vì tự ý xây cả CRUD mới (xem §3.3).

### 3.2 Admin — 13/13 trang đã xong (xem §2.2)

**Đăng nhập admin (`/Admin/Login`):** cookie auth chuyển hướng `/Admin/**` chưa đăng nhập → `/Admin/Login?returnUrl=…`, tài khoản đã đăng nhập nhưng không phải Admin/Staff → `/Admin/Login?denied=1` (Program.cs `OnRedirectToLogin`/`OnRedirectToAccessDenied`); các khu khác vẫn dùng `/Auth/Login`. Logic tạo cookie tách thành `Services/CookieSignInService` dùng chung với `AuthController`. `returnUrl` chỉ chấp nhận đường dẫn nội bộ bắt đầu bằng `/Admin` (chống open-redirect). Đăng xuất vẫn là `POST /Auth/Logout` (về trang chủ).

**Doanh thu (`api/revenue`, chỉ Admin — Staff bị 403):** `IRevenueService`/`RevenueService` tính từ bảng `Orders` (đã loại đơn xóa mềm). *Doanh thu* = tổng `GrandTotal` đơn `Completed`, gom theo **tháng tạo đơn** (chưa có ngày hoàn tất riêng; `OrderStatusHistory.Status` là chuỗi tự do nên không dựa vào được). Đơn `Cancelled` không tính. *Doanh thu dự kiến* = đơn `Pending/Confirmed/Delivering` trong cùng cửa sổ. Bảng luôn liên tục theo tháng (tháng không có đơn hiện 0 đ), tăng trưởng = so với tháng liền trước, `null` (hiện "—") khi tháng trước không có doanh thu. Tham số `months` 1–24 (UI: 3/6/12/24). Đã đối chiếu số liệu với DB thật (1.880.000 đ tháng 06/2026; dự kiến 4.479.000 đ = 4.070.000 + 409.000).

**Đợt Danh mục / Nhà phân phối / Tài khoản đụng backend có chủ đích** (3 trang này chưa có API ghi, khác 7 trang trước):
- `CategoriesController`/`SuppliersController` (WebApi): thêm POST/PUT/DELETE `[Authorize(Roles="Admin,Staff")]`; `ICategoryService`/`ISupplierService` thêm Create/Update/Delete + `SaveCategoryDto`/`SaveSupplierDto`. `CategoryDto.ProductCount` (đếm sản phẩm chưa xóa mềm), `SupplierDto.Address`. Slug danh mục / tên NCC phải duy nhất; xóa bị chặn khi còn sản phẩm (kể cả đã xóa mềm — `IgnoreQueryFilters`) hoặc còn danh mục con. Trạng thái NCC giới hạn 4 giá trị khớp seed: `Đối tác chính`, `Đang nhập`, `Pre-order`, `Tạm dừng`.
- `UsersController` (WebApi, **chỉ Admin**, Staff bị 403): danh sách phân trang + lọc, tạo (email = tên đăng nhập), sửa họ tên/SĐT/vai trò/trạng thái. **Không** có xóa (khóa thay vì xóa), **không** sửa email/mật khẩu. Không cho tài khoản đang đăng nhập tự đổi vai trò/khóa chính mình. Vai trò: `Admin`/`Staff`/`Customer`; trạng thái: `Active`/`Locked` (login đã chặn `Locked`). Đã bỏ khối "quyền truy cập admin" (checkbox permissions) và avatar của thiết kế tĩnh vì không có mô hình phân quyền chi tiết/upload trong DB.
- **Giới hạn đã biết:** khóa tài khoản chỉ chặn đăng nhập mới; JWT/cookie đã cấp vẫn dùng được đến khi hết hạn. Thông báo lỗi mật khẩu yếu là tiếng Anh mặc định của Identity (giống trang đăng ký).
- **Sửa lỗi gốc `UnitOfWork.Dispose`:** trước đây gọi `ApplicationDbContext.DbContext.Dispose()` — getter tạo context lười nên request lỗi *trước khi chạm DB* (vd `BusinessException` khi validate trạng thái) làm dựng context từ scope đang bị hủy → `ObjectDisposedException`, response hỏng. Nay chỉ dispose transaction; vòng đời DbContext do DI quản lý.
- Test mới: `CategorySupplierServiceTests` (12 unit) + 3 integration test (`Categories_*`, `Suppliers_Crud_*`, `Users_*`).
- Sidebar: mục "Tài khoản" chỉ hiện với role Admin.
Toàn bộ 13 trang `admin/*.html` đã port, dùng `admin.css` + class `.admin-*`, 0 inline style.

**Pattern modal CRUD (Products + Coupons) — tái dùng nếu sau này thêm CRUD admin mới (categories/suppliers/users):**
- `AdminBaseController` giờ có sẵn `protected bool IsAjax()` và `protected string? FirstModelError()` — dùng chung cho mọi controller admin, không cần tự viết lại.
- GET Create/Edit: `return IsAjax() ? PartialView("_XxxForm", vm) : View(vm);`
- POST Create/Edit: khi `!ModelState.IsValid` → trả `PartialView` (swap lại modal, giữ dữ liệu + lỗi); khi thành công → `IsAjax() ? Json(new { success = true }) : RedirectToAction(...)`.
- Partial `_XxxForm.cshtml` tự chứa `<form id="xxxForm" method="post" asp-action="..." asp-route-id="...">` + `@Html.AntiForgeryToken()` + nút Lưu/Hủy — để dùng được cả khi render full-page (Create.cshtml/Edit.cshtml chỉ còn `<partial name="_XxxForm" model="Model" />`) lẫn khi fetch vào modal.
- Nút Hủy dùng `<a asp-action="Index" data-close-modal>` (vừa đóng modal vừa là link thật khi ở full-page).
- JS modal **đã nằm sẵn trong `_AdminLayout.cshtml`** (không cần `@section Scripts` ở từng trang): `[data-modal-url]`/`[data-modal-title]` mở modal qua fetch GET; submit ủy quyền (event delegation) trên `#adminModalBody` bắt submit của mọi form vừa inject, POST bằng `FormData` + header `X-Requested-With`; response `application/json` → reload trang, response HTML → swap lại `#adminModalBody` (giữ lỗi validate). Chỉ cần đặt `data-modal-url` lên nút.
- Controller dùng helper riêng kiểu `FormResult(vm)` (set ViewBag + `IsAjax() ? PartialView : View`) như `CouponsController`.
- Phân trang: dùng partial dùng chung `Shared/_AdminPagination.cshtml` (giữ nguyên query lọc, chỉ đổi `page`): `@await Html.PartialAsync("_AdminPagination", (Model.Page, Model.TotalPages, Model.TotalItems), new ViewDataDictionary(ViewData) { { "Unit", "sản phẩm" } })`.
- **Bẫy đã gặp:** `asp-validation-summary`/`asp-validation-for` render `class="validation-summary-valid"`/`"field-validation-valid"` khi không có lỗi — nếu style class đó bằng `.admin-badge` (pill luôn có nền/padding) sẽ hiện thanh màu rỗng dù không có lỗi. Phải thêm CSS ẩn hẳn 2 class `-valid` này (`.admin-form-error:not(.validation-summary-valid)`, `.field-validation-valid{display:none}`) — đã có sẵn trong `admin.css`, chỉ cần tái dùng đúng class `admin-form-error`/`field-validation-error`.

### 3.3 Việc lặt vặt
- Chức năng "Quên mật khẩu" ở Auth vẫn là demo (backend chưa có gửi mail reset).
- 47 file của workstream **web tĩnh** ở root (`*.html`, `assets/`, `admin/`, `database/`, `docs/` khác, `.gitignore`…) **chưa commit** — cố ý tách, chờ quyết nhánh riêng.
- Ảnh đại diện (Profile khách/admin) chưa có upload; khóa tài khoản chỉ chặn đăng nhập mới (token/cookie đã cấp còn hiệu lực đến khi hết hạn).

### 3.4 Đợt "tài khoản khách" (Hủy đơn / Sổ địa chỉ / Yêu thích / Voucher) — ĐÃ XONG
Trước đây 4 việc này bị bỏ vì thiếu backend; nay đã dựng đủ (có đụng backend + test, không đụng Entity/Migration — `Address`/`Wishlist` đã có sẵn):
- **Khách tự hủy đơn:** `PUT api/orders/{code}/cancel` (Authorize). Chỉ đơn **của chính mình** (mã + `UserId` từ token; đơn người khác/không tồn tại đều 404) và còn `Pending`; hoàn `StockQuantity`/`SoldCount` và lượt dùng coupon, ghi lịch sử. Nút "Hủy đơn hàng" thật ở `Account/OrderDetail` (thay link "Yêu cầu hủy đơn"). **Hủy bởi admin** (`UpdateStatusAsync` → `Cancelled`) cũng hoàn kho và nay **không cho mở lại đơn đã hủy** (tồn kho đã hoàn trả); tên trạng thái được chuẩn hóa hoa/thường. Đơn khách vãng lai (không `UserId`) không tự hủy được — phải liên hệ shop.
- **Sổ địa chỉ:** `api/addresses` (Authorize, luôn theo `UserId` trong token) — danh sách/tạo/sửa/xóa/đặt mặc định; tối đa 10 địa chỉ; địa chỉ đầu tiên tự là mặc định; xóa địa chỉ mặc định → địa chỉ mới nhất còn lại thành mặc định. UI ở tab "Sổ địa chỉ" của Profile (form inline + thẻ địa chỉ) và card "Địa chỉ mặc định" ở Tổng quan. **Checkout** điền sẵn địa chỉ mặc định và có ô chọn nhanh từ sổ địa chỉ (chỉ với khách đã đăng nhập). Entity `Address` không có cột "nhãn" (Nhà riêng/Văn phòng) nên thẻ hiển thị tên người nhận thay cho nhãn của bản tĩnh; Tỉnh/Quận dùng cùng danh sách 4 giá trị như Checkout.
- **Yêu thích:** `api/wishlist` (Authorize) — danh sách sản phẩm, `ids`, `PUT {productId}` (idempotent), `DELETE {productId}`; bỏ qua sản phẩm đã xóa mềm. Nút trái tim `.js-wish` (partial `Shared/_CardQuick.cshtml`, đúng `cardQuickActions` của thiết kế) được **khôi phục** trên card ở Home, Products, Sản phẩm liên quan (Detail); `main.js initWishlist` nạp `/Wishlist/Ids` để tô sẵn tim, bấm thì lưu qua `/Wishlist/Toggle`; khách chưa đăng nhập bấm → chuyển sang đăng nhập rồi quay lại (`<body data-auth>`). Tab "Danh sách yêu thích" + card "Wishlist gần đây" ở Profile hiển thị thật, có "Thêm vào giỏ" và "Bỏ yêu thích".
- **Voucher khả dụng:** `GET api/coupons/available` (Authorize) — `Active`, chưa hết hạn, còn lượt (cùng điều kiện với `ValidateAsync`, không xét đơn tối thiểu), DTO gọn (`AvailableCouponDto`, không lộ `UsedCount`/`UsageLimit`). Profile hiện số lượng ở stat-card, danh sách mã ở tooltip. Vẫn **không có** coupon gán riêng theo từng khách trong domain.
- Sau `location.reload()` ở Profile, tab đang mở được giữ qua `#hash` (main.js chỉ chuyển tab bằng click → mở lại ở sự kiện `load`).
- Test: `OrderCancelTests` (8), `AddressWishlistCouponTests` (10) + 2 integration → tổng **76/76**.

---

## 4. BẪY ĐÃ GẶP — đọc kỹ trước khi làm trang mới

1. **main.js ghi đè nội dung server-render.** Nhiều hàm init chỉ guard theo id/class rồi render bằng data giả (`D.x` rỗng vì MVC không nạp `products.js`) → xoá sạch nội dung thật. Đã gặp 5 lần: `#productGrid`, `#cartPageItems`, `#checkoutSubmit/#checkoutSubtotal…`, `#loginForm/#registerForm`, `#blogGrid/#usedGrid/#postArticle`.
   **Cách xử lý chuẩn:** đọc hàm init tương ứng trong `main.js` → đổi **đúng** id mà phần nguy hiểm bám vào, **giữ** id của phần an toàn (tab, toggle, carousel). Grep CSS trước để chắc không style theo id.
2. **Không feed `window.ICHIE` bằng data thật** dù trông gọn: các template main.js ghi thẳng vào `innerHTML` không escape → stored XSS với nội dung người dùng gửi.
3. **Browser cache main.js cũ** — sửa JS xong mà hành vi như chưa sửa: kiểm `performance.getEntriesByType('resource')` (`transferSize:0` = cache). Đã fix gốc bằng `asp-append-version`.
4. **`@(...)` trong `<script>` bị HTML-encode** (`'` → `&#x27;`) → SyntaxError làm chết cả khối script. Chuỗi JS phải dùng `@Html.Raw(System.Text.Json.JsonSerializer.Serialize(x))`.
5. **Thuộc tính `hidden` bị CSS đè** khi class có `display:flex` → dùng `.style.display` qua JS.
6. **`asp-for` + `value=` tay** trên cùng input có thể xung đột → hidden field dùng `name=` thuần.
7. **Tin server, không tin client:** phí ship do `OrderService` tự tính (`subtotal>=500k?0:30000`), nút "hỏa tốc 55k" chỉ là nhãn → tổng tiền hiển thị luôn theo công thức server.
8. **0 inline style trong Razor source** — kể cả khi static tự sinh `style=` bằng JS (ảnh nền, width thanh tiến trình): render `data-*` rồi gán qua JS.
9. Console log của tab cũ có thể tồn đọng qua các lần navigate → nghi lỗi đã fix vẫn hiện thì **mở tab mới**.
10. Sửa `.cshtml`/controller phải **dừng server** trước khi build (file exe bị khoá), rồi khởi động lại.

---

## 5. Quy trình chuẩn mỗi trang

1. Đọc trang tĩnh + hàm init tương ứng trong `main.js` (+ `enhance.js`).
2. Kiểm DTO/API thật có đủ field chưa; kiểm data thật trong DB (`sqlcmd`) — tránh lọc ra rỗng.
3. Viết view bám nguyên markup, render `@Model`, đổi id nguy hiểm, JS riêng trong `@section Scripts`.
4. Grep `style="` = 0.
5. Dừng server → `dotnet build` → `dotnet test` (76/76).
6. Chạy 2 app, verify bằng JS/DOM + console sạch + chụp ảnh; test luồng ghi thật (đặt hàng/đăng ký…) rồi **dọn dữ liệu test**.
7. Commit riêng phạm vi `ichiE_Shop_API/` (không kéo file tĩnh ở root), push `feature/backend-api`.

**Chạy dev:** `.claude/launch.json` → `ichie-api` (:5100), `ichie-mvc` (:5200).
**Tài khoản demo:** `admin`/`Admin@123` · `khach`/`Khach@123`.

---

## 6. Bước kế tiếp đề xuất

1. (Tùy chọn) Biểu đồ doanh thu; ngày hoàn tất đơn riêng để gom doanh thu theo tháng hoàn tất thay vì tháng tạo đơn.
2. (Tùy chọn) Upload ảnh đại diện/ảnh sản phẩm; gửi mail quên mật khẩu; chặn token/cookie của tài khoản vừa bị khóa (kiểm `Status` mỗi request).
3. Quyết nhánh cho 47 file web tĩnh ở root (cố ý chưa commit).

---
*Bàn giao bởi 01 · Hiến pháp ichiE Shop v1.0 — Mục 6/7/8/9.*
