# 📜 HIẾN PHÁP CODE — DỰ ÁN **ichiE SHOP** (v1.0)

> Bộ quy tắc bắt buộc cho toàn nhóm. Đọc kỹ trước khi code & trước mỗi lần commit.
> Kế thừa từ *Hiến pháp Code YUKI Gaming Store v2.0*, cập nhật cho stack & thiết kế mới.
>
> **3 thay đổi cốt lõi so với bản cũ:**
> 1. Backend: **ASP.NET Core MVC (.NET 10) + EF Core + SQL Server** (không còn Laravel).
> 2. Design system: **trắng/xanh + nhấn đỏ/vàng, font Nunito, bo góc mềm, nút pill** (không còn dark cyber/neon).
> 3. Domain: **Gundam · Tokusatsu · figure anime** (không còn gaming gear).

---

## 1. Công nghệ & Kiến trúc

**Frontend Stack**
- **HTML5 + CSS3 + JS thuần** kết hợp **Bootstrap 5** (chỉ dùng lưới/utility).
- KHÔNG mix framework CSS khác (Tailwind, Bulma…). Toàn bộ giao diện do design system tự xây.
- **Giai đoạn 1**: dựng frontend tĩnh (đúng 23 trang). **Giai đoạn 2**: port sang Razor (.NET).

**Kiến trúc Backend (ASP.NET Core MVC)** — tuân thủ `Controller → Service → Repository → Model`
- Tránh "Fat Controller": đẩy toàn bộ **business logic** vào tầng `Services/`.
- Truy cập dữ liệu qua **Repository / EF Core `DbContext`** — KHÔNG viết query DB trực tiếp trong Controller hay View (`.cshtml`).
- View nhận **ViewModel**, không nhận thẳng Entity (tránh lộ field nhạy cảm & over-posting).
- Khu **Admin** tách bằng **Areas** (`Areas/Admin/`).

**Section Block Architecture**
- Tách thành phần UI tái sử dụng (Navbar, Footer, Product Card, Trust Bar…) thành component riêng.
- Trong CSS/HTML bọc từng khối bằng `/* #region TÊN-KHU-VỰC */ … /* #endregion */` → sau này dễ cắt sang **Partial View / View Component** (`Views/Shared/`).

---

## 2. Tiêu chuẩn Đặt tên (Naming Convention)

| Đối tượng | Quy tắc | Ví dụ |
|---|---|---|
| Thư mục, lớp .NET | **PascalCase tiếng Anh** | `Controllers`, `Services`, `Models`, `ViewModels`, `Areas/Admin` |
| Entity / Model | **PascalCase tiếng Anh** | `Product`, `Category`, `Order`, `OrderItem` |
| Biến C# | camelCase / `_camelCase` (field private) | `product`, `productList`, `_db` |
| URL Routes | tiếng Anh, **kebab-case, số nhiều** | `/products`, `/categories`, `/orders` |
| Tên File / Ảnh | **kebab-case, không dấu** | `rg-nu-gundam.webp` |
| Class CSS | **BEM-lite** | `.product-card`, `.product-card__price`, `.product-card--sale` |
| ID/Class JS hook | giữ ổn định, không đổi tuỳ tiện | `#shopGrid`, `.product-card`, `.add-to-cart` |

> ⚠️ **Khác bản cũ:** dự án cũ dùng domain tiếng Việt không dấu (`SanPham`, `DonHang`). Bản .NET này dùng **tiếng Anh PascalCase** (`Product`, `Order`) theo chuẩn .NET/EF Core (scaffold, tài liệu, thư viện đều theo). Nếu nhóm muốn giữ tiếng Việt không dấu → thống nhất rồi sửa mục này.

---

## 3. Cơ sở dữ liệu (Database Rules — EF Core + SQL Server)

- **Code-First + Migrations**: mỗi thay đổi schema = 1 migration tên rõ nghĩa (`AddPreOrderToProduct`).
- **Tên bảng**: theo `DbSet` PascalCase số nhiều → `Products`, `Categories`, `Orders`.
- **Khóa chính**: `Id` (int, identity). **Khóa ngoại**: `<Entity>Id` → `CategoryId`, `BrandId`, `SeriesId` (tối ưu navigation property).
- **Xóa mềm (Soft Delete)**: bắt buộc cho bảng quan trọng (`Products`, `Orders`, `Users`) — cột `IsDeleted` + global query filter `HasQueryFilter`.
- **Validation**: KHÔNG tin client. Dùng **DataAnnotations trên ViewModel + `ModelState.IsValid`** (cân nhắc FluentValidation cho rule phức tạp).
- **API/JSON Response**: thống nhất 3 trường → `{ "success": true, "message": "...", "data": [] }`.
- **Connection string** nằm trong `appsettings.json` / **User Secrets** (dev) — KHÔNG hardcode, KHÔNG commit (mục 6.2).

**Entity chính (gợi ý):** `Product` (Name, Slug, BrandId, CategoryId, SeriesId, Grade, Scale, Material, Price, SalePrice, Images[], Stock, Status[InStock/PreOrder/OutOfStock], ExpectedDate, Rating, ReviewCount) · `Category` · `Brand` · `Series` · `Order` · `OrderItem` · `Review` · `Wishlist` · `AppUser` · `Role` · `Coupon` · `Supplier`.

---

## 4. Quy tắc làm việc nhóm (Git & Workflow)

- **Repo**: dự án ở `E:\ichiE_Shop` — chạy `git init` khi bắt đầu code (chưa phải repo).
- **Chia việc**: 1 người 1 Module/Pha chính để tránh conflict file.
- **Nhánh**: KHÔNG code trực tiếp trên `main`. Tạo `feature/ten-chuc-nang` hoặc `bugfix/ten-loi`.
- **Commit Message**: tiếng Anh, rõ hành động.
  - ✅ `Create product listing page`, `Fix cart quantity bug`
  - ❌ Cấm: `fix`, `update`, `aaaa`…
- **Trước commit**: luôn `git diff` rà soát; **push sau mỗi pha/module hoàn thành**.
- **Đầu buổi**: `git pull origin main`.

---

## 5. Quy tắc khác

- **HTML/CSS**: thẻ semantic (`<nav>`, `<header>`, `<main>`, `<section>`, `<footer>`, `<aside>`).
- **Debug**: KHÔNG để `console.log` (JS) hay `Console.WriteLine`/debug logging rác ở production.
- **Comment trong Razor**: dùng `@* Product list *@` (không lộ ra HTML), không dùng `<!-- -->` cho ghi chú nội bộ.
- **Không bình luận thừa** trong code; chỉ comment khi *lý do* không hiển nhiên.

---

## 6. Bảo mật (Security Rules) ⚠️

> **Nguyên tắc vàng: KHÔNG BAO GIỜ tin tưởng phía client.** Kiểm tra ở JS/HTML chỉ là lớp UX — bảo vệ thật **bắt buộc** ở server (.NET).

**6.1. Phân tách & phân quyền Admin**
- Khu admin tách bằng **Areas** (`/admin`) + bảo vệ server-side bằng **`[Authorize(Roles = "Admin,Staff")]`** (hoặc policy), KHÔNG dùng chung phiên đăng nhập với khách.
- Phân quyền bằng **ASP.NET Core Identity Roles** (`Admin` / `Staff` / `Khach`).
- Nhân viên (`Staff`) chỉ truy cập module được cấp quyền — kiểm tra bằng **policy/claim**, KHÔNG chỉ ẩn link.
```csharp
[Area("Admin")]
[Authorize(Roles = "Admin,Staff")]
public class ProductsController : Controller { ... }
```
- ❌ TUYỆT ĐỐI không "bảo vệ" admin chỉ bằng ẩn link/redirect ở JS — client luôn bypass được.

**6.2. Tài khoản & mật khẩu**
- Dùng **ASP.NET Core Identity** băm mật khẩu (PBKDF2) — KHÔNG lưu plaintext, KHÔNG tự mã hóa thủ công.
- Bật **lockout** sau nhiều lần sai. Bắt buộc HTTPS (`UseHttpsRedirection`).
- KHÔNG commit thông tin nhạy cảm: `appsettings` chứa secret, connection string, key → dùng **User Secrets**/biến môi trường + `.gitignore`.

**6.3. Chống tấn công cơ bản (bắt buộc)**
- **CSRF**: form `POST/PUT/DELETE` dùng tag helper (`<form asp-action>` tự thêm token) + **`[ValidateAntiForgeryToken]`** (hoặc `[AutoValidateAntiforgeryToken]` toàn cục).
- **SQL Injection**: chỉ dùng **EF Core / LINQ** (đã tham số hóa). Nếu raw SQL → `FromSqlInterpolated`/tham số, KHÔNG nối chuỗi input.
- **XSS**: Razor **tự encode** (`@Model.Name`); chỉ `@Html.Raw()` khi chắc chắn an toàn.
- **Over-posting / Mass Assignment**: bind qua **ViewModel** hoặc `[Bind(nameof(...))]` allow-list — KHÔNG bind thẳng Entity.
- **Validation**: mọi input kiểm tra server-side (`ModelState`), kể cả field ẩn, `Id`, giá…

**6.4. Hiện trạng bản tĩnh (prototype)**
- Session tách: `ichie_user` (khách) ≠ `ichie_admin` (quản trị) — lưu localStorage.
- `admin/guard.js` gắn trong `<head>` mọi trang admin → chưa có `ichie_admin` thì đá về `admin/login.html`.
- ⚠️ Đây **chỉ là rào UX**. Khi lên .NET phải thay bằng `[Authorize]` (mục 6.1).

---

## 7. Quy ước Front-end đã chốt cho ichiE Shop

**Design System — biến CSS gốc (`assets/css/tokens.css` → `:root`)**
- Nền: `--c-bg:#F5F8FC`, `--c-surface:#FFFFFF`.
- Xanh thương hiệu: `--c-blue:#378ADD`, `--c-blue-dark:#185FA5`, `--c-blue-pale:#E6F1FB`.
- Nhấn: `--c-red:#E24B4A` (sale), `--c-amber:#EF9F27` (badge).
- Chữ: `--c-text:#1F2733`, `--c-text-muted:#5F6B7A`.
- Font: `--font:'Nunito'` (bo tròn, thân thiện) — tiêu đề & nội dung.
- Bo góc: `--radius:16px` (card 20px, nút `--radius-pill:999px`). Bóng: `--shadow` (mềm, KHÔNG glow/neon).

**Component & class chuẩn**
- Card: `.product-card` (+ `__media __badge __brand __name __spec __price __price--old`, modifier `--sale/--preorder`).
- Nút: `.btn` (`--primary` pill xanh, `--outline` phụ). Badge: `.badge--preorder/--sale/--new`.
- Layout chung: `.brand-bar` (dải icon thương hiệu, sticky), `.nav-rail` (điều hướng dọc + Best Seller), `.trust-bar`, `.site-footer`, `.cart-drawer`, `.search-overlay`, `.modal`.

**Thư viện**
- Bootstrap 5 (lưới), **Nunito** (Google Fonts), Font Awesome / Tabler (icon), slider nhẹ (Swiper) nếu cần.
- Quy tắc: **có bản local trong `assets/` thì ưu tiên local**, không gọi CDN trùng lặp.

**Dữ liệu động (bản tĩnh)**
- Sản phẩm để trong `assets/js/data/products.js` (mảng object) → render `.product-card` bằng JS. KHÔNG copy-paste HTML từng card.

**Cấu trúc ảnh `assets/images/`** (kebab-case)
- `products/<category>/<product-slug>/` → `1.webp, 2.webp, …` + `info.txt`
  - category (5): **`gundam` / `model-kit` / `figure` / `tokusatsu` / `accessory`**
- `logo/`, `banners/`, `brands/`, `showcase/`, `avatars/`, `slider/`, `mockups/` (ảnh Stitch).

**Schema `info.txt` mỗi sản phẩm** (chuẩn bị seed DB)
```
<TÊN SẢN PHẨM (GIỮ NGUYÊN GỐC)>
p1 - Thương hiệu: Bandai / Good Smile / Kotobukiya…
p2 - Tên sản phẩm: ...
p3 - Mô tả ngắn: ...
p4 - Số sao: x / 5
p5 - Giá: (giá bán + ghi chú giá nhập)
p6 - Tồn kho: ...
p7 - Grade / Scale / Series: vd RG / 1:144 / Mobile Suit Gundam
p8 - Tình trạng: Còn hàng / Pre-order / Hết hàng
[Hệ thống] slug=... | category=gundam|figure|tokusatsu|accessory | images=...
```
→ Khi seed DB: mỗi `info.txt` = 1 row `Products`; ảnh map theo thứ tự `1.webp, 2.webp…`.

**Tài khoản demo** (chỉ dev — xem mục 6)
- Khách: `user` / `123456` (`login.html`, session `ichie_user`).
- Quản trị: `admin` / `admin123` (`admin/login.html`, session `ichie_admin`).

---

## 8. Tôn trọng thiết kế (Design Fidelity) 🎨

> **Mockup (Stitch) + Design System (mục 7) là "bản hợp đồng" giao diện.** Code phải phục vụ thiết kế.

**8.1. Nguyên tắc**
- Ảnh mockup trong `assets/images/mockups/` + bản HTML/CSS tĩnh là **source of truth** giao diện.
- Khi chuyển sang Razor: **giữ nguyên** markup, class BEM, biến màu, font, hiệu ứng. Chỉ thay dữ liệu tĩnh bằng `@Model` / `@foreach`.
- ❌ KHÔNG đổi layout/màu/bỏ animation hay "code lại cho nhanh" làm khác thiết kế.
- Cần đổi giao diện → **bàn với người thiết kế trước**.

**8.2. Cách chuyển HTML → Razor đúng**
- Mỗi khối `/* #region */` → tách thành **Partial View / View Component**, giữ y nguyên markup.
- Vòng lặp: thay 1 card mẫu bằng `@foreach`, **không đổi class/cấu trúc** card.
- Giữ nguyên đường dẫn asset & tên class/id để CSS/JS chạy đúng.

**8.3. Definition of Done (check sau khi code)**
- [ ] Layout, khoảng cách, bố cục **khớp** mockup (desktop & mobile).
- [ ] Màu, font, bo góc, đổ bóng đúng Design System (mục 7).
- [ ] Hover/animation/slider/modal **vẫn chạy**.
- [ ] Không vỡ khi dữ liệu dài/ngắn/thiếu (tên dài, hết hàng, ảnh lỗi).
- [ ] Console **sạch lỗi** JS/CSS 404.

---

## 9. Lời nhắn Thiết kế → Dev (.NET Handoff) 🤝

> Gửi bạn dev dựng backend .NET. Đọc kèm mục 6 (Bảo mật) & mục 8 (Tôn trọng thiết kế).

**9.1. Component dùng chung — cắt 1 lần, dùng mọi nơi**
- `brand-bar` + `nav-rail` & `site-footer` giống nhau mọi trang → cắt thành `_BrandBar.cshtml` / `_NavRail.cshtml` / `_Footer.cshtml` (Partial) hoặc **View Component**. Đừng copy mỗi trang.
- **Active menu**: bản tĩnh xử lý bằng JS; lên .NET nên đổi server-side: `@(ViewContext.RouteData.Values["controller"]?.ToString() == "Products" ? "is-active" : "")`.
- Link danh mục `products.html?cat=gundam|figure|tokusatsu|accessory` → map sang `asp-route-cat`, controller lọc theo `cat`.

**9.2. JS hành vi — phải giữ chạy sau render động**
- JS hook theo **class/id sẵn có**. Giữ nguyên `id`/class → JS chạy tiếp: hero slider, sale carousel, đếm ngược, toggle mật khẩu, cart drawer, search overlay, fly-to-cart, auth slider, filter/sort.
- Phần tử render `@foreach` phải có đúng class JS đang hook (`.product-card`, `.add-to-cart`…).

**9.3. Auth — KHÔNG tách 3 trang**
- Login/Register/Forgot CHUNG 1 trang (`login.html`, double-slider). Lên .NET giữ **1 view**, submit bằng **AJAX/fetch** trả JSON — đừng tách 3 route redirect (mất hiệu ứng).
- Admin login tách riêng + Identity/role riêng (mục 6.1).

**9.4. Dữ liệu tĩnh → động (điểm cần bind)**
- Hero slider, card sản phẩm, sale carousel, "Mua theo series", partners → `@foreach` từ DB.
- Admin: bảng + modal (sản phẩm/đơn/user/coupon/danh mục/NPP/doanh thu) → CRUD thật + phân quyền theo module.

**9.5. Đừng đụng (trừ khi bàn với thiết kế)**
- Biến CSS gốc (`--c-blue`, `--c-red`, `--c-amber`, `--font`, `--radius`…), tên class BEM, đường dẫn `assets/`, font Nunito, các `@keyframes`/hiệu ứng.

> **TL;DR:** Giữ markup + class + id + asset y nguyên, chỉ thay data tĩnh bằng dữ liệu DB, chặn bảo mật ở server (.NET). Làm đúng vậy giao diện tự khớp, JS tự chạy. 🙌

---
*Hiến pháp Code ichiE Shop v1.0 — nhóm 10. Kế thừa YUKI v2.0.*
