# BÀN GIAO — Chuyển bản thiết kế tĩnh → MVC (ichiE Shop)

> Cập nhật: 2026-09-22 · Nhánh: `feature/backend-api` · Người bàn giao: 01 (Claude)
> Đọc kèm: `docs/hien-phap-code.md` (Mục 7/8/9) + plan `bạn-và-antigaviti-không-scalable`.

---

## 0. Một câu nhiệm vụ

**Chuyển (port) bản thiết kế tĩnh ở `E:\ichiE_Shop` sang các trang Razor/MVC ở
`E:\ichiE_Shop\ichiE_Shop_API\src\IchiEShop.WebMvc` — BÊ NGUYÊN markup + class BEM +
biến CSS + font + hiệu ứng, CHỈ thay dữ liệu tĩnh bằng `@Model`/`@foreach`.
KHÔNG bịa giao diện mới, KHÔNG đổi layout/màu/animation.**

---

## 1. Nguồn (source of truth) & Đích

| Vai trò | Đường dẫn |
|---|---|
| **NGUỒN — thiết kế thật (public)** | `E:\ichiE_Shop\*.html` |
| **NGUỒN — thiết kế thật (admin)** | `E:\ichiE_Shop\admin\*.html` |
| **NGUỒN — CSS gốc/tokens** | `E:\ichiE_Shop\assets\css\tokens.css`, `components.css`, `admin\css\admin.css` |
| **NGUỒN — JS hành vi** | `E:\ichiE_Shop\assets\js\main.js` (chứa template card, gallery, slider…) |
| **ĐÍCH — view public** | `...\WebMvc\Views\**\*.cshtml` |
| **ĐÍCH — view admin** | `...\WebMvc\Areas\Admin\Views\**\*.cshtml` |
| **ĐÍCH — asset đã copy** | `...\WebMvc\wwwroot\assets\**` (css/js/images/vendor) |

---

## 2. Luật bất di bất dịch (trích Hiến pháp — dán vào MỌI prompt Antigravity)

**Mục 8 — Tôn trọng thiết kế (Design Fidelity):**
- Bản HTML/CSS tĩnh là **"bản hợp đồng" giao diện** → code phục vụ thiết kế.
- Khi chuyển sang Razor: **giữ nguyên** markup, class BEM, biến màu, font, hiệu ứng;
  chỉ thay dữ liệu tĩnh bằng `@Model`/`@foreach`.
- ❌ KHÔNG đổi layout/màu/animation, KHÔNG "code lại cho nhanh".

**Mục 9 — .NET Handoff (TL;DR):**
> Giữ **markup + class + id + asset y nguyên**, chỉ thay data tĩnh bằng dữ liệu DB,
> chặn bảo mật ở server. Làm đúng vậy → giao diện tự khớp, JS tự chạy.
- 9.1 Component dùng chung (`brand-bar`/`nav-rail`/`site-footer`) cắt 1 lần dùng mọi nơi; active menu server-side.
- 9.2 Giữ `id`/class JS đang hook (hero slider, cart drawer, search, fly-to-cart, filter/sort…).
- 9.3 Auth: Login/Register CHUNG 1 khối double-slider, không tách 3 route redirect.
- 9.5 ĐỪNG đụng biến CSS gốc, tên class BEM, đường dẫn `assets/`, font Nunito, `@keyframes`.

**Mục 7 — Token màu bắt buộc (không hardcode hex):**
`--c-bg:#F5F8FC` · `--c-surface:#FFFFFF` · `--c-blue:#378ADD` · `--c-blue-dark:#185FA5`
· `--c-red:#E24B4A` (sale) · `--c-amber:#EF9F27` (badge) · font Nunito · `--radius:16px` · bóng mềm (không glow/neon).

**5 điều CẤM trong mọi prompt:**
1. CẤM viết `<style>` mới trong `.cshtml`.
2. CẤM thêm `style="..."` inline.
3. CẤM hardcode hex / đổi palette (đặc biệt palette GitHub-tối `#161b22/#1f6feb/#d0d7de/#24292f` mà bản cũ bịa ra).
4. CẤM đổi layout/cấu trúc/animation so với trang tĩnh.
5. CẤM bịa section/dữ liệu không có trong thiết kế.

---

## 3. Quy trình làm việc (01 ↔ Antigravity)

1. **01** mở đúng file tĩnh nguồn → soạn prompt (kèm 5 điều CẤM + tên file tĩnh + điểm bind `@Model`).
2. **Antigravity** code theo prompt (chỉ sửa `.cshtml` + asset).
3. **01 review**: mở browser MVC **so sánh trực tiếp với trang tĩnh** → khớp layout/màu/hiệu ứng; console sạch 404.
4. Nếu Antigravity hết token giữa chừng → 01 làm nốt.
5. **Verify chung**: `dotnet build` sạch + `dotnet test` vẫn 36/36 pass (view-only không được làm gãy backend).

Servers: API `:5100` (`ichie-api`), MVC `:5200` (`ichie-mvc`), tĩnh (`ichie-static`) — cấu hình ở `.claude/launch.json`.
Tài khoản demo: `admin`/`Admin@123` (Admin) · `khach`/`Khach@123` (Customer).

---

## 4. Ánh xạ tĩnh → MVC + TRẠNG THÁI (số liệu đo 2026-09-22)

Chỉ số vi phạm còn lại = số lần `style=` inline (mục tiêu → 0). Palette lệch & `<style>` chỉ còn ở admin.

### 4A. Chrome dùng chung
| Khối | View đích | Trạng thái |
|---|---|---|
| `index.html` (brand-bar + nav-rail + footer + cart-drawer) | `Views/Shared/_Layout.cshtml` | ✅ XONG — review PASS (UI-1b) |
| `admin/dashboard.html` (shell sidebar/topbar/modal chung) | `Areas/Admin/Views/Shared/_AdminLayout.cshtml` | ✅ XONG — review PASS (UI-1a); 0 inline, 0 palette lệch |

### 4B. Public views
| Tĩnh | View đích | Inline còn | Trạng thái |
|---|---|---|---|
| `index.html` | `Views/Home/Index.cshtml` | 0 | ✅ XONG — review PASS. *Đã tạm bỏ series-row + sale-carousel* (xem §5) |
| `detail.html` | `Views/Products/Detail.cshtml` | 0 | ✅ ĐÃ CONVERT (gallery/panel/tabs/review server-side). *Tạm bỏ variants + related* (xem §5). **Cần review runtime** |
| `404.html` | `Views/Shared/Error.cshtml` | 0 | ✅ sạch |
| — | `Views/Home/Privacy.cshtml` | 0 | ✅ sạch |
| `products.html` | `Views/Products/Index.cshtml` | 11 | ⏳ CHƯA convert |
| `cart.html` | `Views/Cart/Index.cshtml` | 12 | ⏳ CHƯA |
| `checkout.html` | `Views/Checkout/Index.cshtml` | 17 | ⏳ CHƯA |
| `order-success.html` | `Views/Checkout/Success.cshtml` | 8 | ⏳ CHƯA |
| `community.html` | `Views/Community/Index.cshtml` | 17 | ⏳ CHƯA |
| `post.html` | `Views/Community/Post.cshtml` | 7 | ⏳ CHƯA |
| `about.html` | `Views/Home/About.cshtml` | 16 | ⏳ CHƯA |
| `contact.html` | `Views/Home/Contact.cshtml` | 16 | ⏳ CHƯA |
| `auth.html` (double-slider) | `Views/Auth/Login.cshtml` (+`Register.cshtml`) | 7 + 8 | ⏳ CHƯA — theo Mục 9.3 gộp double-slider, giữ 2 POST |
| `profile.html` | `Views/Account/Profile.cshtml` | 9 | ⏳ CHƯA |
| `order-history.html` | `Views/Account/MyOrders.cshtml` | 5 | ⏳ CHƯA |
| `order-detail.html` | `Views/Account/OrderDetail.cshtml` | 24 | ⏳ CHƯA |

**Tổng public còn lại: 13 file, 157 inline `style=`, 0 `<style>`.**

### 4C. Admin views (Areas/Admin) — ⚠️ TOÀN BỘ CÒN LÀ SKIN BỊA (GitHub-tối)
Hiện trạng: **166 inline `style=` + 13 khối `<style>` + 114 lần palette GitHub-tối** trên 13 file.
→ Cần dựng lại bằng `admin.css` + class `.admin-*`, **CRUD bằng MODAL** như trang tĩnh.

| Tĩnh admin | View đích | Ghi chú |
|---|---|---|
| `admin/dashboard.html` | `Dashboard/Index.cshtml` | KPI `.admin-kpi` (số thật giữ nguyên) |
| `admin/products.html` | `Products/Index.cshtml` | bảng `.admin-table` + **modal** thêm/sửa → gỡ `Create.cshtml`/`Edit.cshtml`/`_ProductForm.cshtml` (đưa vào modal) |
| `admin/orders.html` | `Orders/Index.cshtml` + `Detail.cshtml` | bảng + chi tiết/đổi trạng thái |
| `admin/posts.html` | `Blog/Index.cshtml` + `Detail.cshtml` | duyệt/từ chối |
| `admin/used-items.html` | `Consignment/Index.cshtml` + `Detail.cshtml` | định giá modal |
| `admin/contacts.html` | `Contact/Index.cshtml` + `Detail.cshtml` | đổi trạng thái |
| `admin/coupons.html` | `Coupons/Index.cshtml` | bảng + **modal** thêm/sửa → gỡ `Create/Edit/_CouponForm` |

Modal dùng chung đã có sẵn ở `_AdminLayout.cshtml` (`#adminModal`, `window.openModal/closeModal`).

---

## 5. 2 điểm "TẠM BỎ" — cần bạn QUYẾT (không phải bịa, là thiếu data)

Đây là các khối trong trang tĩnh vốn **được JS đổ dữ liệu từ `assets/js/data/products.js`** (MVC cố tình
không nạp file này vì data giờ ở DB), hoặc **cần data mà controller chưa cấp**. Chúng đã được đánh dấu
`@* TẠM BỎ … *@` ngay trong view, KHÔNG bị xóa lén:

| Khối | Ở view | Vì sao tạm bỏ | Cách làm 100% khớp |
|---|---|---|---|
| `series-row` + `sale-carousel` | `Home/Index.cshtml` | render bằng JS từ `products.js`; MVC không nạp file đó | Controller cấp thêm: list sản phẩm Sale + gom theo Series → `@foreach` server-side |
| `.product-detail__variants` | `Products/Detail.cshtml` | DTO không mô hình hóa biến thể (mỗi bản = 1 SKU riêng) | Bỏ hẳn hợp lệ (đúng mô hình dữ liệu) — HOẶC thêm bảng variant nếu muốn |
| `#relatedGrid` (SP tương tự) | `Products/Detail.cshtml` | controller chưa cấp danh sách related | `ProductsController.Detail` lấy thêm SP cùng Category → render carousel của thiết kế |

**Cần quyết:** làm 100% khớp (chấp nhận bổ sung nhỏ ở controller để lấy data thật từ DB) —
hay giữ "tạm bỏ" để đi nhanh phần chính trước? *Khuyến nghị: làm 100% khớp.*

> Ngoại lệ đụng controller đã được phê duyệt trong plan: GET Create/Edit của Products/Coupons (chuyển sang modal)
> + fetch review ở Detail. Nếu chọn "100% khớp" thì bổ sung thêm: sale/series list (Home) + related (Detail).
> POST + Service + API + Entity + Migration + 36 test **KHÔNG đụng**.

---

## 6. Checklist nghiệm thu mỗi trang (Mục 8.3)

- [ ] Layout, khoảng cách, bố cục **khớp** trang tĩnh (desktop & mobile).
- [ ] Màu/font/bo góc/độ bóng dùng token (Mục 7) — 0 hardcode hex.
- [ ] Hover/animation/slider/modal **vẫn chạy** (giữ đúng `id`/class JS hook).
- [ ] Không vỡ khi data dài/ngắn/thiếu (tên dài, hết hàng, ảnh lỗi).
- [ ] Console **sạch** lỗi JS/CSS 404.
- [ ] 0 `style=` inline mới, 0 `<style>` bịa, 0 palette lệch.

---

## 7. Ranh giới KHÔNG đụng (đã test, 36/36 pass)

Controllers (data/logic), Services, API, Entity, Migration, DbInitializer, toàn bộ test.
**Ngoại lệ hẹp đã duyệt:** GET Create/Edit Products/Coupons → modal; fetch review ở Detail;
(+ nếu chọn 100% khớp: sale/series ở Home, related ở Detail). Mọi POST + Service giữ nguyên.

---

## 8. Bước kế tiếp (đề xuất thứ tự)

1. **[CHỜ QUYẾT §5]** Chốt "100% khớp" hay "tạm bỏ" → ảnh hưởng prompt Home/Detail.
2. Review runtime `Products/Detail.cshtml` (đối chiếu `detail.html`).
3. Tiếp public theo lưu lượng: `Products/Index` → `Cart` → `Checkout(+Success)` → `Auth(double-slider)` →
   `Community(+Post)` → `About`/`Contact` → `Account(Profile/MyOrders/OrderDetail)`.
4. Sang **admin** (nặng nhất): dựng lại 7 nghiệp vụ bằng `admin.css` + `.admin-*` + modal; xóa sạch palette GitHub-tối.
5. `dotnet build` + `dotnet test` (36/36) sau mỗi cụm; cuối cùng commit UI (đang uncommitted trên `feature/backend-api`).

---

*Bàn giao bởi 01 · Hiến pháp ichiE Shop v1.0 — Mục 7/8/9.*
