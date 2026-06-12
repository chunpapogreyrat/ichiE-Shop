# K? HO?CH THI?T K? & X�Y D?NG � **ichiE Shop**
> Website b�n **m� h�nh Gundam � d? choi Tokusatsu � figure anime**
> C�ch ti?p c?n: **vi?t m?i t? d?u** (d�ng site YUKI Gaming Store l�m tham kh?o v? c?u tr�c trang/section, KH�NG t�i s? d?ng code cu).
> V? tr� build: **`E:\ichiE_Shop`** (thu m?c d? �n d?c l?p; b?n YUKI tham kh?o v?n n?m ? `nhom10/`).

---

## 0. T?ng quan

| H?ng m?c | N?i dung |
|---|---|
| T�n d? �n | **ichiE Shop** |
| Linh v?c | M� h�nh Gundam (Gunpla), d? Tokusatsu, figure anime |
| Kh�ch h�ng m?c ti�u | Fan toku/anime, d�n choi m� h�nh & suu t?m (mua theo series/nh�n v?t) |
| Ph?m vi | **23 trang HTML**: 14 frontend + 9 admin |
| Giai do?n 1 (k? ho?ch n�y) | **Frontend tinh** (HTML/CSS/JS) theo design direction m?i |
| Giai do?n 2 (sau) | Port sang **ASP.NET Core MVC (.NET 10) + EF Core + SQL Server** t?i `E:\MyAdmin` |
| Ng�n ng? UI | Ti?ng Vi?t; **t�n s?n ph?m/series gi? nguy�n g?c** (Anh/Nh?t); gi� VND |

> ?? Luu �: k? ho?ch n�y t?p trung **frontend tinh** (d�ng d?ng 23 trang tham kh?o). Ph?n backend .NET l� m?t pha ri�ng ph�a sau � n?u mu?n l�m th?ng .NET MVC ngay t? d?u, b�o m�nh di?u ch?nh k? ho?ch.

---

## 1. �?nh hu?ng thi?t k? (d� ch?t)

| Y?u t? | Quy?t d?nh |
|---|---|
| ?? T�nh c�ch | **��ng tin nhung th�n thi?n** � b? c?c chuy�n nghi?p, c?m gi�c m?m m?i g?n gui |
| ?? M�u | N?n **tr?ng + xanh**; nh?n **d? (sale)** + **v�ng (badge)** |
| ?? Font | **Nunito** (bo tr�n, th�n thi?n) cho c? ti�u d? & n?i dung |
| ?? Card | Bo g�c + **b�ng d? nh?**, ?nh th?t n?n tr?ng, hover n�ng nh? |
| ?? N�t/CTA | **Pill xanh**, hover s�ng; n�t ph? outline. �?/v�ng ch? d�nh cho badge/gi� |
| ?? M?t d? | **Tho�ng** � 3 s?n ph?m/h�ng (desktop), ?nh to, nhi?u kho?ng tr?ng |
| ?? �i?u hu?ng | **Brand bar** (d?i icon thuong hi?u) tr�n c�ng + **nav rail d?c** (Trang ch?/H�ng m?i/Khuy?n m�i/Pre-order + Best Seller) ? M?I trang � trang danh m?c d�ng **filter bar ngang** |
| ??? H�nh ?nh | ?nh th?t n?n tr?ng; banner d? ho? ? hero |
| ??? Ni?m tin | Trust bar: ch�nh h�ng � d?i tr?/b?o h�nh � freeship � d�nh gi� th?t |
| ?? Responsive | Desktop-first (3 ? 2 ? 1 c?t), v?n t?t tr�n mobile |

---

## 2. H? th?ng thi?t k? (Design System) � n?n t?ng code

### 2.1 Design tokens (`assets/css/tokens.css` ? `:root`)
```css
:root{
  /* M�u n?n & b? m?t */
  --c-bg:#F5F8FC; --c-surface:#FFFFFF; --c-surface-2:#EEF3F9;
  /* Xanh thuong hi?u */
  --c-blue:#378ADD; --c-blue-dark:#185FA5; --c-blue-pale:#E6F1FB;
  /* Nh?n */
  --c-red:#E24B4A; --c-red-dark:#A32D2D; --c-red-pale:#FCEBEB;
  --c-amber:#EF9F27; --c-amber-light:#FAC775; --c-amber-pale:#FAEEDA;
  /* Ch? */
  --c-text:#1F2733; --c-text-muted:#5F6B7A; --c-text-faint:#9AA5B1;
  --c-border:#E3E9F0;
  /* Bo g�c */
  --radius-sm:10px; --radius:16px; --radius-lg:20px; --radius-pill:999px;
  /* B�ng d? (m?m) */
  --shadow-sm:0 1px 3px rgba(20,40,80,.06);
  --shadow:0 4px 16px rgba(20,40,80,.08);
  --shadow-lg:0 8px 28px rgba(20,40,80,.12);
  /* Font & spacing */
  --font:'Nunito',system-ui,sans-serif;
  --container:1280px; --gap:24px;
}
```

### 2.2 Typography (Nunito 400/600/700/800)
H1 32px/800 � H2 24px/700 � H3 20px/700 � body 16px/400 � small 13-14px. line-height 1.6.

### 2.3 Thu vi?n component d�ng l?i (x�y 1 l?n, d�ng m?i trang)
- **Layout chung**: announcement bar, **brand bar** (logo + d?i icon thuong hi?u + search/wishlist/cart/user), **nav rail d?c** (primary nav + Best Seller), **footer** (4 c?t), trust bar
- **S?n ph?m**: `product-card` (badge � ?nh � quick-add � brand � t�n � th�ng s? � gi�/gi� cu � sao), `deal-card` (flash sale), `top-card` (b�n ch?y mini)
- **Tuong t�c**: cart drawer (slide-in), search overlay, modal x�c nh?n, hero slider, owl/related carousel, countdown
- **Form**: input + icon, select, textarea, star-picker, password toggle, social-login button
- **Danh m?c**: breadcrumb, filter sidebar (category + grade + scale + gi�), toolbar sort, pagination, empty-state
- **�on h�ng**: order status step-tracker (4 bu?c), status badge, order-card
- **Admin**: sidebar, topbar, stat-card (KPI), data-table, admin-modal, image-upload, bar-chart, tab-switch, permission grid

### 2.4 Quy u?c
- �?t t�n **BEM-lite**: `block__element--modifier` (vd `.product-card__price--sale`)
- CSS t�ch file theo vai tr�; **kh�ng hardcode m�u**, lu�n d�ng token
- **D? li?u s?n ph?m t�ch ri�ng** (`assets/js/data/products.js`) v� render card b?ng JS ? tr�nh l?p HTML, d? l?c/sort/s?a

---

## 3. Ki?n tr�c thu m?c (m?i)
```
ichie-shop/
+-- index.html  products.html  detail.html  cart.html  checkout.html
+-- order-success.html  order-history.html  order-detail.html
+-- login.html  profile.html  about.html  contact.html  showcase.html  404.html
+-- admin/
�   +-- login.html  dashboard.html  products.html  categories.html  orders.html
�   +-- users.html  coupons.html  suppliers.html  revenue.html
�   +-- guard.js
+-- assets/
�   +-- css/  tokens.css  base.css  components.css  pages.css  admin.css
�   +-- js/   main.js  admin.js
�   �         modules/  navbar.js slider.js cart.js search.js shop-filter.js
�   �                   countdown.js detail.js checkout.js auth.js
�   �         data/     products.js  categories.js  orders.js
�   +-- images/ logo/  products/{gundam,figure,tokusatsu,accessory}/
�   �           banners/ brands/ avatars/ showcase/
�   +-- fonts/ (ho?c d�ng Google Fonts CDN)
```
> `setups.html` (G�c game th?) ? d?i th�nh **`showcase.html` (G�c Trung B�y)**.

---

## 4. Tech stack
- **HTML5 + CSS3 thu?n** (design system t? x�y) + **JS vanilla** chia module
- **Bootstrap 5 (ch? lu?i)** ho?c CSS Grid t? vi?t cho layout responsive
- **Nunito** (Google Fonts), **Font Awesome / Tabler** (icon)
- Slider: t? vi?t ho?c thu vi?n nh? (Swiper). Kh�ng d�ng jQuery n?u kh�ng c?n
- D? li?u demo: file JS/JSON; render d?ng � s?n s�ng thay b?ng API .NET ? pha sau

---

## 5. So d? trang (23 trang)

**Frontend (14):** index � products � detail � cart � checkout � order-success � order-history � order-detail � login � profile � about � contact � **showcase** � 404
**Admin (9):** login � dashboard � products � categories � orders � users � coupons � suppliers � revenue

---

## 6. �?c t? t?ng trang (sections + n?i dung ichiE)

### Frontend
1. **index.html** � Announcement bar � **brand bar** (icon thuong hi?u) � **nav rail d?c** (Trang ch?/H�ng m?i/Khuy?n m�i/Pre-order + Best Seller) � n?i dung: hero slider � **Mua theo series** (v�ng tr�n ?nh) � **Sale trong ng�y** (countdown + carousel) � **featured grid** (Gunpla/figure) � partners (Bandai/Good Smile/Kotobukiya�) � footer � trust bar.
2. **products.html** � Breadcrumb � header "B? Suu T?p M� H�nh" � (nav rail d?c nhu m?i trang) � **filter bar ngang**: Danh m?c (Gundam/Figure/Tokusatsu/Ph? ki?n) + **Grade (HG/RG/MG/PG/SD)** + **Scale (1/144,1/100,1/60,1/7,1/8)** + kho?ng gi� + sort � grid 3 c?t � empty-state.
3. **detail.html** � Gallery (?nh + thumbnail) � info (brand, t�n g?c, sao, gi�/gi� cu, t?n kho) � **chip th�ng s?: grade/scale/series/s? m?nh** � variant "Phi�n b?n" (Standard/Ver.Ka/Clear) � qty + Th�m gi? + Mua ngay � policy (ch�nh h�ng/d?i tr?/ship) � reviews + form � related c�ng series.
4. **cart.html** � Danh s�ch item (?nh, brand, t�n, meta grade/scale, gi�, qty, xo�) � t�m t?t don (t?m t�nh, uu d�i, t?ng, ghi ch�, coupon **ICHIESALE**) � thanh free-ship progress � CTA thanh to�n.
5. **checkout.html** � Step indicator (3 bu?c) � form giao h�ng (t�n/S�T/email/t?nh/qu?n/d?a ch?/ghi ch�) � v?n chuy?n (thu?ng/nhanh) � **thanh to�n: COD / MoMo / chuy?n kho?n / VNPay** � t�m t?t don � order-success overlay.
6. **order-success.html** � Check l?n � m� **#ICHIE-** � th? t�m t?t � **step tracker 4 bu?c** � CTA ti?p t?c/theo d�i � modal ch�c m?ng (slogan otaku/Gundam, thay "TenZ").
7. **order-history.html** � Tabs tr?ng th�i (T?t c?/Ch? x�c nh?n/�ang giao/�� giao/�� hu? **+ Pre-order**) � danh s�ch order-card � pagination.
8. **order-detail.html** � Header + status badge � step tracker � c?t tr�i: SP trong don (meta grade/scale) + th�ng tin giao h�ng � c?t ph?i: t�m t?t thanh to�n + phuong th?c + hu? don (modal).
9. **login.html** � Card double-slider **�ang nh?p / �ang k� / Qu�n MK** � social login (Google/FB) � gi?ng **Otaku/Modeler** � modal "Builder's Pick".
10. **profile.html** � Hero user (rank "Otaku V�ng", di?m thu?ng) � 4 stat card � sidebar tabs: T?ng quan / Th�ng tin / �on h�ng / �?a ch? / **Wishlist** / �?i m?t kh?u.
11. **about.html** � Hero � 4 s? li?u count-up � s? m?nh/t?m nh�n � gi� tr? c?t l�i � team � CTA � n?i dung **dam m� m� h�nh & c?ng d?ng modeler/otaku**.
12. **contact.html** � Th�ng tin c?a h�ng + map � form li�n h? (ch? d?: tu v?n l?p r�p, **Pre-order/P-Bandai**, don h�ng, h?p t�c) � trust strip.
13. **showcase.html** *(thay setups)* � **G�c Trung B�y**: gallery masonry + **hotspot**; filter: Gundam/Tokusatsu/Figure/Diorama; hotspot tr? t?i m� h�nh (link detail).
14. **404.html** � Glitch 404 � n�t Trang ch?/Quay l?i � quick links � gi?ng hobby vui.

### Admin
1. **admin/login.html** � Card dang nh?p admin ri�ng � key `ichie_admin` � demo creds.
2. **admin/dashboard.html** � Sidebar + topbar � 4 KPI � bi?u d? doanh thu 7 ng�y � best-seller (m� h�nh) � don m?i.
3. **admin/products.html** � B?ng SP + filter danh m?c � modal Th�m/S?a (?nh, t�n, brand, danh m?c, gi�, t?n, tr?ng th�i) � **th�m field Grade/Scale/Series**.
4. **admin/categories.html** � B?ng danh m?c (Gundam/Figure/Tokusatsu/Ph? ki?n + icon + slug) � modal.
5. **admin/orders.html** � B?ng don + filter tr?ng th�i + d?i tr?ng th�i inline � modal chi ti?t � m� **#ICHIE-** � COD/MoMo/VNPay.
6. **admin/users.html** � Tab Kh�ch h�ng / Nh�n vi�n � modal s?a/th�m + **permission grid** � email @ichie.vn.
7. **admin/coupons.html** � B?ng coupon + form t?o � m� **ICHIESALE / FREESHIP / GUNPLA15**.
8. **admin/suppliers.html** � 4 KPI + b?ng NPP � **Bandai Spirits / Good Smile / Kotobukiya / Megahouse / Tamiya** (c? Nh?t) � modal.
9. **admin/revenue.html** � 4 KPI � bi?u d? 12 th�ng + filter � b?ng chi ti?t � **sidebar d? 8 m?c** (b?n cu thi?u link Nh� ph�n ph?i).

---

## 7. M� h�nh d? li?u (cho data demo & .NET sau n�y)
- **Product**: id, name (g?c), slug, brandId, categoryId, seriesId, grade, scale, material, price, salePrice, images[], stock, status (InStock/PreOrder/OutOfStock), expectedDate, rating, reviewCount
- **Category, Brand, Series**: id, name, slug, icon, description
- **Order / OrderItem**: code (#ICHIE-), userId, items[], subtotal, shipping, discount, total, status, payment, address, createdAt
- **Review, Wishlist, User, Role, Coupon, Supplier**

---

## 8. T�nh nang & nghi?p v?
| Nh�m | T�nh nang | Pha tinh | C?n backend |
|---|---|---|---|
| Mua h�ng | Gi? h�ng, th�m/xo�/s?a SL, coupon | ? (localStorage) | Luu don th?t |
| Pre-order | Badge + d?t c?c theo d?t | ? UI | Logic d?t c?c |
| L?c/t�m | Filter danh m?c/grade/scale/gi�, sort, search | ? (data-*) | � |
| T�i kho?n | �ang nh?p/k�, Google/FB, wishlist, th�ng b�o h�ng v? | ? UI gi? | Auth th?t |
| ��nh gi� | Sao + b�nh lu?n | ? UI | Luu review |
| Admin | CRUD SP/danh m?c/don/user/coupon/NPP, dashboard, ph�n quy?n | ? UI | DB + API |

---

## 9. L? tr�nh x�y d?ng (roadmap)

| Pha | N?i dung | DoD (ho�n th�nh khi) |
|---|---|---|
| **P0 � N?n t?ng** | tokens.css + base + components; layout chung (navbar/footer/trust bar); data demo; **index.html** | Trang ch? ch?y d�ng theme m?i, responsive 3?1 c?t, duy?t OK |
| **P1 � Catalog** | products � detail | L?c/sort/search ch?y; trang chi ti?t d?y d? |
| **P2 � Mua h�ng** | cart � checkout � order-success | Lu?ng gi? ? thanh to�n ? th�nh c�ng th�ng su?t |
| **P3 � T�i kho?n/don** | login � profile � order-history � order-detail | Auth UI + qu?n l� don ph�a kh�ch |
| **P4 � N?i dung** | about � contact � showcase � 404 | 4 trang ph? ho�n thi?n |
| **P5 � Admin** | 9 trang admin | CRUD UI + dashboard + ph�n quy?n |
| **P6 � (sau) Backend** | Port ASP.NET Core MVC + EF Core + SQL Server | DB + API + admin th?t |

> Theo th�i quen nh�m: **commit + push sau m?i pha**.

---

## 10. G?i � ph�n c�ng (nh�m 10)
- **B?n A** � Design system (P0) + Catalog (P1)
- **B?n B** � Mua h�ng (P2) + T�i kho?n/don (P3)
- **B?n C** � N?i dung (P4) + n?a Admin (P5)
- **B?n D** � n?a Admin (P5) + data/JS modules + ki?m th?
> (�i?u ch?nh theo s? th�nh vi�n th?t.)

---

## 11. Quy u?c & ghi ch�
- Responsive breakpoints: =1200 (3 c?t) � 768�1199 (2 c?t) � <768 (1 c?t)
- Accessibility: alt cho ?nh, aria-label n�t icon, contrast d?t chu?n tr�n n?n tr?ng
- T�n file ?nh s?n ph?m: `products/{lo?i}/{slug}/1.webp`
- Git: nh�nh `main`, commit message ti?ng Vi?t r� r�ng, push sau m?i pha
