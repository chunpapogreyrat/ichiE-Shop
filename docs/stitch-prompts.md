# ichiE Shop � Prompt cho Google Stitch (v? mockup 23 m�n h�nh)

> **C�ch d�ng:**
> 1. D�n kh?i **STYLE** (m?c A) tru?c d? Stitch n?m "ch?t" thi?t k?.
> 2. V?i m?i trang storefront, d�n: `STYLE` + `GLOBAL LAYOUT` (m?c A2) + **prompt m�n h�nh** (m?c B/C). Trang `admin/` v� `login.html` KH�NG d�ng GLOBAL LAYOUT.
> 3. Prompt vi?t b?ng ti?ng Anh cho Stitch hi?u t?t; ch? hi?n th? (ti?ng Vi?t) d? trong ngo?c k�p � Stitch s? render d�ng. B?n c� th? prompt b?ng ti?ng Vi?t n?u th�ch.
> 4. Thi?t b?: **Desktop web** (ch?n Web/Desktop trong Stitch). Mobile c? d? Stitch t? responsive.

---

## A. STYLE � Kh?i phong c�ch chung (d�n d?u ti�n / m?i m�n h�nh)

```
Design a modern e-commerce website called "ichiE Shop" that sells Gundam model kits (Gunpla),
Tokusatsu toys, and anime figures. Target users: Vietnamese anime/tokusatsu fans and collectors.

VISUAL STYLE: clean, professional yet friendly and approachable � a trustworthy hobby store.
Light theme. Backgrounds: white (#FFFFFF) and very light blue-gray (#F5F8FC). Primary brand color
blue (#378ADD, dark variant #185FA5), pale-blue surfaces (#E6F1FB). Accent RED (#E24B4A) only for
sale prices and discounts; AMBER/YELLOW (#EF9F27) only for badges like "Pre-order", "M?i", "Hot".
Text dark slate (#1F2733), muted gray (#5F6B7A).

TYPOGRAPHY: rounded, friendly sans-serif (Nunito). Bold rounded headings.

COMPONENTS: cards with rounded corners (16�20px) and SOFT subtle shadows on white background,
lifting slightly on hover. Buttons are PILL-shaped (fully rounded) in brand blue with white text,
brightening on hover; secondary buttons are outline blue. Product images are real photos on white.

LAYOUT: desktop-first, spacious, lots of whitespace � but with a distinctive "hobby portal" chrome
used on EVERY storefront page (see GLOBAL LAYOUT in section A2): a slim TOP BRAND BAR + a LEFT vertical
NAV RAIL + main content on the right. Product grids show 3 items per row with large images. A trust
bar shows four items: "Ch�nh h�ng" � "�?i tr? 7 ng�y" � "Freeship" � "��nh gi� th?t".

LANGUAGE: Vietnamese UI labels; product & series names kept in original English/Japanese; prices in
Vietnamese d?ng (VND, e.g. "1.250.000?").
```

---

## A2. GLOBAL LAYOUT � b? c?c khung d�ng cho M?I trang storefront

> D�n k�m khi v? m?i trang frontend (TR? `login.html` full-screen v� c�c trang `admin/`).
> �i?m "d?c l?" ki?u hobby-portal � nhung gi? S?CH & tho�ng, d?ng nh?i nh�t nhu shop d�y d?c.

```
EVERY storefront page shares this chrome (restate it when generating each screen):
- TOP BRAND BAR (slim): the ichiE Gundam-head logo on the left; then a horizontally-scrollable row of
  BRAND quick-links with small logos/icons � "Bandai", "Good Smile", "Kotobukiya", "Megahouse",
  "Tamashii Nations", "Banpresto", "Max Factory"; on the right a search icon, an account/login icon,
  and a cart icon with a count badge.
- LEFT VERTICAL NAV RAIL (~220px, on EVERY page): primary links with icons � "Trang ch?"
  (active = filled blue pill), "H�ng m?i v?", "Khuy?n m�i", and a highlighted OUTLINE "Pre-order" pill;
  a thin divider; then a "BEST SELLER" mini-list of 3�4 small rows (thumbnail + name + red price).
- MAIN CONTENT sits to the RIGHT of the rail.
- Keep it AIRY: thin rail, generous whitespace, soft white cards � cleaner/less dense than typical
  Vietnamese hobby shops.
- Mobile: the rail collapses into a hamburger drawer; the brand bar scrolls horizontally.
```

---

## B. FRONTEND � 14 m�n h�nh

### 1. Trang ch? � `index.html`
```
Homepage for ichiE Shop (use STYLE + GLOBAL LAYOUT above: top brand bar + left nav rail + main content).
- Thin scrolling announcement bar above the brand bar: "Freeship don t? 500K", "H�ng ch�nh h�ng Bandai/GSC", "Pre-order m?".
- MAIN CONTENT (to the right of the nav rail), top to bottom:
  - Hero slider (large rotating banner) promoting a featured kit, e.g. "MG Freedom Gundam Ver.2.0 � Pre-order", blue theme + amber CTA pill "�?t tru?c ngay".
  - "Mua theo series": a horizontally-scrollable row of CIRCULAR character avatars with labels (Gundam SEED, Kamen Rider, One Piece, Demon Slayer, Nendoroid, Pok�mon).
  - "SALE TRONG NG�Y" box with a countdown timer + a carousel of discounted product cards (red price + strikethrough).
  - "H�ng m?i & Pre-order" grid of product cards, 3 per row.
  - Partners logo strip and footer (see below).
- Product card: real photo on white, top-left badge ("Pre-order"/"M?i"/"-20%"), brand (e.g. "Bandai"), name ("RG 1/144 Nu Gundam"), tiny spec line ("RG � 1/144"), star rating, price in red, a blue pill "add to cart" icon button, a wishlist heart.
- Partners logo strip: Bandai, Good Smile Company, Kotobukiya, Max Factory, Tamashii Nations.
- Footer: 4 columns (brand + socials, "S?N PH?M", "H? TR?", "THANH TO�N" icons), copyright.
- A slide-in cart drawer and a full-screen search overlay (can be shown as a separate state).
```

### 2. Danh s�ch s?n ph?m � `products.html`
```
Product listing / catalog page for ichiE Shop (use STYLE + GLOBAL LAYOUT: top brand bar + left nav rail + main content).
- In the MAIN CONTENT (right of the nav rail): breadcrumb "Trang ch? > S?n ph?m", page title "B? Suu T?p M� H�nh", subtitle "Gunpla & figure ch�nh h�ng".
- A horizontal FILTER BAR above the grid (so it coexists with the left nav rail � do NOT add a second left sidebar):
  category chips "T?t c? / Gundam / Figure / Tokusatsu / Ph? ki?n"; dropdowns "Grade" (HG/RG/MG/PG/SD),
  "Scale" (1/144, 1/100, 1/60, 1/7, 1/8), "Kho?ng gi�" (<1tr, 1�3tr, 3�5tr, >5tr); a result count "Hi?n th? 24 s?n ph?m";
  and a sort dropdown "M?i nh?t / Gi� tang / Gi� gi?m".
- Then a grid of product cards, 3 per row, large images, with badges, brand, name, spec, star rating, price, blue pill add button.
- Pagination at the bottom. Include one empty-state example ("Kh�ng t�m th?y s?n ph?m").
```

### 3. Chi ti?t s?n ph?m � `detail.html`
```
Product detail page for ichiE Shop (STYLE above). Showcase "RG 1/144 RX-93 ? Gundam" by Bandai.
- Breadcrumb "Trang ch? > M� H�nh Gundam > RG Nu Gundam".
- Two columns: LEFT image gallery (large main photo on white + thumbnail strip below, a "-15%" discount badge).
  RIGHT info panel: brand "Bandai", title "RG 1/144 RX-93 ? Gundam", subtitle "Real Grade � t? l? 1/144 � series Gundam",
  star rating + "(128 d�nh gi�)", price box (red price "1.250.000?", old price strikethrough, "Ti?t ki?m 230.000?"),
  stock status "C�n h�ng", spec chips ("Grade RG", "1/144", "190+ chi ti?t", "Kh?p linh ho?t"),
  variant swatches labeled "Phi�n b?n:" (Standard / Ver.Ka / Titanium / Clear),
  quantity stepper, a blue pill "Th�m v�o gi?" + an outline "Mua ngay", and a policy list (freeship / h�ng ch�nh h�ng / d?i tr? 7 ng�y).
- Reviews section: list of review cards (avatar, name, stars, hobby-style comment "snap-fit d? l?p, chi ti?t s?c n�t") + a write-review form with a star picker.
- "S?n ph?m tuong t?" carousel of related Gunpla/figures.
```

### 4. Gi? h�ng � `cart.html`
```
Shopping cart page for ichiE Shop (STYLE above).
- Breadcrumb "Trang ch? / Gi? h�ng", title "Gi? h�ng", a free-shipping progress bar ("Mua th�m 150.000? d? du?c freeship").
- LEFT: cart item rows (product photo, brand, name "MG Sazabi Ver.Ka", variant meta "Grade MG � 1/100", unit price, quantity stepper, remove button, line total). Column headers "S?n ph?m / S? lu?ng / T?ng".
- RIGHT: order summary card (T?m t�nh, Uu d�i, T?ng c?ng, order note textarea, coupon input + "�p d?ng" button, a blue pill "Thanh to�n" button, "Ti?p t?c mua s?m" link).
- Include an empty-cart state example.
```

### 5. Thanh to�n � `checkout.html`
```
Checkout page for ichiE Shop (STYLE above).
- Breadcrumb + a 3-step indicator (1 Gi? h�ng ?, 2 Th�ng tin & Thanh to�n ?, 3 Ho�n t?t).
- LEFT form, three panels: "Th�ng Tin Giao H�ng" (H? t�n, S�T, Email, T?nh/Th�nh select, Qu?n/Huy?n select, �?a ch?, Ghi ch�);
  "Phuong Th?c V?n Chuy?n" (radio cards: Ti�u chu?n / H?a t?c + price); 
  "Phuong Th?c Thanh To�n" (radio cards with icons: COD, MoMo, Chuy?n kho?n, VNPay).
- RIGHT sticky order summary: mini item list with thumbnail + qty badge, coupon field, subtotal/shipping/discount/total rows, a blue pill "�?t h�ng" button, trust badges (B?o m?t SSL, �?i tr? 7 ng�y, Ch�nh h�ng 100%).
```

### 6. �?t h�ng th�nh c�ng � `order-success.html`
```
Order success / confirmation page for ichiE Shop (STYLE above).
- Centered large success check icon, order code "#ICHIE-284619", title "�?t h�ng th�nh c�ng!", thank-you text.
- A summary card (M� don h�ng, Giao h�ng d? ki?n, Thanh to�n, T?ng thanh to�n).
- A 4-step order status tracker (�� d?t h�ng ? / �ang d�ng g�i ? / �ang giao / �� nh?n) with icons.
- Two buttons: blue pill "Ti?p t?c mua s?m", outline "Theo d�i don h�ng".
- A small celebratory toast/modal with an otaku slogan "M� h�nh s?p v? tay, k? trung d� s?n s�ng!".
```

### 7. L?ch s? don h�ng � `order-history.html`
```
Order history page for ichiE Shop (STYLE above).
- Breadcrumb + title "L?ch s? don h�ng".
- Status filter tabs: "T?t c? / Ch? x�c nh?n / Pre-order / �ang giao / �� giao / �� hu?".
- A list of order cards, each row: order code "#ICHIE-284619" + date, product count, total price, a colored status badge, an outline "Xem chi ti?t" button.
- Pagination at the bottom.
```

### 8. Chi ti?t don h�ng � `order-detail.html`
```
Order detail page for ichiE Shop (STYLE above).
- Breadcrumb + header with order code "#ICHIE-284619", order date, status badge "Ch? x�c nh?n".
- A 4-step status tracker.
- Two columns: LEFT "S?n ph?m trong don" panel (item rows: photo, name, meta "Grade MG � 1/100", unit price � qty, line total) + "Th�ng tin giao h�ng" panel (recipient, phone, address, note).
- RIGHT: "T�m t?t thanh to�n" panel (subtotal, shipping, discount, total) + "Phuong th?c" panel (COD) with a red outline "Hu? don h�ng" button.
```

### 9. �ang nh?p / �ang k� � `login.html`
```
Authentication page for ichiE Shop (STYLE above) on a clean full-screen layout (no main navbar/footer).
- A centered card with a sliding panel that switches between "�ang nh?p", "�ang k�", and "Qu�n m?t kh?u".
- Fields with leading icons (Email, M?t kh?u with show/hide; register adds H? t�n + X�c nh?n m?t kh?u), a primary blue pill submit button.
- Social login buttons: "�ang nh?p v?i Google", "�ang nh?p v?i Facebook".
- A friendly welcome side panel with collector tone: "Ch�o m?ng Modeler!" and CTA "Kh�m ph� kho m� h�nh".
- A small logo "ichiE shop" top-left, "? Tr? v? trang ch?" link.
```

### 10. Trang c� nh�n � `profile.html`
```
User account dashboard for ichiE Shop (STYLE above).
- Profile hero: avatar, name, member-since, a tier badge "Otaku V�ng", reward points "�I?M THU?NG 3.580".
- A row of 4 stat cards (�on h�ng, �ang giao, Wishlist, �i?m thu?ng).
- Two columns: LEFT sidebar tabs (T?ng quan, Th�ng tin c� nh�n, �on h�ng, �?a ch?, Wishlist, �?i m?t kh?u, �ang xu?t).
  RIGHT content for the active tab: e.g. Overview = personal info form + a recent-orders table + a small wishlist of Gunpla/figures.
```

### 11. Gi?i thi?u � `about.html`
```
About-us page for ichiE Shop (STYLE above).
- Hero banner "V? ichiE Shop", subtitle "Thi�n du?ng m� h�nh Gundam, Tokusatsu & figure anime cho d�n suu t?m".
- A row of 4 animated count-up stats (Nam kinh nghi?m, S?n ph?m ch�nh h�ng, Thuong hi?u h?p t�c, Kh�ch h�ng tin tu?ng).
- Mission & Vision cards; a "Gi� tr? c?t l�i" section of 3 value cards (Ch�nh h�ng, �am m�, C?ng d?ng modeler).
- A team section (3�4 member cards). A closing CTA banner "M? r?ng b? suu t?p c?a b?n" with a blue pill button.
```

### 12. Li�n h? � `contact.html`
```
Contact page for ichiE Shop (STYLE above).
- Header "K?t n?i v?i ichiE", subtitle.
- Two columns: LEFT contact info (d?a ch? c?a h�ng, hotline, email, gi? m? c?a) + an embedded Google Map.
  RIGHT a contact form (H? t�n, Email, Ch? d? select [Tu v?n s?n ph?m / Pre-order & P-Bandai / Th�ng tin don h�ng / H?p t�c / Kh�c], N?i dung textarea, blue pill "G?i tin nh?n").
- A trust feature strip below (Ph?n h?i nhanh, H? tr? t?n t�m, B?o m?t).
```

### 13. G�c Trung B�y � `showcase.html`
```
Community showcase gallery for ichiE Shop (STYLE above) � replaces a "setups" page.
- Header "G�c Trung B�y", subtitle "T? trung b�y & diorama c?a c?ng d?ng � b?m di?m s�ng d? xem m� h�nh".
- Filter buttons: "T?t c? / Gundam / Tokusatsu / Figure / Diorama".
- A masonry gallery of photo cards (display shelves & dioramas), each with a category tag and clickable HOTSPOT dots that pop a tooltip showing the model used (e.g. "MG Freedom Gundam") + a "Xem chi ti?t" link.
```

### 14. Trang l?i 404 � `404.html`
```
A friendly 404 not-found page for ichiE Shop (STYLE above).
- Big "404" headline, message "L?c m?t trang n�y r?i!", subtext "Quay l?i v� ti?p t?c san m� h�nh n�o, d?ng ch� otaku!".
- A blue pill "V? trang ch?" button + an outline "Quay l?i" button.
- A row of quick links (M� h�nh & Figure, G�c Trung B�y, Li�n h? h? tr?).
```

---

## C. ADMIN � 9 m�n h�nh (giao di?n qu?n tr?, v?n n?n s�ng xanh/tr?ng)

> Admin d�ng layout: **sidebar tr�i c? d?nh** (brand "ichiE ADMIN" + menu: Dashboard, S?n ph?m, Danh m?c, �on h�ng, T�i kho?n, M� gi?m gi�, Nh� ph�n ph?i, Doanh thu) + **topbar** (search, chu�ng th�ng b�o, avatar admin + dang xu?t). Gi? c�ng style tr?ng/xanh, card bo g�c + b�ng m?m, b?ng s?ch.

### 1. Admin dang nh?p � `admin/login.html`
```
Admin login screen for "ichiE ADMIN" (STYLE above, but a focused centered card on a soft gradient blue/white background).
- A card with a shield badge "Khu v?c qu?n tr?", title "�ang nh?p qu?n tr?", fields (T�i kho?n, M?t kh?u with show/hide), an inline message strip, a blue pill submit button, and a small demo-credentials hint.
```

### 2. B?ng di?u khi?n � `admin/dashboard.html`
```
Admin dashboard for ichiE Shop (admin layout above).
- Page title "Dashboard". A row of 4 KPI stat cards (Doanh thu th�ng, �on h�ng, S?n ph?m, Ngu?i d�ng) each with an icon and an up/down trend pill.
- Two columns: LEFT a "Doanh thu 7 ng�y" bar chart with a range select; RIGHT a "B�n ch?y nh?t" list of products (thumbnail + name "RG RX-78-2 Gundam" + sales count).
- Below: a "�on h�ng m?i nh?t" data table (M� don #ICHIE-, kh�ch h�ng, ng�y, t?ng, status badge).
```

### 3. Qu?n l� s?n ph?m � `admin/products.html`
```
Admin product management for ichiE Shop (admin layout above).
- Header "Qu?n l� s?n ph?m", subtitle "40 s?n ph?m / 4 danh m?c", a blue pill "Th�m s?n ph?m" button.
- A data table with a category filter select; columns: S?n ph?m (thumbnail + name + brand), Danh m?c, Gi� b�n, T?n kho, Tr?ng th�i (badge C�n h�ng / S?p h?t / H?t h�ng), Thao t�c (edit, delete icons). Pagination.
- An "Add/Edit product" modal: image upload + preview, T�n, Brand, Danh m?c select, Grade select (HG/RG/MG/PG), Scale, Series, Gi�, T?n kho, Tr?ng th�i.
```

### 4. Qu?n l� danh m?c � `admin/categories.html`
```
Admin category management for ichiE Shop (admin layout above).
- Header "Qu?n l� danh m?c" + "Th�m danh m?c" button.
- A table: Danh m?c (round icon + name: Gundam/Gunpla, Figure Anime, Tokusatsu, Ph? ki?n & D?ng c?), S? s?n ph?m, Slug (code chip), Tr?ng th�i, Thao t�c.
- An add/edit category modal (T�n, Slug, Icon class, M� t?, Tr?ng th�i).
```

### 5. Qu?n l� don h�ng � `admin/orders.html`
```
Admin order management for ichiE Shop (admin layout above).
- Header "Qu?n l� don h�ng", subtitle "1.284 don / 12 ch? x�c nh?n".
- A data table with a status filter; columns: M� don #ICHIE-, Kh�ch h�ng (+phone), Ng�y d?t, T?ng ti?n, Thanh to�n (COD/MoMo/VNPay badge), �?i tr?ng th�i (inline select). Pagination.
- An order-detail modal (read-only customer info + an editable order-status select).
```

### 6. Qu?n l� t�i kho?n � `admin/users.html`
```
Admin account management for ichiE Shop (admin layout above).
- Header "Qu?n l� t�i kho?n" with a sliding tab switch "Kh�ch h�ng / Nh�n vi�n" and a "Th�m t�i kho?n" button.
- Customers table (Ngu?i d�ng + avatar, Email, S�T, �on h�ng, Tr?ng th�i, Thao t�c) and Staff table (� Ch?c v? �).
- An edit-user modal with avatar upload, role, status, and a staff-only PERMISSION GRID (toggle switches for S?n ph?m/�on h�ng/T�i kho?n/M� gi?m gi�/Danh m?c/Doanh thu/Nh� ph�n ph?i) with presets (Sale/Kho/Marketing).
```

### 7. Qu?n l� m� gi?m gi� � `admin/coupons.html`
```
Admin coupon management for ichiE Shop (admin layout above).
- Header "Qu?n l� m� gi?m gi�".
- Two columns: LEFT a table of active coupons (M� code "ICHIESALE"/"FREESHIP"/"GUNPLA15", Gi?m (% or VND), �� d�ng, H?n, Tr?ng th�i, Thao t�c); RIGHT a "T?o m� m?i" form (code, lo?i gi?m select, gi� tr?, don t?i thi?u, gi?i h?n lu?t, ng�y h?t h?n, tr?ng th�i).
- An edit-coupon modal mirroring the form.
```

### 8. Qu?n l� nh� ph�n ph?i � `admin/suppliers.html`
```
Admin supplier management for ichiE Shop (admin layout above).
- Header "Nh� ph�n ph?i", "Th�m nh� ph�n ph?i" button. A row of 4 KPI stat cards (�ang h?p t�c, SKU dang nh?p, T?ng nh?p qu� n�y, Th?i gian giao h�ng).
- A table: Nh� ph�n ph?i (logo + name "Bandai Spirits" + specialty "Gunpla & S.H.Figuarts"), Li�n h?, Qu?c gia (c? Nh?t ????), SKU, H?p d?ng d?n, Tr?ng th�i, Thao t�c. Suppliers: Bandai Spirits, Good Smile Company, Kotobukiya, Megahouse, Tamiya.
- Add/Edit supplier modal (T�n, Qu?c gia, Email, S�T, SKU, Ng�y h?t h?p d?ng, Tr?ng th�i, Ghi ch�).
```

### 9. Doanh thu / b�o c�o � `admin/revenue.html`
```
Admin revenue analytics for ichiE Shop (admin layout above).
- Page title "Doanh thu", subtitle "Th?ng k� theo th�ng". A row of 4 KPI stat cards (Doanh thu th�ng n�y, �on ho�n th�nh, Gi� tr? TB/don, Kh�ch m?i).
- A "Bi?u d? doanh thu 12 th�ng" bar chart with month & year filter selects.
- A detail table: Th�ng, Doanh thu, �on h�ng, Trung b�nh/don, So th�ng tru?c (a +/- % badge).
```

---

## D. M?o cho k?t qu? Stitch d?p
- V? **Trang ch? tru?c** ? kho� du?c style, c�c m�n sau b?o Stitch "same style as homepage".
- N?u m�n ra l?ch t�ng: d�n l?i 3 d�ng m�u + "rounded Nunito font, pill buttons, soft-shadow cards".
- Xu?t t?ng m�n ? luu ?nh v�o `E:\ichiE_Shop\assets\images\mockups\` d? m�nh b�m theo khi code.
- Stitch cho xu?t code/Figma � nhung m�nh **ch? c?n ?nh mockup** l� d? d? vi?t HTML/CSS/JS chu?n theo design system.
