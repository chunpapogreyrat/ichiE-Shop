# ichiE Shop — Prompt cho Google Stitch (vẽ mockup 23 màn hình)

> **Cách dùng:**
> 1. Dán khối **STYLE** (mục A) trước để Stitch nắm "chất" thiết kế.
> 2. Với mỗi trang storefront, dán: `STYLE` + `GLOBAL LAYOUT` (mục A2) + **prompt màn hình** (mục B/C). Trang `admin/` và `login.html` KHÔNG dùng GLOBAL LAYOUT.
> 3. Prompt viết bằng tiếng Anh cho Stitch hiểu tốt; chữ hiển thị (tiếng Việt) để trong ngoặc kép — Stitch sẽ render đúng. Bạn có thể prompt bằng tiếng Việt nếu thích.
> 4. Thiết bị: **Desktop web** (chọn Web/Desktop trong Stitch). Mobile cứ để Stitch tự responsive.

---

## A. STYLE — Khối phong cách chung (dán đầu tiên / mỗi màn hình)

```
Design a modern e-commerce website called "ichiE Shop" that sells Gundam model kits (Gunpla),
Tokusatsu toys, and anime figures. Target users: Vietnamese anime/tokusatsu fans and collectors.

VISUAL STYLE: clean, professional yet friendly and approachable — a trustworthy hobby store.
Light theme. Backgrounds: white (#FFFFFF) and very light blue-gray (#F5F8FC). Primary brand color
blue (#378ADD, dark variant #185FA5), pale-blue surfaces (#E6F1FB). Accent RED (#E24B4A) only for
sale prices and discounts; AMBER/YELLOW (#EF9F27) only for badges like "Pre-order", "Mới", "Hot".
Text dark slate (#1F2733), muted gray (#5F6B7A).

TYPOGRAPHY: rounded, friendly sans-serif (Nunito). Bold rounded headings.

COMPONENTS: cards with rounded corners (16–20px) and SOFT subtle shadows on white background,
lifting slightly on hover. Buttons are PILL-shaped (fully rounded) in brand blue with white text,
brightening on hover; secondary buttons are outline blue. Product images are real photos on white.

LAYOUT: desktop-first, spacious, lots of whitespace — but with a distinctive "hobby portal" chrome
used on EVERY storefront page (see GLOBAL LAYOUT in section A2): a slim TOP BRAND BAR + a LEFT vertical
NAV RAIL + main content on the right. Product grids show 3 items per row with large images. A trust
bar shows four items: "Chính hãng" · "Đổi trả 7 ngày" · "Freeship" · "Đánh giá thật".

LANGUAGE: Vietnamese UI labels; product & series names kept in original English/Japanese; prices in
Vietnamese đồng (VND, e.g. "1.250.000₫").
```

---

## A2. GLOBAL LAYOUT — bố cục khung dùng cho MỌI trang storefront

> Dán kèm khi vẽ mọi trang frontend (TRỪ `login.html` full-screen và các trang `admin/`).
> Điểm "độc lạ" kiểu hobby-portal — nhưng giữ SẠCH & thoáng, đừng nhồi nhét như shop dày đặc.

```
EVERY storefront page shares this chrome (restate it when generating each screen):
- TOP BRAND BAR (slim): the ichiE Gundam-head logo on the left; then a horizontally-scrollable row of
  BRAND quick-links with small logos/icons — "Bandai", "Good Smile", "Kotobukiya", "Megahouse",
  "Tamashii Nations", "Banpresto", "Max Factory"; on the right a search icon, an account/login icon,
  and a cart icon with a count badge.
- LEFT VERTICAL NAV RAIL (~220px, on EVERY page): primary links with icons — "Trang chủ"
  (active = filled blue pill), "Hàng mới về", "Khuyến mãi", and a highlighted OUTLINE "Pre-order" pill;
  a thin divider; then a "BEST SELLER" mini-list of 3–4 small rows (thumbnail + name + red price).
- MAIN CONTENT sits to the RIGHT of the rail.
- Keep it AIRY: thin rail, generous whitespace, soft white cards — cleaner/less dense than typical
  Vietnamese hobby shops.
- Mobile: the rail collapses into a hamburger drawer; the brand bar scrolls horizontally.
```

---

## B. FRONTEND — 14 màn hình

### 1. Trang chủ — `index.html`
```
Homepage for ichiE Shop (use STYLE + GLOBAL LAYOUT above: top brand bar + left nav rail + main content).
- Thin scrolling announcement bar above the brand bar: "Freeship đơn từ 500K", "Hàng chính hãng Bandai/GSC", "Pre-order mở".
- MAIN CONTENT (to the right of the nav rail), top to bottom:
  - Hero slider (large rotating banner) promoting a featured kit, e.g. "MG Freedom Gundam Ver.2.0 — Pre-order", blue theme + amber CTA pill "Đặt trước ngay".
  - "Mua theo series": a horizontally-scrollable row of CIRCULAR character avatars with labels (Gundam SEED, Kamen Rider, One Piece, Demon Slayer, Nendoroid, Pokémon).
  - "SALE TRONG NGÀY" box with a countdown timer + a carousel of discounted product cards (red price + strikethrough).
  - "Hàng mới & Pre-order" grid of product cards, 3 per row.
  - Partners logo strip and footer (see below).
- Product card: real photo on white, top-left badge ("Pre-order"/"Mới"/"-20%"), brand (e.g. "Bandai"), name ("RG 1/144 Nu Gundam"), tiny spec line ("RG · 1/144"), star rating, price in red, a blue pill "add to cart" icon button, a wishlist heart.
- Partners logo strip: Bandai, Good Smile Company, Kotobukiya, Max Factory, Tamashii Nations.
- Footer: 4 columns (brand + socials, "SẢN PHẨM", "HỖ TRỢ", "THANH TOÁN" icons), copyright.
- A slide-in cart drawer and a full-screen search overlay (can be shown as a separate state).
```

### 2. Danh sách sản phẩm — `products.html`
```
Product listing / catalog page for ichiE Shop (use STYLE + GLOBAL LAYOUT: top brand bar + left nav rail + main content).
- In the MAIN CONTENT (right of the nav rail): breadcrumb "Trang chủ > Sản phẩm", page title "Bộ Sưu Tập Mô Hình", subtitle "Gunpla & figure chính hãng".
- A horizontal FILTER BAR above the grid (so it coexists with the left nav rail — do NOT add a second left sidebar):
  category chips "Tất cả / Gundam / Figure / Tokusatsu / Phụ kiện"; dropdowns "Grade" (HG/RG/MG/PG/SD),
  "Scale" (1/144, 1/100, 1/60, 1/7, 1/8), "Khoảng giá" (<1tr, 1–3tr, 3–5tr, >5tr); a result count "Hiển thị 24 sản phẩm";
  and a sort dropdown "Mới nhất / Giá tăng / Giá giảm".
- Then a grid of product cards, 3 per row, large images, with badges, brand, name, spec, star rating, price, blue pill add button.
- Pagination at the bottom. Include one empty-state example ("Không tìm thấy sản phẩm").
```

### 3. Chi tiết sản phẩm — `detail.html`
```
Product detail page for ichiE Shop (STYLE above). Showcase "RG 1/144 RX-93 ν Gundam" by Bandai.
- Breadcrumb "Trang chủ > Mô Hình Gundam > RG Nu Gundam".
- Two columns: LEFT image gallery (large main photo on white + thumbnail strip below, a "-15%" discount badge).
  RIGHT info panel: brand "Bandai", title "RG 1/144 RX-93 ν Gundam", subtitle "Real Grade · tỉ lệ 1/144 · series Gundam",
  star rating + "(128 đánh giá)", price box (red price "1.250.000₫", old price strikethrough, "Tiết kiệm 230.000₫"),
  stock status "Còn hàng", spec chips ("Grade RG", "1/144", "190+ chi tiết", "Khớp linh hoạt"),
  variant swatches labeled "Phiên bản:" (Standard / Ver.Ka / Titanium / Clear),
  quantity stepper, a blue pill "Thêm vào giỏ" + an outline "Mua ngay", and a policy list (freeship / hàng chính hãng / đổi trả 7 ngày).
- Reviews section: list of review cards (avatar, name, stars, hobby-style comment "snap-fit dễ lắp, chi tiết sắc nét") + a write-review form with a star picker.
- "Sản phẩm tương tự" carousel of related Gunpla/figures.
```

### 4. Giỏ hàng — `cart.html`
```
Shopping cart page for ichiE Shop (STYLE above).
- Breadcrumb "Trang chủ / Giỏ hàng", title "Giỏ hàng", a free-shipping progress bar ("Mua thêm 150.000₫ để được freeship").
- LEFT: cart item rows (product photo, brand, name "MG Sazabi Ver.Ka", variant meta "Grade MG · 1/100", unit price, quantity stepper, remove button, line total). Column headers "Sản phẩm / Số lượng / Tổng".
- RIGHT: order summary card (Tạm tính, Ưu đãi, Tổng cộng, order note textarea, coupon input + "Áp dụng" button, a blue pill "Thanh toán" button, "Tiếp tục mua sắm" link).
- Include an empty-cart state example.
```

### 5. Thanh toán — `checkout.html`
```
Checkout page for ichiE Shop (STYLE above).
- Breadcrumb + a 3-step indicator (1 Giỏ hàng ✓, 2 Thông tin & Thanh toán ●, 3 Hoàn tất).
- LEFT form, three panels: "Thông Tin Giao Hàng" (Họ tên, SĐT, Email, Tỉnh/Thành select, Quận/Huyện select, Địa chỉ, Ghi chú);
  "Phương Thức Vận Chuyển" (radio cards: Tiêu chuẩn / Hỏa tốc + price); 
  "Phương Thức Thanh Toán" (radio cards with icons: COD, MoMo, Chuyển khoản, VNPay).
- RIGHT sticky order summary: mini item list with thumbnail + qty badge, coupon field, subtotal/shipping/discount/total rows, a blue pill "Đặt hàng" button, trust badges (Bảo mật SSL, Đổi trả 7 ngày, Chính hãng 100%).
```

### 6. Đặt hàng thành công — `order-success.html`
```
Order success / confirmation page for ichiE Shop (STYLE above).
- Centered large success check icon, order code "#ICHIE-284619", title "Đặt hàng thành công!", thank-you text.
- A summary card (Mã đơn hàng, Giao hàng dự kiến, Thanh toán, Tổng thanh toán).
- A 4-step order status tracker (Đã đặt hàng ✓ / Đang đóng gói ● / Đang giao / Đã nhận) with icons.
- Two buttons: blue pill "Tiếp tục mua sắm", outline "Theo dõi đơn hàng".
- A small celebratory toast/modal with an otaku slogan "Mô hình sắp về tay, kệ trưng đã sẵn sàng!".
```

### 7. Lịch sử đơn hàng — `order-history.html`
```
Order history page for ichiE Shop (STYLE above).
- Breadcrumb + title "Lịch sử đơn hàng".
- Status filter tabs: "Tất cả / Chờ xác nhận / Pre-order / Đang giao / Đã giao / Đã huỷ".
- A list of order cards, each row: order code "#ICHIE-284619" + date, product count, total price, a colored status badge, an outline "Xem chi tiết" button.
- Pagination at the bottom.
```

### 8. Chi tiết đơn hàng — `order-detail.html`
```
Order detail page for ichiE Shop (STYLE above).
- Breadcrumb + header with order code "#ICHIE-284619", order date, status badge "Chờ xác nhận".
- A 4-step status tracker.
- Two columns: LEFT "Sản phẩm trong đơn" panel (item rows: photo, name, meta "Grade MG · 1/100", unit price × qty, line total) + "Thông tin giao hàng" panel (recipient, phone, address, note).
- RIGHT: "Tóm tắt thanh toán" panel (subtotal, shipping, discount, total) + "Phương thức" panel (COD) with a red outline "Huỷ đơn hàng" button.
```

### 9. Đăng nhập / Đăng ký — `login.html`
```
Authentication page for ichiE Shop (STYLE above) on a clean full-screen layout (no main navbar/footer).
- A centered card with a sliding panel that switches between "Đăng nhập", "Đăng ký", and "Quên mật khẩu".
- Fields with leading icons (Email, Mật khẩu with show/hide; register adds Họ tên + Xác nhận mật khẩu), a primary blue pill submit button.
- Social login buttons: "Đăng nhập với Google", "Đăng nhập với Facebook".
- A friendly welcome side panel with collector tone: "Chào mừng Modeler!" and CTA "Khám phá kho mô hình".
- A small logo "ichiE shop" top-left, "← Trở về trang chủ" link.
```

### 10. Trang cá nhân — `profile.html`
```
User account dashboard for ichiE Shop (STYLE above).
- Profile hero: avatar, name, member-since, a tier badge "Otaku Vàng", reward points "ĐIỂM THƯỞNG 3.580".
- A row of 4 stat cards (Đơn hàng, Đang giao, Wishlist, Điểm thưởng).
- Two columns: LEFT sidebar tabs (Tổng quan, Thông tin cá nhân, Đơn hàng, Địa chỉ, Wishlist, Đổi mật khẩu, Đăng xuất).
  RIGHT content for the active tab: e.g. Overview = personal info form + a recent-orders table + a small wishlist of Gunpla/figures.
```

### 11. Giới thiệu — `about.html`
```
About-us page for ichiE Shop (STYLE above).
- Hero banner "Về ichiE Shop", subtitle "Thiên đường mô hình Gundam, Tokusatsu & figure anime cho dân sưu tầm".
- A row of 4 animated count-up stats (Năm kinh nghiệm, Sản phẩm chính hãng, Thương hiệu hợp tác, Khách hàng tin tưởng).
- Mission & Vision cards; a "Giá trị cốt lõi" section of 3 value cards (Chính hãng, Đam mê, Cộng đồng modeler).
- A team section (3–4 member cards). A closing CTA banner "Mở rộng bộ sưu tập của bạn" with a blue pill button.
```

### 12. Liên hệ — `contact.html`
```
Contact page for ichiE Shop (STYLE above).
- Header "Kết nối với ichiE", subtitle.
- Two columns: LEFT contact info (địa chỉ cửa hàng, hotline, email, giờ mở cửa) + an embedded Google Map.
  RIGHT a contact form (Họ tên, Email, Chủ đề select [Tư vấn sản phẩm / Pre-order & P-Bandai / Thông tin đơn hàng / Hợp tác / Khác], Nội dung textarea, blue pill "Gửi tin nhắn").
- A trust feature strip below (Phản hồi nhanh, Hỗ trợ tận tâm, Bảo mật).
```

### 13. Góc Trưng Bày — `showcase.html`
```
Community showcase gallery for ichiE Shop (STYLE above) — replaces a "setups" page.
- Header "Góc Trưng Bày", subtitle "Tủ trưng bày & diorama của cộng đồng — bấm điểm sáng để xem mô hình".
- Filter buttons: "Tất cả / Gundam / Tokusatsu / Figure / Diorama".
- A masonry gallery of photo cards (display shelves & dioramas), each with a category tag and clickable HOTSPOT dots that pop a tooltip showing the model used (e.g. "MG Freedom Gundam") + a "Xem chi tiết" link.
```

### 14. Trang lỗi 404 — `404.html`
```
A friendly 404 not-found page for ichiE Shop (STYLE above).
- Big "404" headline, message "Lạc mất trang này rồi!", subtext "Quay lại và tiếp tục săn mô hình nào, đồng chí otaku!".
- A blue pill "Về trang chủ" button + an outline "Quay lại" button.
- A row of quick links (Mô hình & Figure, Góc Trưng Bày, Liên hệ hỗ trợ).
```

---

## C. ADMIN — 9 màn hình (giao diện quản trị, vẫn nền sáng xanh/trắng)

> Admin dùng layout: **sidebar trái cố định** (brand "ichiE ADMIN" + menu: Dashboard, Sản phẩm, Danh mục, Đơn hàng, Tài khoản, Mã giảm giá, Nhà phân phối, Doanh thu) + **topbar** (search, chuông thông báo, avatar admin + đăng xuất). Giữ cùng style trắng/xanh, card bo góc + bóng mềm, bảng sạch.

### 1. Admin đăng nhập — `admin/login.html`
```
Admin login screen for "ichiE ADMIN" (STYLE above, but a focused centered card on a soft gradient blue/white background).
- A card with a shield badge "Khu vực quản trị", title "Đăng nhập quản trị", fields (Tài khoản, Mật khẩu with show/hide), an inline message strip, a blue pill submit button, and a small demo-credentials hint.
```

### 2. Bảng điều khiển — `admin/dashboard.html`
```
Admin dashboard for ichiE Shop (admin layout above).
- Page title "Dashboard". A row of 4 KPI stat cards (Doanh thu tháng, Đơn hàng, Sản phẩm, Người dùng) each with an icon and an up/down trend pill.
- Two columns: LEFT a "Doanh thu 7 ngày" bar chart with a range select; RIGHT a "Bán chạy nhất" list of products (thumbnail + name "RG RX-78-2 Gundam" + sales count).
- Below: a "Đơn hàng mới nhất" data table (Mã đơn #ICHIE-, khách hàng, ngày, tổng, status badge).
```

### 3. Quản lý sản phẩm — `admin/products.html`
```
Admin product management for ichiE Shop (admin layout above).
- Header "Quản lý sản phẩm", subtitle "40 sản phẩm / 4 danh mục", a blue pill "Thêm sản phẩm" button.
- A data table with a category filter select; columns: Sản phẩm (thumbnail + name + brand), Danh mục, Giá bán, Tồn kho, Trạng thái (badge Còn hàng / Sắp hết / Hết hàng), Thao tác (edit, delete icons). Pagination.
- An "Add/Edit product" modal: image upload + preview, Tên, Brand, Danh mục select, Grade select (HG/RG/MG/PG), Scale, Series, Giá, Tồn kho, Trạng thái.
```

### 4. Quản lý danh mục — `admin/categories.html`
```
Admin category management for ichiE Shop (admin layout above).
- Header "Quản lý danh mục" + "Thêm danh mục" button.
- A table: Danh mục (round icon + name: Gundam/Gunpla, Figure Anime, Tokusatsu, Phụ kiện & Dụng cụ), Số sản phẩm, Slug (code chip), Trạng thái, Thao tác.
- An add/edit category modal (Tên, Slug, Icon class, Mô tả, Trạng thái).
```

### 5. Quản lý đơn hàng — `admin/orders.html`
```
Admin order management for ichiE Shop (admin layout above).
- Header "Quản lý đơn hàng", subtitle "1.284 đơn / 12 chờ xác nhận".
- A data table with a status filter; columns: Mã đơn #ICHIE-, Khách hàng (+phone), Ngày đặt, Tổng tiền, Thanh toán (COD/MoMo/VNPay badge), Đổi trạng thái (inline select). Pagination.
- An order-detail modal (read-only customer info + an editable order-status select).
```

### 6. Quản lý tài khoản — `admin/users.html`
```
Admin account management for ichiE Shop (admin layout above).
- Header "Quản lý tài khoản" with a sliding tab switch "Khách hàng / Nhân viên" and a "Thêm tài khoản" button.
- Customers table (Người dùng + avatar, Email, SĐT, Đơn hàng, Trạng thái, Thao tác) and Staff table (… Chức vụ …).
- An edit-user modal with avatar upload, role, status, and a staff-only PERMISSION GRID (toggle switches for Sản phẩm/Đơn hàng/Tài khoản/Mã giảm giá/Danh mục/Doanh thu/Nhà phân phối) with presets (Sale/Kho/Marketing).
```

### 7. Quản lý mã giảm giá — `admin/coupons.html`
```
Admin coupon management for ichiE Shop (admin layout above).
- Header "Quản lý mã giảm giá".
- Two columns: LEFT a table of active coupons (Mã code "ICHIESALE"/"FREESHIP"/"GUNPLA15", Giảm (% or VND), Đã dùng, Hạn, Trạng thái, Thao tác); RIGHT a "Tạo mã mới" form (code, loại giảm select, giá trị, đơn tối thiểu, giới hạn lượt, ngày hết hạn, trạng thái).
- An edit-coupon modal mirroring the form.
```

### 8. Quản lý nhà phân phối — `admin/suppliers.html`
```
Admin supplier management for ichiE Shop (admin layout above).
- Header "Nhà phân phối", "Thêm nhà phân phối" button. A row of 4 KPI stat cards (Đang hợp tác, SKU đang nhập, Tổng nhập quý này, Thời gian giao hàng).
- A table: Nhà phân phối (logo + name "Bandai Spirits" + specialty "Gunpla & S.H.Figuarts"), Liên hệ, Quốc gia (cờ Nhật 🇯🇵), SKU, Hợp đồng đến, Trạng thái, Thao tác. Suppliers: Bandai Spirits, Good Smile Company, Kotobukiya, Megahouse, Tamiya.
- Add/Edit supplier modal (Tên, Quốc gia, Email, SĐT, SKU, Ngày hết hợp đồng, Trạng thái, Ghi chú).
```

### 9. Doanh thu / báo cáo — `admin/revenue.html`
```
Admin revenue analytics for ichiE Shop (admin layout above).
- Page title "Doanh thu", subtitle "Thống kê theo tháng". A row of 4 KPI stat cards (Doanh thu tháng này, Đơn hoàn thành, Giá trị TB/đơn, Khách mới).
- A "Biểu đồ doanh thu 12 tháng" bar chart with month & year filter selects.
- A detail table: Tháng, Doanh thu, Đơn hàng, Trung bình/đơn, So tháng trước (a +/- % badge).
```

---

## D. Mẹo cho kết quả Stitch đẹp
- Vẽ **Trang chủ trước** → khoá được style, các màn sau bảo Stitch "same style as homepage".
- Nếu màn ra lệch tông: dán lại 3 dòng màu + "rounded Nunito font, pill buttons, soft-shadow cards".
- Xuất từng màn → lưu ảnh vào `E:\ichiE_Shop\assets\images\mockups\` để mình bám theo khi code.
- Stitch cho xuất code/Figma — nhưng mình **chỉ cần ảnh mockup** là đủ để viết HTML/CSS/JS chuẩn theo design system.
