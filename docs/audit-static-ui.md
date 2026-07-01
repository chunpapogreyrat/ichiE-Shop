# Audit Static UI — ichiE Shop (13 trang user)

> Ngày audit: 2026-07-01
> Chuẩn so sánh: `index.html` (layout shell hoàn chỉnh)
> Phạm vi: Chỉ kiểm tra layout chung (announce bar, brand-bar, nav-rail, footer, cart drawer, head, active menu, href="#", responsive).
> **Chưa có thay đổi code nào được thực hiện.** File này chỉ ghi nhận hiện trạng.

---

## Bảng audit tổng quan

| File | UTF-8 | href="#" | Layout lệch | Responsive lỗi | Ghi chú |
|------|-------|---------|-------------|----------------|---------|
| index.html | ✅ | ✅ Không có | ✅ Chuẩn (baseline) | Chưa test | Body class: `home-page`. Active: Home link |
| products.html | ✅ | ✅ Không có | ✅ Giống index | Chưa test | Body class: _(không có)_. Active: New Toy summary. Main class: `main products-page` |
| detail.html | ✅ | ✅ Không có | ✅ Giống index | Chưa test | Body class: _(không có)_. Active: New Toy summary. Main class: `main` |
| cart.html | ✅ | ✅ Không có | ✅ Giống index | Chưa test | Body class: _(không có)_. Active: **KHÔNG CÓ** (đúng theo spec). Main class: `main cart-page` |
| checkout.html | ✅ | ✅ Không có | ✅ Giống index | Chưa test | Body class: _(không có)_. Active: **KHÔNG CÓ** (đúng theo spec). Main class: `main checkout-page` |
| order-success.html | ✅ | ✅ Không có | ✅ Giống index | Chưa test | Body class: _(không có)_. Active: **KHÔNG CÓ** (đúng theo spec). Main class: `main order-success-page` |
| order-history.html | ✅ | ✅ Không có | ✅ Giống index | Chưa test | Body class: _(không có)_. Active: **KHÔNG CÓ** — ⚠️ cần thêm mục Khách hàng. Main class: `main account-page order-history-page` |
| order-detail.html | ✅ | ✅ Không có | ✅ Giống index | Chưa test | Body class: _(không có)_. Active: **KHÔNG CÓ** — ⚠️ cần thêm mục Khách hàng. Main class: `main account-page order-detail-page` |
| profile.html | ✅ | ✅ Không có | ✅ Giống index | Chưa test | Body class: _(không có)_. Active: **KHÔNG CÓ** — ⚠️ cần thêm mục Khách hàng. Main class: `main account-page account-profile-page` |
| about.html | ✅ | ⚠️ **11 cái** | ✅ Giống index | Chưa test | Body class: _(không có)_. Active: ✅ About link. 9 social href="#" + 2 mailto:# trong team cards |
| contact.html | ✅ | ⚠️ **2 cái** | ✅ Giống index | Chưa test | Body class: _(không có)_. Active: ✅ Contact link. Messenger + Store map href="#" |
| showcase.html | ✅ | ✅ Không có | ✅ Giống index | Chưa test | Body class: `showcase-body`. Active: ✅ Showcase link. Extra CSS: page-polish.css |
| 404.html | ✅ | ✅ Không có | ❌ **KHÁC NHIỀU** | Chưa test | Body class: `error-body`. Active: **KHÔNG CÓ** (đúng). Layout khác biệt lớn (xem chi tiết bên dưới) |

---

## Chi tiết layout shell so với index.html

### Các component layout chung

| Component | index.html (chuẩn) |
|-----------|-------------------|
| Announce bar | `.announce-bar` với marquee 5 item |
| Brand-bar | `.brand-bar` sticky: burger + logo + 5 brand-links + search-wrap + cart button |
| Rail backdrop | `#railBackdrop` |
| Layout wrapper | `div.layout.container` → `aside.nav-rail` + `main.main` |
| Nav-rail | Brand section + Home link + rail-tree (New Toy > Gunpla/Tokusatsu/Figure/Model Kit) + About/Contact/Showcase links + BEST SELLER + rail-profile |
| Footer | `.site-footer` 4 cột (logo+desc+socials, Về chúng tôi, Chính sách, Đăng ký nhận tin) |
| Cart drawer | `.cart-drawer` đầy đủ |
| Scripts | products.js, aos.js, main.js, enhance.js |
| CSS | tokens.css, base.css, components.css |

### So sánh từng trang

| Trang | Announce | Brand-bar | Nav-rail | Footer | Cart drawer | Kết luận |
|-------|---------|-----------|---------|--------|-------------|---------|
| products.html | ✅ giống | ✅ giống | ✅ giống | ✅ giống | ✅ giống | **Đồng bộ** |
| detail.html | ✅ giống | ✅ giống | ✅ giống | ✅ giống | ✅ giống | **Đồng bộ** |
| cart.html | ✅ giống | ✅ giống | ✅ giống | ✅ giống | ✅ giống | **Đồng bộ** |
| checkout.html | ✅ giống | ✅ giống | ✅ giống | ✅ giống | ✅ giống | **Đồng bộ** |
| order-success.html | ✅ giống | ✅ giống | ✅ giống | ✅ giống | ✅ giống | **Đồng bộ** |
| order-history.html | ✅ giống | ✅ giống | ✅ giống | ✅ giống | ✅ giống | **Đồng bộ** |
| order-detail.html | ✅ giống | ✅ giống | ✅ giống | ✅ giống | ✅ giống | **Đồng bộ** |
| profile.html | ✅ giống | ✅ giống | ✅ giống | ✅ giống | ✅ giống | **Đồng bộ** |
| about.html | ✅ giống | ✅ giống | ✅ giống | ✅ giống | ✅ giống | **Đồng bộ** |
| contact.html | ✅ giống | ✅ giống | ✅ giống | ✅ giống | ✅ giống | **Đồng bộ** |
| showcase.html | ✅ giống | ✅ giống | ✅ giống | ✅ giống | ✅ giống | **Đồng bộ** (extra: page-polish.css) |
| 404.html | ❌ THIẾU | ❌ KHÁC | ⚠️ +class | ❌ THIẾU | ✅ minor | **Cần sửa** |

---

## Chi tiết 404.html — Các điểm khác biệt

| Aspect | index.html (chuẩn) | 404.html (hiện tại) |
|--------|-------------------|-------------------|
| Announce bar | ✅ Có | ❌ **Không có** |
| Brand-bar | 5 brand links, có search-wrap | 7 brand links, **không có search-wrap**, thêm user icon, extra class `error-brand-bar`, logo có 2 element (ảnh + text) |
| Layout wrapper | `div.layout.container` | `div.layout.error-shell` (không có `.container`) |
| Nav-rail | `aside.nav-rail` | `aside.nav-rail.error-rail` (extra class) |
| Footer | ✅ 4 cột | ❌ **Không có footer** |
| Cart drawer | `0 đ` (có space) | `0đ` (không space) |
| Body class | `home-page` | `error-body` |
| Extra CSS | — | page-polish.css |

---

## Chi tiết href="#" — Vị trí cụ thể

### about.html (11 href="#")
- Dòng ~240-244: Team card 1 — Facebook, LinkedIn, GitHub social links → `href="#"`
- Dòng ~257-261: Team card 2 — Facebook, Discord, Instagram social links → `href="#"`
- 2 link `mailto:#` trong team cards
- **Vị trí**: Nội dung trang (team section), KHÔNG phải navigation chính

### contact.html (2 href="#")
- Dòng ~214: Messenger link → `href="#"`
- Dòng ~215: Store/Map link → `href="#"`
- **Vị trí**: Sidebar thông tin liên hệ, KHÔNG phải navigation chính

---

## is-active — Trạng thái hiện tại

| Trang | is-active hiện tại | Cần sửa? |
|-------|-------------------|----------|
| index.html | Home link (`rail-link is-active`) | ✅ Đúng |
| products.html | New Toy (`rail-tree__root-sum is-active`) | ✅ Đúng |
| detail.html | New Toy (`rail-tree__root-sum is-active`) | ✅ Đúng |
| about.html | About (`rail-link is-active`) | ✅ Đúng |
| contact.html | Contact (`rail-link is-active`) | ✅ Đúng |
| showcase.html | Showcase (`rail-link is-active`) | ✅ Đúng |
| cart.html | Không active | ✅ Đúng (không có mục phù hợp) |
| checkout.html | Không active | ✅ Đúng |
| order-success.html | Không active | ✅ Đúng |
| profile.html | Không active | ⚠️ Cần thêm mục Khách hàng → active Hồ sơ |
| order-history.html | Không active | ⚠️ Cần thêm mục Khách hàng → active Đơn hàng |
| order-detail.html | Không active | ⚠️ Cần thêm mục Khách hàng → active Đơn hàng |
| 404.html | Không active | ✅ Đúng |

---

## Body class — Trạng thái hiện tại

| Trang | Body class |
|-------|-----------|
| index.html | `home-page` |
| showcase.html | `showcase-body` |
| 404.html | `error-body` |
| 10 trang còn lại | _(không có)_ |

---

## Responsive — Chưa test

Cần test 3 breakpoint sau khi sửa layout:
- 375px (mobile)
- 768px (tablet)
- 1366px (desktop)

---

## Kết luận

**Layout shell (announce bar, brand-bar, nav-rail, footer, cart drawer) đã đồng bộ 12/13 trang.**

Công việc Module 1 cần làm:
1. Thêm nhóm menu "KHÁCH HÀNG" vào nav-rail → active đúng cho profile/order-history/order-detail
2. Standardize 404.html (cần confirm từ chủ dự án)
3. Fix href="#" trong about.html và contact.html (nội dung trang, không phải nav chính)
4. Test responsive 3 breakpoint
5. Cân nhắc thêm body class nhất quán (optional)
