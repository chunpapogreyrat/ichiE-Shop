# KẾ HOẠCH THIẾT KẾ & XÂY DỰNG — **ichiE Shop**
> Website bán **mô hình Gundam · đồ chơi Tokusatsu · figure anime**
> Cách tiếp cận: **viết mới từ đầu** (dùng site YUKI Gaming Store làm tham khảo về cấu trúc trang/section, KHÔNG tái sử dụng code cũ).
> Vị trí build: **`E:\ichiE_Shop`** (thư mục dự án độc lập; bản YUKI tham khảo vẫn nằm ở `nhom10/`).

---

## 0. Tổng quan

| Hạng mục | Nội dung |
|---|---|
| Tên dự án | **ichiE Shop** |
| Lĩnh vực | Mô hình Gundam (Gunpla), đồ Tokusatsu, figure anime |
| Khách hàng mục tiêu | Fan toku/anime, dân chơi mô hình & sưu tầm (mua theo series/nhân vật) |
| Phạm vi | **23 trang HTML**: 14 frontend + 9 admin |
| Giai đoạn 1 (kế hoạch này) | **Frontend tĩnh** (HTML/CSS/JS) theo design direction mới |
| Giai đoạn 2 (sau) | Port sang **ASP.NET Core MVC (.NET 10) + EF Core + SQL Server** tại `E:\MyAdmin` |
| Ngôn ngữ UI | Tiếng Việt; **tên sản phẩm/series giữ nguyên gốc** (Anh/Nhật); giá VND |

> ⚠️ Lưu ý: kế hoạch này tập trung **frontend tĩnh** (đúng dạng 23 trang tham khảo). Phần backend .NET là một pha riêng phía sau — nếu muốn làm thẳng .NET MVC ngay từ đầu, báo mình điều chỉnh kế hoạch.

---

## 1. Định hướng thiết kế (đã chốt)

| Yếu tố | Quyết định |
|---|---|
| 🎭 Tính cách | **Đáng tin nhưng thân thiện** — bố cục chuyên nghiệp, cảm giác mềm mại gần gũi |
| 🎨 Màu | Nền **trắng + xanh**; nhấn **đỏ (sale)** + **vàng (badge)** |
| 🔤 Font | **Nunito** (bo tròn, thân thiện) cho cả tiêu đề & nội dung |
| 🧱 Card | Bo góc + **bóng đổ nhẹ**, ảnh thật nền trắng, hover nâng nhẹ |
| 🔘 Nút/CTA | **Pill xanh**, hover sáng; nút phụ outline. Đỏ/vàng chỉ dành cho badge/giá |
| 📐 Mật độ | **Thoáng** — 3 sản phẩm/hàng (desktop), ảnh to, nhiều khoảng trắng |
| 🧭 Điều hướng | **Brand bar** (dải icon thương hiệu) trên cùng + **nav rail dọc** (Trang chủ/Hàng mới/Khuyến mãi/Pre-order + Best Seller) ở MỌI trang · trang danh mục dùng **filter bar ngang** |
| 🖼️ Hình ảnh | Ảnh thật nền trắng; banner đồ hoạ ở hero |
| 🛡️ Niềm tin | Trust bar: chính hãng · đổi trả/bảo hành · freeship · đánh giá thật |
| 📱 Responsive | Desktop-first (3 → 2 → 1 cột), vẫn tốt trên mobile |

---

## 2. Hệ thống thiết kế (Design System) — nền tảng code

### 2.1 Design tokens (`assets/css/tokens.css` → `:root`)
```css
:root{
  /* Màu nền & bề mặt */
  --c-bg:#F5F8FC; --c-surface:#FFFFFF; --c-surface-2:#EEF3F9;
  /* Xanh thương hiệu */
  --c-blue:#378ADD; --c-blue-dark:#185FA5; --c-blue-pale:#E6F1FB;
  /* Nhấn */
  --c-red:#E24B4A; --c-red-dark:#A32D2D; --c-red-pale:#FCEBEB;
  --c-amber:#EF9F27; --c-amber-light:#FAC775; --c-amber-pale:#FAEEDA;
  /* Chữ */
  --c-text:#1F2733; --c-text-muted:#5F6B7A; --c-text-faint:#9AA5B1;
  --c-border:#E3E9F0;
  /* Bo góc */
  --radius-sm:10px; --radius:16px; --radius-lg:20px; --radius-pill:999px;
  /* Bóng đổ (mềm) */
  --shadow-sm:0 1px 3px rgba(20,40,80,.06);
  --shadow:0 4px 16px rgba(20,40,80,.08);
  --shadow-lg:0 8px 28px rgba(20,40,80,.12);
  /* Font & spacing */
  --font:'Nunito',system-ui,sans-serif;
  --container:1280px; --gap:24px;
}
```

### 2.2 Typography (Nunito 400/600/700/800)
H1 32px/800 · H2 24px/700 · H3 20px/700 · body 16px/400 · small 13-14px. line-height 1.6.

### 2.3 Thư viện component dùng lại (xây 1 lần, dùng mọi trang)
- **Layout chung**: announcement bar, **brand bar** (logo + dải icon thương hiệu + search/wishlist/cart/user), **nav rail dọc** (primary nav + Best Seller), **footer** (4 cột), trust bar
- **Sản phẩm**: `product-card` (badge · ảnh · quick-add · brand · tên · thông số · giá/giá cũ · sao), `deal-card` (flash sale), `top-card` (bán chạy mini)
- **Tương tác**: cart drawer (slide-in), search overlay, modal xác nhận, hero slider, owl/related carousel, countdown
- **Form**: input + icon, select, textarea, star-picker, password toggle, social-login button
- **Danh mục**: breadcrumb, filter sidebar (category + grade + scale + giá), toolbar sort, pagination, empty-state
- **Đơn hàng**: order status step-tracker (4 bước), status badge, order-card
- **Admin**: sidebar, topbar, stat-card (KPI), data-table, admin-modal, image-upload, bar-chart, tab-switch, permission grid

### 2.4 Quy ước
- Đặt tên **BEM-lite**: `block__element--modifier` (vd `.product-card__price--sale`)
- CSS tách file theo vai trò; **không hardcode màu**, luôn dùng token
- **Dữ liệu sản phẩm tách riêng** (`assets/js/data/products.js`) và render card bằng JS → tránh lặp HTML, dễ lọc/sort/sửa

---

## 3. Kiến trúc thư mục (mới)
```
ichie-shop/
├── index.html  products.html  detail.html  cart.html  checkout.html
├── order-success.html  order-history.html  order-detail.html
├── login.html  profile.html  about.html  contact.html  showcase.html  404.html
├── admin/
│   ├── login.html  dashboard.html  products.html  categories.html  orders.html
│   ├── users.html  coupons.html  suppliers.html  revenue.html
│   └── guard.js
├── assets/
│   ├── css/  tokens.css  base.css  components.css  pages.css  admin.css
│   ├── js/   main.js  admin.js
│   │         modules/  navbar.js slider.js cart.js search.js shop-filter.js
│   │                   countdown.js detail.js checkout.js auth.js
│   │         data/     products.js  categories.js  orders.js
│   ├── images/ logo/  products/{gundam,figure,tokusatsu,accessory}/
│   │           banners/ brands/ avatars/ showcase/
│   └── fonts/ (hoặc dùng Google Fonts CDN)
```
> `setups.html` (Góc game thủ) → đổi thành **`showcase.html` (Góc Trưng Bày)**.

---

## 4. Tech stack
- **HTML5 + CSS3 thuần** (design system tự xây) + **JS vanilla** chia module
- **Bootstrap 5 (chỉ lưới)** hoặc CSS Grid tự viết cho layout responsive
- **Nunito** (Google Fonts), **Font Awesome / Tabler** (icon)
- Slider: tự viết hoặc thư viện nhẹ (Swiper). Không dùng jQuery nếu không cần
- Dữ liệu demo: file JS/JSON; render động — sẵn sàng thay bằng API .NET ở pha sau

---

## 5. Sơ đồ trang (23 trang)

**Frontend (14):** index · products · detail · cart · checkout · order-success · order-history · order-detail · login · profile · about · contact · **showcase** · 404
**Admin (9):** login · dashboard · products · categories · orders · users · coupons · suppliers · revenue

---

## 6. Đặc tả từng trang (sections + nội dung ichiE)

### Frontend
1. **index.html** — Announcement bar · **brand bar** (icon thương hiệu) · **nav rail dọc** (Trang chủ/Hàng mới/Khuyến mãi/Pre-order + Best Seller) · nội dung: hero slider · **Mua theo series** (vòng tròn ảnh) · **Sale trong ngày** (countdown + carousel) · **featured grid** (Gunpla/figure) · partners (Bandai/Good Smile/Kotobukiya…) · footer · trust bar.
2. **products.html** — Breadcrumb · header "Bộ Sưu Tập Mô Hình" · (nav rail dọc như mọi trang) · **filter bar ngang**: Danh mục (Gundam/Figure/Tokusatsu/Phụ kiện) + **Grade (HG/RG/MG/PG/SD)** + **Scale (1/144,1/100,1/60,1/7,1/8)** + khoảng giá + sort · grid 3 cột · empty-state.
3. **detail.html** — Gallery (ảnh + thumbnail) · info (brand, tên gốc, sao, giá/giá cũ, tồn kho) · **chip thông số: grade/scale/series/số mảnh** · variant "Phiên bản" (Standard/Ver.Ka/Clear) · qty + Thêm giỏ + Mua ngay · policy (chính hãng/đổi trả/ship) · reviews + form · related cùng series.
4. **cart.html** — Danh sách item (ảnh, brand, tên, meta grade/scale, giá, qty, xoá) · tóm tắt đơn (tạm tính, ưu đãi, tổng, ghi chú, coupon **ICHIESALE**) · thanh free-ship progress · CTA thanh toán.
5. **checkout.html** — Step indicator (3 bước) · form giao hàng (tên/SĐT/email/tỉnh/quận/địa chỉ/ghi chú) · vận chuyển (thường/nhanh) · **thanh toán: COD / MoMo / chuyển khoản / VNPay** · tóm tắt đơn · order-success overlay.
6. **order-success.html** — Check lớn · mã **#ICHIE-** · thẻ tóm tắt · **step tracker 4 bước** · CTA tiếp tục/theo dõi · modal chúc mừng (slogan otaku/Gundam, thay "TenZ").
7. **order-history.html** — Tabs trạng thái (Tất cả/Chờ xác nhận/Đang giao/Đã giao/Đã huỷ **+ Pre-order**) · danh sách order-card · pagination.
8. **order-detail.html** — Header + status badge · step tracker · cột trái: SP trong đơn (meta grade/scale) + thông tin giao hàng · cột phải: tóm tắt thanh toán + phương thức + huỷ đơn (modal).
9. **login.html** — Card double-slider **Đăng nhập / Đăng ký / Quên MK** · social login (Google/FB) · giọng **Otaku/Modeler** · modal "Builder's Pick".
10. **profile.html** — Hero user (rank "Otaku Vàng", điểm thưởng) · 4 stat card · sidebar tabs: Tổng quan / Thông tin / Đơn hàng / Địa chỉ / **Wishlist** / Đổi mật khẩu.
11. **about.html** — Hero · 4 số liệu count-up · sứ mệnh/tầm nhìn · giá trị cốt lõi · team · CTA — nội dung **đam mê mô hình & cộng đồng modeler/otaku**.
12. **contact.html** — Thông tin cửa hàng + map · form liên hệ (chủ đề: tư vấn lắp ráp, **Pre-order/P-Bandai**, đơn hàng, hợp tác) · trust strip.
13. **showcase.html** *(thay setups)* — **Góc Trưng Bày**: gallery masonry + **hotspot**; filter: Gundam/Tokusatsu/Figure/Diorama; hotspot trỏ tới mô hình (link detail).
14. **404.html** — Glitch 404 · nút Trang chủ/Quay lại · quick links · giọng hobby vui.

### Admin
1. **admin/login.html** — Card đăng nhập admin riêng · key `ichie_admin` · demo creds.
2. **admin/dashboard.html** — Sidebar + topbar · 4 KPI · biểu đồ doanh thu 7 ngày · best-seller (mô hình) · đơn mới.
3. **admin/products.html** — Bảng SP + filter danh mục · modal Thêm/Sửa (ảnh, tên, brand, danh mục, giá, tồn, trạng thái) · **thêm field Grade/Scale/Series**.
4. **admin/categories.html** — Bảng danh mục (Gundam/Figure/Tokusatsu/Phụ kiện + icon + slug) · modal.
5. **admin/orders.html** — Bảng đơn + filter trạng thái + đổi trạng thái inline · modal chi tiết · mã **#ICHIE-** · COD/MoMo/VNPay.
6. **admin/users.html** — Tab Khách hàng / Nhân viên · modal sửa/thêm + **permission grid** · email @ichie.vn.
7. **admin/coupons.html** — Bảng coupon + form tạo · mã **ICHIESALE / FREESHIP / GUNPLA15**.
8. **admin/suppliers.html** — 4 KPI + bảng NPP · **Bandai Spirits / Good Smile / Kotobukiya / Megahouse / Tamiya** (cờ Nhật) · modal.
9. **admin/revenue.html** — 4 KPI · biểu đồ 12 tháng + filter · bảng chi tiết · **sidebar đủ 8 mục** (bản cũ thiếu link Nhà phân phối).

---

## 7. Mô hình dữ liệu (cho data demo & .NET sau này)
- **Product**: id, name (gốc), slug, brandId, categoryId, seriesId, grade, scale, material, price, salePrice, images[], stock, status (InStock/PreOrder/OutOfStock), expectedDate, rating, reviewCount
- **Category, Brand, Series**: id, name, slug, icon, description
- **Order / OrderItem**: code (#ICHIE-), userId, items[], subtotal, shipping, discount, total, status, payment, address, createdAt
- **Review, Wishlist, User, Role, Coupon, Supplier**

---

## 8. Tính năng & nghiệp vụ
| Nhóm | Tính năng | Pha tĩnh | Cần backend |
|---|---|---|---|
| Mua hàng | Giỏ hàng, thêm/xoá/sửa SL, coupon | ✅ (localStorage) | Lưu đơn thật |
| Pre-order | Badge + đặt cọc theo đợt | ✅ UI | Logic đặt cọc |
| Lọc/tìm | Filter danh mục/grade/scale/giá, sort, search | ✅ (data-*) | — |
| Tài khoản | Đăng nhập/ký, Google/FB, wishlist, thông báo hàng về | ✅ UI giả | Auth thật |
| Đánh giá | Sao + bình luận | ✅ UI | Lưu review |
| Admin | CRUD SP/danh mục/đơn/user/coupon/NPP, dashboard, phân quyền | ✅ UI | DB + API |

---

## 9. Lộ trình xây dựng (roadmap)

| Pha | Nội dung | DoD (hoàn thành khi) |
|---|---|---|
| **P0 — Nền tảng** | tokens.css + base + components; layout chung (navbar/footer/trust bar); data demo; **index.html** | Trang chủ chạy đúng theme mới, responsive 3→1 cột, duyệt OK |
| **P1 — Catalog** | products · detail | Lọc/sort/search chạy; trang chi tiết đầy đủ |
| **P2 — Mua hàng** | cart · checkout · order-success | Luồng giỏ → thanh toán → thành công thông suốt |
| **P3 — Tài khoản/đơn** | login · profile · order-history · order-detail | Auth UI + quản lý đơn phía khách |
| **P4 — Nội dung** | about · contact · showcase · 404 | 4 trang phụ hoàn thiện |
| **P5 — Admin** | 9 trang admin | CRUD UI + dashboard + phân quyền |
| **P6 — (sau) Backend** | Port ASP.NET Core MVC + EF Core + SQL Server | DB + API + admin thật |

> Theo thói quen nhóm: **commit + push sau mỗi pha**.

---

## 10. Gợi ý phân công (nhóm 10)
- **Bạn A** — Design system (P0) + Catalog (P1)
- **Bạn B** — Mua hàng (P2) + Tài khoản/đơn (P3)
- **Bạn C** — Nội dung (P4) + nửa Admin (P5)
- **Bạn D** — nửa Admin (P5) + data/JS modules + kiểm thử
> (Điều chỉnh theo số thành viên thật.)

---

## 11. Quy ước & ghi chú
- Responsive breakpoints: ≥1200 (3 cột) · 768–1199 (2 cột) · <768 (1 cột)
- Accessibility: alt cho ảnh, aria-label nút icon, contrast đạt chuẩn trên nền trắng
- Tên file ảnh sản phẩm: `products/{loại}/{slug}/1.webp`
- Git: nhánh `main`, commit message tiếng Việt rõ ràng, push sau mỗi pha
