# BÀN GIAO — Chuyển bản thiết kế tĩnh → MVC (ichiE Shop)

> Cập nhật: 2026-09-23 · Nhánh: `feature/backend-api` (HEAD sau khi commit Home/About + Home/Contact) · Người bàn giao: 01 (Claude)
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
| Public | ✅ 13 trang | ⏳ 3 file (`profile`, `order-history`, `order-detail`) |
| Admin (7 nghiệp vụ) | chỉ shell `_AdminLayout` | ⏳ 16 file · 166 inline + 13 `<style>` + 114 màu GitHub-tối |

Build 0 warning · test **36/36 pass** · **không đụng** Service/API/Entity/Migration/Test.

---

## 2. ĐÃ LÀM (đã commit + push)

| Commit | Nội dung |
|---|---|
| `eccc72a` | Chrome + Home + Products + Cart-drawer + Cart/Index |
| `0dc60fb` | Checkout/Index + Checkout/Success |
| `b4afbe2` | Auth/Login (double-slider gộp 1 trang) |
| `037d91b` | Community/Index + Community/Post |
| *(mới)* | Home/About + Home/Contact (3 tab, 3 API submit thật) |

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

### 2.3 Vá bảo mật kèm theo
- `[ValidateAntiForgeryToken]` cho Cart Add/Update/Remove/ApplyCoupon, Checkout/Place, Auth Login/Register (trước đó token có emit nhưng không validate).
- **Chặn stored XSS** ở Community/Post: chỉ `Html.Raw(Content)` khi `Source=="Team"`; bài `Community` luôn Razor-encode. Đã test inject `<script>` thật → không chạy.

---

## 3. CHƯA LÀM

### 3.1 Public — 3 file còn lại (0 inline mới, chrome đã qua _Layout)
| Trang tĩnh | View MVC | Inline | Ghi chú khảo sát sẵn |
|---|---|---|---|
| `profile.html` | Account/Profile | 9 | |
| `order-history.html` | Account/MyOrders | 5 | `initOrderHistoryTabs()` guard `#orderHistoryTabs`/`#orderHistoryList` — cần kiểm |
| `order-detail.html` | Account/OrderDetail | 24 | nhiều inline nhất |

**`about.html`/`contact.html` đã xong (xem §2.2).** Cách xử lý bẫy contact form đã áp dụng — tham khảo khi làm Account:
- Đổi id của cả 3 `<form>` (`#contactForm`→`#contactGeneralForm`, `#articleForm`→`#communityArticleForm`, `#sellForm`→`#contactSellForm`) để `initContactForm/initArticleForm/initSellForm` trong main.js early-return, không hijack submit thật — nhưng **giữ nguyên** mọi `name=` attribute của input (không cần khớp PascalCase server) vì JS tự map field khi build `URLSearchParams` cho fetch.
- Giữ nguyên `initContactTabs()` (class-based, an toàn) — không đổi `.contact-tabs`/`.contact-tab-panel[data-panel]`.
- Re-implement phần "chọn ảnh đếm số lượng" (upload box) bằng script riêng trong `@section Scripts` vì logic đó nằm chung trong `initArticleForm`/`initSellForm` bị bỏ qua.
- 3 form dùng chung pattern AJAX của `AuthController` (`IsAjax()` + `Json(new { success, message })`), CSRF qua `@Html.AntiForgeryToken()` render tay trong từng `<form>` (không dùng asp-* nên tag helper không tự sinh token).
- Upload ảnh (`#articlePhotos`/`#sellPhotos`) — backend **chưa có** endpoint upload file → giữ UI đếm ảnh (mock), không gửi lên server.
- **Lưu ý CSS trùng tên:** repo có 2 bản `assets/css/*` — bản gốc ở root (`E:\ichiE_Shop\assets\`, thuộc workstream web tĩnh, cố ý chưa commit) và bản MVC thật sự chạy ở `ichiE_Shop_API\...\WebMvc\wwwroot\assets\`. Sửa CSS phải áp cả 2 file hoặc chỉ áp bản `wwwroot` (bản MVC dùng) rồi bỏ qua bản root khi commit — **chỉ commit bản `wwwroot`**, đừng git add nhầm bản root.

### 3.2 Admin — 7 nghiệp vụ (nặng nhất)
Toàn bộ còn skin bịa GitHub-tối. Dựng lại bằng `admin.css` + class `.admin-*`, CRUD bằng **modal** (dùng `#adminModal` có sẵn trong `_AdminLayout`).

| Tĩnh admin | View | Ghi chú |
|---|---|---|
| `dashboard.html` | Dashboard/Index | KPI `.admin-kpi`, 5 số đã nối API thật |
| `products.html` | Products/Index | gộp Create/Edit/_ProductForm vào modal |
| `orders.html` | Orders/Index + Detail | |
| `posts.html` | Blog/Index + Detail | giữ nguyên chống XSS (`@Model.Content`) |
| `used-items.html` | Consignment/Index + Detail | |
| `contacts.html` | Contact/Index + Detail | |
| `coupons.html` | Coupons/Index | gộp Create/Edit/_CouponForm vào modal |

Chưa có view MVC tương ứng (ngoài phạm vi hiện tại): `categories`, `revenue`, `suppliers`, `users`, `profile`, `login` của admin.

### 3.3 Việc lặt vặt
- Chức năng "Quên mật khẩu" ở Auth vẫn là demo (backend chưa có gửi mail reset).
- 47 file của workstream **web tĩnh** ở root (`*.html`, `assets/`, `admin/`, `database/`, `docs/` khác, `.gitignore`…) **chưa commit** — cố ý tách, chờ quyết nhánh riêng.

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
5. Dừng server → `dotnet build` → `dotnet test` (36/36).
6. Chạy 2 app, verify bằng JS/DOM + console sạch + chụp ảnh; test luồng ghi thật (đặt hàng/đăng ký…) rồi **dọn dữ liệu test**.
7. Commit riêng phạm vi `ichiE_Shop_API/` (không kéo file tĩnh ở root), push `feature/backend-api`.

**Chạy dev:** `.claude/launch.json` → `ichie-api` (:5100), `ichie-mvc` (:5200).
**Tài khoản demo:** `admin`/`Admin@123` · `khach`/`Khach@123`.

---

## 6. Bước kế tiếp đề xuất

1. `profile.html`, `order-history.html`, `order-detail.html` → Account ×3.
2. Admin 7 nghiệp vụ + modal CRUD (xoá hết palette GitHub-tối).
3. Quyết nhánh cho 47 file web tĩnh ở root; cân nhắc mở PR `feature/backend-api → main`.

---
*Bàn giao bởi 01 · Hiến pháp ichiE Shop v1.0 — Mục 6/7/8/9.*
