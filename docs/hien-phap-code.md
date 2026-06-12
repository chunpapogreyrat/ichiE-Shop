# ?? HI?N PH�P CODE � D? �N **ichiE SHOP** (v1.0)

> B? quy t?c b?t bu?c cho to�n nh�m. �?c k? tru?c khi code & tru?c m?i l?n commit.
> K? th?a t? *Hi?n ph�p Code YUKI Gaming Store v2.0*, c?p nh?t cho stack & thi?t k? m?i.
>
> **3 thay d?i c?t l�i so v?i b?n cu:**
> 1. Backend: **ASP.NET Core MVC (.NET 10) + EF Core + SQL Server** (kh�ng c�n Laravel).
> 2. Design system: **tr?ng/xanh + nh?n d?/v�ng, font Nunito, bo g�c m?m, n�t pill** (kh�ng c�n dark cyber/neon).
> 3. Domain: **Gundam � Tokusatsu � figure anime** (kh�ng c�n gaming gear).

---

## 1. C�ng ngh? & Ki?n tr�c

**Frontend Stack**
- **HTML5 + CSS3 + JS thu?n** k?t h?p **Bootstrap 5** (ch? d�ng lu?i/utility).
- KH�NG mix framework CSS kh�c (Tailwind, Bulma�). To�n b? giao di?n do design system t? x�y.
- **Giai do?n 1**: d?ng frontend tinh (d�ng 23 trang). **Giai do?n 2**: port sang Razor (.NET).

**Ki?n tr�c Backend (ASP.NET Core MVC)** � tu�n th? `Controller ? Service ? Repository ? Model`
- Tr�nh "Fat Controller": d?y to�n b? **business logic** v�o t?ng `Services/`.
- Truy c?p d? li?u qua **Repository / EF Core `DbContext`** � KH�NG vi?t query DB tr?c ti?p trong Controller hay View (`.cshtml`).
- View nh?n **ViewModel**, kh�ng nh?n th?ng Entity (tr�nh l? field nh?y c?m & over-posting).
- Khu **Admin** t�ch b?ng **Areas** (`Areas/Admin/`).

**Section Block Architecture**
- T�ch th�nh ph?n UI t�i s? d?ng (Navbar, Footer, Product Card, Trust Bar�) th�nh component ri�ng.
- Trong CSS/HTML b?c t?ng kh?i b?ng `/* #region T�N-KHU-V?C */ � /* #endregion */` ? sau n�y d? c?t sang **Partial View / View Component** (`Views/Shared/`).

---

## 2. Ti�u chu?n �?t t�n (Naming Convention)

| �?i tu?ng | Quy t?c | V� d? |
|---|---|---|
| Thu m?c, l?p .NET | **PascalCase ti?ng Anh** | `Controllers`, `Services`, `Models`, `ViewModels`, `Areas/Admin` |
| Entity / Model | **PascalCase ti?ng Anh** | `Product`, `Category`, `Order`, `OrderItem` |
| Bi?n C# | camelCase / `_camelCase` (field private) | `product`, `productList`, `_db` |
| URL Routes | ti?ng Anh, **kebab-case, s? nhi?u** | `/products`, `/categories`, `/orders` |
| T�n File / ?nh | **kebab-case, kh�ng d?u** | `rg-nu-gundam.webp` |
| Class CSS | **BEM-lite** | `.product-card`, `.product-card__price`, `.product-card--sale` |
| ID/Class JS hook | gi? ?n d?nh, kh�ng d?i tu? ti?n | `#shopGrid`, `.product-card`, `.add-to-cart` |

> ?? **Kh�c b?n cu:** d? �n cu d�ng domain ti?ng Vi?t kh�ng d?u (`SanPham`, `DonHang`). B?n .NET n�y d�ng **ti?ng Anh PascalCase** (`Product`, `Order`) theo chu?n .NET/EF Core (scaffold, t�i li?u, thu vi?n d?u theo). N?u nh�m mu?n gi? ti?ng Vi?t kh�ng d?u ? th?ng nh?t r?i s?a m?c n�y.

---

## 3. Co s? d? li?u (Database Rules � EF Core + SQL Server)

- **Code-First + Migrations**: m?i thay d?i schema = 1 migration t�n r� nghia (`AddPreOrderToProduct`).
- **T�n b?ng**: theo `DbSet` PascalCase s? nhi?u ? `Products`, `Categories`, `Orders`.
- **Kh�a ch�nh**: `Id` (int, identity). **Kh�a ngo?i**: `<Entity>Id` ? `CategoryId`, `BrandId`, `SeriesId` (t?i uu navigation property).
- **X�a m?m (Soft Delete)**: b?t bu?c cho b?ng quan tr?ng (`Products`, `Orders`, `Users`) � c?t `IsDeleted` + global query filter `HasQueryFilter`.
- **Validation**: KH�NG tin client. D�ng **DataAnnotations tr�n ViewModel + `ModelState.IsValid`** (c�n nh?c FluentValidation cho rule ph?c t?p).
- **API/JSON Response**: th?ng nh?t 3 tru?ng ? `{ "success": true, "message": "...", "data": [] }`.
- **Connection string** n?m trong `appsettings.json` / **User Secrets** (dev) � KH�NG hardcode, KH�NG commit (m?c 6.2).

**Entity ch�nh (g?i �):** `Product` (Name, Slug, BrandId, CategoryId, SeriesId, Grade, Scale, Material, Price, SalePrice, Images[], Stock, Status[InStock/PreOrder/OutOfStock], ExpectedDate, Rating, ReviewCount) � `Category` � `Brand` � `Series` � `Order` � `OrderItem` � `Review` � `Wishlist` � `AppUser` � `Role` � `Coupon` � `Supplier`.

---

## 4. Quy t?c l�m vi?c nh�m (Git & Workflow)

- **Repo**: d? �n ? `E:\ichiE_Shop` � ch?y `git init` khi b?t d?u code (chua ph?i repo).
- **Chia vi?c**: 1 ngu?i 1 Module/Pha ch�nh d? tr�nh conflict file.
- **Nh�nh**: KH�NG code tr?c ti?p tr�n `main`. T?o `feature/ten-chuc-nang` ho?c `bugfix/ten-loi`.
- **Commit Message**: ti?ng Anh, r� h�nh d?ng.
  - ? `Create product listing page`, `Fix cart quantity bug`
  - ? C?m: `fix`, `update`, `aaaa`�
- **Tru?c commit**: lu�n `git diff` r� so�t; **push sau m?i pha/module ho�n th�nh**.
- **�?u bu?i**: `git pull origin main`.

---

## 5. Quy t?c kh�c

- **HTML/CSS**: th? semantic (`<nav>`, `<header>`, `<main>`, `<section>`, `<footer>`, `<aside>`).
- **Debug**: KH�NG d? `console.log` (JS) hay `Console.WriteLine`/debug logging r�c ? production.
- **Comment trong Razor**: d�ng `@* Product list *@` (kh�ng l? ra HTML), kh�ng d�ng `<!-- -->` cho ghi ch� n?i b?.
- **Kh�ng b�nh lu?n th?a** trong code; ch? comment khi *l� do* kh�ng hi?n nhi�n.

---

## 6. B?o m?t (Security Rules) ??

> **Nguy�n t?c v�ng: KH�NG BAO GI? tin tu?ng ph�a client.** Ki?m tra ? JS/HTML ch? l� l?p UX � b?o v? th?t **b?t bu?c** ? server (.NET).

**6.1. Ph�n t�ch & ph�n quy?n Admin**
- Khu admin t�ch b?ng **Areas** (`/admin`) + b?o v? server-side b?ng **`[Authorize(Roles = "Admin,Staff")]`** (ho?c policy), KH�NG d�ng chung phi�n dang nh?p v?i kh�ch.
- Ph�n quy?n b?ng **ASP.NET Core Identity Roles** (`Admin` / `Staff` / `Khach`).
- Nh�n vi�n (`Staff`) ch? truy c?p module du?c c?p quy?n � ki?m tra b?ng **policy/claim**, KH�NG ch? ?n link.
```csharp
[Area("Admin")]
[Authorize(Roles = "Admin,Staff")]
public class ProductsController : Controller { ... }
```
- ? TUY?T �?I kh�ng "b?o v?" admin ch? b?ng ?n link/redirect ? JS � client lu�n bypass du?c.

**6.2. T�i kho?n & m?t kh?u**
- D�ng **ASP.NET Core Identity** bam m?t kh?u (PBKDF2) � KH�NG luu plaintext, KH�NG t? m� h�a th? c�ng.
- B?t **lockout** sau nhi?u l?n sai. B?t bu?c HTTPS (`UseHttpsRedirection`).
- KH�NG commit th�ng tin nh?y c?m: `appsettings` ch?a secret, connection string, key ? d�ng **User Secrets**/bi?n m�i tru?ng + `.gitignore`.

**6.3. Ch?ng t?n c�ng co b?n (b?t bu?c)**
- **CSRF**: form `POST/PUT/DELETE` d�ng tag helper (`<form asp-action>` t? th�m token) + **`[ValidateAntiForgeryToken]`** (ho?c `[AutoValidateAntiforgeryToken]` to�n c?c).
- **SQL Injection**: ch? d�ng **EF Core / LINQ** (d� tham s? h�a). N?u raw SQL ? `FromSqlInterpolated`/tham s?, KH�NG n?i chu?i input.
- **XSS**: Razor **t? encode** (`@Model.Name`); ch? `@Html.Raw()` khi ch?c ch?n an to�n.
- **Over-posting / Mass Assignment**: bind qua **ViewModel** ho?c `[Bind(nameof(...))]` allow-list � KH�NG bind th?ng Entity.
- **Validation**: m?i input ki?m tra server-side (`ModelState`), k? c? field ?n, `Id`, gi�

**6.4. Hi?n tr?ng b?n tinh (prototype)**
- Session t�ch: `ichie_user` (kh�ch) ? `ichie_admin` (qu?n tr?) � luu localStorage.
- `admin/guard.js` g?n trong `<head>` m?i trang admin ? chua c� `ichie_admin` th� d� v? `admin/login.html`.
- ?? ��y **ch? l� r�o UX**. Khi l�n .NET ph?i thay b?ng `[Authorize]` (m?c 6.1).

---

## 7. Quy u?c Front-end d� ch?t cho ichiE Shop

**Design System � bi?n CSS g?c (`assets/css/tokens.css` ? `:root`)**
- N?n: `--c-bg:#F5F8FC`, `--c-surface:#FFFFFF`.
- Xanh thuong hi?u: `--c-blue:#378ADD`, `--c-blue-dark:#185FA5`, `--c-blue-pale:#E6F1FB`.
- Nh?n: `--c-red:#E24B4A` (sale), `--c-amber:#EF9F27` (badge).
- Ch?: `--c-text:#1F2733`, `--c-text-muted:#5F6B7A`.
- Font: `--font:'Nunito'` (bo tr�n, th�n thi?n) � ti�u d? & n?i dung.
- Bo g�c: `--radius:16px` (card 20px, n�t `--radius-pill:999px`). B�ng: `--shadow` (m?m, KH�NG glow/neon).

**Component & class chu?n**
- Card: `.product-card` (+ `__media __badge __brand __name __spec __price __price--old`, modifier `--sale/--preorder`).
- N�t: `.btn` (`--primary` pill xanh, `--outline` ph?). Badge: `.badge--preorder/--sale/--new`.
- Layout chung: `.brand-bar` (d?i icon thuong hi?u, sticky), `.nav-rail` (di?u hu?ng d?c + Best Seller), `.trust-bar`, `.site-footer`, `.cart-drawer`, `.search-overlay`, `.modal`.

**Thu vi?n**
- Bootstrap 5 (lu?i), **Nunito** (Google Fonts), Font Awesome / Tabler (icon), slider nh? (Swiper) n?u c?n.
- Quy t?c: **c� b?n local trong `assets/` th� uu ti�n local**, kh�ng g?i CDN tr�ng l?p.

**D? li?u d?ng (b?n tinh)**
- S?n ph?m d? trong `assets/js/data/products.js` (m?ng object) ? render `.product-card` b?ng JS. KH�NG copy-paste HTML t?ng card.

**C?u tr�c ?nh `assets/images/`** (kebab-case)
- `products/<category>/<product-slug>/` ? `1.webp, 2.webp, �` + `info.txt`
  - category (5): **`gundam` / `model-kit` / `figure` / `tokusatsu` / `accessory`**
- `logo/`, `banners/`, `brands/`, `showcase/`, `avatars/`, `slider/`, `mockups/` (?nh Stitch).

**Schema `info.txt` m?i s?n ph?m** (chu?n b? seed DB)
```
<T�N S?N PH?M (GI? NGUY�N G?C)>
p1 - Thuong hi?u: Bandai / Good Smile / Kotobukiya�
p2 - T�n s?n ph?m: ...
p3 - M� t? ng?n: ...
p4 - S? sao: x / 5
p5 - Gi�: (gi� b�n + ghi ch� gi� nh?p)
p6 - T?n kho: ...
p7 - Grade / Scale / Series: vd RG / 1:144 / Mobile Suit Gundam
p8 - T�nh tr?ng: C�n h�ng / Pre-order / H?t h�ng
[H? th?ng] slug=... | category=gundam|figure|tokusatsu|accessory | images=...
```
? Khi seed DB: m?i `info.txt` = 1 row `Products`; ?nh map theo th? t? `1.webp, 2.webp�`.

**T�i kho?n demo** (ch? dev � xem m?c 6)
- Kh�ch: `user` / `123456` (`login.html`, session `ichie_user`).
- Qu?n tr?: `admin` / `admin123` (`admin/login.html`, session `ichie_admin`).

---

## 8. T�n tr?ng thi?t k? (Design Fidelity) ??

> **Mockup (Stitch) + Design System (m?c 7) l� "b?n h?p d?ng" giao di?n.** Code ph?i ph?c v? thi?t k?.

**8.1. Nguy�n t?c**
- ?nh mockup trong `assets/images/mockups/` + b?n HTML/CSS tinh l� **source of truth** giao di?n.
- Khi chuy?n sang Razor: **gi? nguy�n** markup, class BEM, bi?n m�u, font, hi?u ?ng. Ch? thay d? li?u tinh b?ng `@Model` / `@foreach`.
- ? KH�NG d?i layout/m�u/b? animation hay "code l?i cho nhanh" l�m kh�c thi?t k?.
- C?n d?i giao di?n ? **b�n v?i ngu?i thi?t k? tru?c**.

**8.2. C�ch chuy?n HTML ? Razor d�ng**
- M?i kh?i `/* #region */` ? t�ch th�nh **Partial View / View Component**, gi? y nguy�n markup.
- V�ng l?p: thay 1 card m?u b?ng `@foreach`, **kh�ng d?i class/c?u tr�c** card.
- Gi? nguy�n du?ng d?n asset & t�n class/id d? CSS/JS ch?y d�ng.

**8.3. Definition of Done (check sau khi code)**
- [ ] Layout, kho?ng c�ch, b? c?c **kh?p** mockup (desktop & mobile).
- [ ] M�u, font, bo g�c, d? b�ng d�ng Design System (m?c 7).
- [ ] Hover/animation/slider/modal **v?n ch?y**.
- [ ] Kh�ng v? khi d? li?u d�i/ng?n/thi?u (t�n d�i, h?t h�ng, ?nh l?i).
- [ ] Console **s?ch l?i** JS/CSS 404.

---

## 9. L?i nh?n Thi?t k? ? Dev (.NET Handoff) ??

> G?i b?n dev d?ng backend .NET. �?c k�m m?c 6 (B?o m?t) & m?c 8 (T�n tr?ng thi?t k?).

**9.1. Component d�ng chung � c?t 1 l?n, d�ng m?i noi**
- `brand-bar` + `nav-rail` & `site-footer` gi?ng nhau m?i trang ? c?t th�nh `_BrandBar.cshtml` / `_NavRail.cshtml` / `_Footer.cshtml` (Partial) ho?c **View Component**. �?ng copy m?i trang.
- **Active menu**: b?n tinh x? l� b?ng JS; l�n .NET n�n d?i server-side: `@(ViewContext.RouteData.Values["controller"]?.ToString() == "Products" ? "is-active" : "")`.
- Link danh m?c `products.html?cat=gundam|figure|tokusatsu|accessory` ? map sang `asp-route-cat`, controller l?c theo `cat`.

**9.2. JS h�nh vi � ph?i gi? ch?y sau render d?ng**
- JS hook theo **class/id s?n c�**. Gi? nguy�n `id`/class ? JS ch?y ti?p: hero slider, sale carousel, d?m ngu?c, toggle m?t kh?u, cart drawer, search overlay, fly-to-cart, auth slider, filter/sort.
- Ph?n t? render `@foreach` ph?i c� d�ng class JS dang hook (`.product-card`, `.add-to-cart`�).

**9.3. Auth � KH�NG t�ch 3 trang**
- Login/Register/Forgot CHUNG 1 trang (`login.html`, double-slider). L�n .NET gi? **1 view**, submit b?ng **AJAX/fetch** tr? JSON � d?ng t�ch 3 route redirect (m?t hi?u ?ng).
- Admin login t�ch ri�ng + Identity/role ri�ng (m?c 6.1).

**9.4. D? li?u tinh ? d?ng (di?m c?n bind)**
- Hero slider, card s?n ph?m, sale carousel, "Mua theo series", partners ? `@foreach` t? DB.
- Admin: b?ng + modal (s?n ph?m/don/user/coupon/danh m?c/NPP/doanh thu) ? CRUD th?t + ph�n quy?n theo module.

**9.5. �?ng d?ng (tr? khi b�n v?i thi?t k?)**
- Bi?n CSS g?c (`--c-blue`, `--c-red`, `--c-amber`, `--font`, `--radius`�), t�n class BEM, du?ng d?n `assets/`, font Nunito, c�c `@keyframes`/hi?u ?ng.

> **TL;DR:** Gi? markup + class + id + asset y nguy�n, ch? thay data tinh b?ng d? li?u DB, ch?n b?o m?t ? server (.NET). L�m d�ng v?y giao di?n t? kh?p, JS t? ch?y. ??

---
*Hi?n ph�p Code ichiE Shop v1.0 � nh�m 10. K? th?a YUKI v2.0.*
