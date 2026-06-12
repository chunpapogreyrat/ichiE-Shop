/* ichiE Shop — main.js: render dữ liệu + tương tác (vanilla, không jQuery) */
(function () {
  'use strict';
  const D = window.ICHIE || {};
  const $ = (s, ctx = document) => ctx.querySelector(s);
  const $$ = (s, ctx = document) => Array.from(ctx.querySelectorAll(s));
  const vnd = (n) => (n || 0).toLocaleString('vi-VN') + ' đ';
  const stars = () => '<i class="fa-solid fa-star"></i>'.repeat(5);

  /* ---------- Render: Best Seller ---------- */
  function renderBestSellers() {
    const box = $('#bestSeller'); if (!box || !D.bestSellers) return;
    box.innerHTML = D.bestSellers.map((p) => `
      <a class="bs-item" href="detail.html">
        <img class="bs-item__img" src="${p.img}" alt="${p.name}">
        <div>
          <div class="bs-item__name">${p.name}</div>
          <div class="bs-item__price">${vnd(p.price)}</div>
        </div>
      </a>`).join('');
  }

  /* ---------- Render: Series circles ---------- */
  function renderSeries() {
    const box = $('#seriesRow'); if (!box || !D.series) return;
    box.innerHTML = D.series.map((s) => `
      <a class="series-item" href="products.html">
        <span class="series-item__circle"><i class="fa-solid ${s.icon}"></i></span>
        <span class="series-item__label">${s.label}</span>
      </a>`).join('');
  }

  /* ---------- Render: Deals ---------- */
  function renderDeals() {
    const box = $('#dealGrid'); if (!box || !D.deals) return;
    box.innerHTML = D.deals.map((p) => `
      <article class="card">
        <div class="card__media">
          <span class="card__badge badge badge--sale">-${p.off}%</span>
          <img src="${p.img}" alt="${p.name}">
        </div>
        <div class="card__body">
          <span class="card__brand">${p.brand}</span>
          <h3 class="card__name">${p.name}</h3>
          <div class="card__rating"><i class="fa-solid fa-star"></i> <span>${p.rating}</span></div>
          <div class="card__price-row">
            <div class="card__prices">
              <span class="card__old">${vnd(p.old)}</span>
              <span class="card__price">${vnd(p.price)}</span>
            </div>
            <button class="card__add card__add--circle js-add" aria-label="Thêm vào giỏ"><i class="fa-solid fa-cart-plus"></i></button>
          </div>
        </div>
      </article>`).join('');
  }

  /* ---------- Render: New & Pre-order ---------- */
  function badgeFor(p) {
    if (p.tag === 'preorder') return '<span class="card__badge badge badge--preorder">Pre-order</span>';
    if (p.sale) return `<span class="card__badge badge badge--sale">-${p.sale}%</span>`;
    if (p.tag === 'new') return '<span class="card__badge badge badge--new">Mới</span>';
    return '';
  }
  function renderNew(filter = 'all') {
    const box = $('#newGrid'); if (!box || !D.newArrivals) return;
    const items = D.newArrivals.filter((p) => filter === 'all' || p.group === filter);
    box.innerHTML = items.map((p) => `
      <article class="card">
        <div class="card__media">
          ${badgeFor(p)}
          <button class="card__wish js-wish" aria-label="Yêu thích"><i class="fa-regular fa-heart"></i></button>
          <img src="${p.img}" alt="${p.name}">
        </div>
        <div class="card__body">
          <span class="card__brand">${p.brand}</span>
          <h3 class="card__name">${p.name}</h3>
          <p class="card__spec">${p.spec}</p>
          <div class="card__rating">${stars()} <span>(${p.reviews} đánh giá)</span></div>
          <div class="card__price-row">
            <span class="card__price">${vnd(p.price)}</span>
            <button class="btn btn--primary btn--sm js-add"><i class="fa-solid fa-cart-plus"></i> Thêm</button>
          </div>
        </div>
      </article>`).join('');
  }

  /* ---------- Countdown ---------- */
  function initCountdown() {
    const el = $('#countdown'); if (!el) return;
    let left = 2 * 3600 + 14 * 60 + 55;
    const pad = (n) => String(n).padStart(2, '0');
    const tick = () => {
      if (left < 0) left = 0;
      const h = Math.floor(left / 3600), m = Math.floor((left % 3600) / 60), s = left % 60;
      el.innerHTML = `<span>${pad(h)}</span>:<span>${pad(m)}</span>:<span>${pad(s)}</span>`;
      if (left > 0) left--;
    };
    tick(); setInterval(tick, 1000);
  }

  /* ========================================================= CART ========= */
  const FREESHIP = 1000000;
  let cart = [];

  function seedCart() {
    const src = (D.deals || []).slice(0, 2);
    cart = src.map((p) => ({ name: p.name, price: p.price, img: p.img, variant: p.brand || 'Standard', qty: 1 }));
  }

  function cartCount() { return cart.reduce((s, i) => s + i.qty, 0); }
  function cartTotal() { return cart.reduce((s, i) => s + i.price * i.qty, 0); }

  function renderCart() {
    const wrap = $('#cartItems'); if (!wrap) return;
    if (!cart.length) {
      wrap.innerHTML = '<div class="cart-empty"><i class="fa-solid fa-cart-shopping"></i>Giỏ hàng đang trống</div>';
    } else {
      wrap.innerHTML = cart.map((it, idx) => `
        <div class="cart-line" data-idx="${idx}">
          <img class="cart-line__img" src="${it.img}" alt="${it.name}">
          <div class="cart-line__info">
            <div class="cart-line__name">${it.name}</div>
            <div class="cart-line__variant">${it.variant}</div>
            <div class="cart-line__price">${vnd(it.price)}</div>
            <div class="cart-line__qty">
              <button class="js-dec" aria-label="Giảm">−</button>
              <span>${it.qty}</span>
              <button class="js-inc" aria-label="Tăng">+</button>
            </div>
          </div>
          <button class="cart-line__rm js-rm" aria-label="Xoá"><i class="fa-solid fa-trash-can"></i></button>
        </div>`).join('');
    }
    const total = cartTotal(), count = cartCount();
    const badge = $('#cartBadge'); if (badge) badge.textContent = count;
    const cnt = $('#cartCount'); if (cnt) cnt.textContent = count;
    const tot = $('#cartTotal'); if (tot) tot.textContent = vnd(total);
    const msg = $('#cartShipMsg'), bar = $('#cartProgress');
    if (msg && bar) {
      if (total >= FREESHIP) {
        msg.innerHTML = '<i class="fa-solid fa-truck-fast"></i> Bạn được giao hàng miễn phí!';
        bar.style.width = '100%';
      } else {
        msg.innerHTML = `<i class="fa-solid fa-truck-fast"></i> Mua thêm ${vnd(FREESHIP - total)} để được freeship`;
        bar.style.width = Math.round((total / FREESHIP) * 100) + '%';
      }
    }
  }

  function addToCart(item) {
    const found = cart.find((i) => i.name === item.name && i.variant === item.variant);
    if (found) found.qty += 1; else cart.push(Object.assign({ qty: 1 }, item));
    renderCart();
  }

  function openCart() { $('#cartDrawer')?.classList.add('is-open'); $('#cartBackdrop')?.classList.add('is-open'); }
  function closeCart() { $('#cartDrawer')?.classList.remove('is-open'); $('#cartBackdrop')?.classList.remove('is-open'); }

  function initCart() {
    seedCart(); renderCart();
    $('#openCart')?.addEventListener('click', openCart);
    $('#cartClose')?.addEventListener('click', closeCart);
    $('#cartBackdrop')?.addEventListener('click', closeCart);
    document.addEventListener('keydown', (e) => { if (e.key === 'Escape') closeCart(); });

    // Add-to-cart từ card (đọc dữ liệu ngay trên card)
    document.addEventListener('click', (e) => {
      const btn = e.target.closest('.js-add'); if (!btn) return;
      const card = btn.closest('.card'); if (!card) return;
      const name = (card.querySelector('.card__name')?.textContent || '').trim();
      const price = parseInt((card.querySelector('.card__price')?.textContent || '0').replace(/[^\d]/g, ''), 10) || 0;
      const img = card.querySelector('img')?.getAttribute('src');
      const variant = (card.querySelector('.card__brand')?.textContent || 'Standard').trim();
      addToCart({ name, price, img, variant });
      openCart();
    });

    // Tăng/giảm/xoá trong drawer
    $('#cartItems')?.addEventListener('click', (e) => {
      const line = e.target.closest('.cart-line'); if (!line) return;
      const idx = +line.dataset.idx;
      if (e.target.closest('.js-inc')) cart[idx].qty += 1;
      else if (e.target.closest('.js-dec')) { cart[idx].qty -= 1; if (cart[idx].qty <= 0) cart.splice(idx, 1); }
      else if (e.target.closest('.js-rm')) cart.splice(idx, 1);
      else return;
      renderCart();
    });
  }

  /* ---------- Wishlist toggle ---------- */
  function initWishlist() {
    document.addEventListener('click', (e) => {
      const btn = e.target.closest('.js-wish'); if (!btn) return;
      btn.classList.toggle('is-active');
      const ic = btn.querySelector('i');
      if (ic) ic.className = btn.classList.contains('is-active') ? 'fa-solid fa-heart' : 'fa-regular fa-heart';
    });
  }

  /* ---------- Tabs ---------- */
  function initTabs() {
    $$('.js-tab').forEach((t) => t.addEventListener('click', () => {
      $$('.js-tab').forEach((x) => x.classList.remove('is-active'));
      t.classList.add('is-active');
      renderNew(t.dataset.filter);
    }));
  }

  /* ---------- Mobile nav rail ---------- */
  function initRail() {
    const rail = $('#navRail'), bd = $('#railBackdrop'), open = $('#railToggle');
    if (!rail) return;
    const toggle = (state) => { rail.classList.toggle('is-open', state); if (bd) bd.classList.toggle('is-open', state); };
    if (open) open.addEventListener('click', () => toggle(true));
    if (bd) bd.addEventListener('click', () => toggle(false));
  }

  /* ---------- Profile drop-up ---------- */
  function initProfile() {
    const wrap = $('#railProfile'), btn = $('#profileBtn'); if (!wrap || !btn) return;
    btn.addEventListener('click', (e) => {
      e.stopPropagation();
      const open = wrap.classList.toggle('is-open');
      btn.setAttribute('aria-expanded', open ? 'true' : 'false');
    });
    document.addEventListener('click', (e) => {
      if (!wrap.contains(e.target)) { wrap.classList.remove('is-open'); btn.setAttribute('aria-expanded', 'false'); }
    });
  }

  /* ---------- Marquee (nhân đôi để chạy liền mạch) ---------- */
  function initMarquee() {
    const track = $('#announceTrack'); if (track) track.innerHTML += track.innerHTML;
  }

  /* ---------- Hero banner slider ---------- */
  function initHeroSlider() {
    const root = $('#heroSlider'), track = $('#heroTrack'); if (!root || !track) return;
    const slides = $$('.hero-slider__slide', track); const real = slides.length; if (!real) return;
    const dotsWrap = $('#heroDots'); if (!dotsWrap) return;
    dotsWrap.innerHTML = slides.map((_, i) => `<button data-i="${i}" aria-label="Banner ${i + 1}">${i + 1}</button>`).join('');
    const dots = $$('button', dotsWrap);
    // Closed loop: [clone 6] [1] [2] ... [6] [clone 1].
    track.insertBefore(slides[real - 1].cloneNode(true), slides[0]);
    track.appendChild(slides[0].cloneNode(true));
    let cur = 1, animating = false, timer = null;
    const setX = (anim) => {
      track.style.transition = anim ? 'transform .6s ease' : 'none';
      track.style.transform = `translateX(${-cur * 100}%)`;
    };
    const realIndex = () => (cur - 1 + real) % real;
    const dotsUpd = () => { const a = realIndex(); dots.forEach((d, k) => d.classList.toggle('is-active', k === a)); };
    const next = () => { if (animating) return; animating = true; cur++; setX(true); dotsUpd(); };
    const prev = () => {
      if (animating) return;
      animating = true; cur--; setX(true); dotsUpd();
    };
    const goTo = (i) => { const target = i + 1; if (animating || target === cur) return; animating = true; cur = target; setX(true); dotsUpd(); };
    track.addEventListener('transitionend', (e) => {
      if (e.propertyName !== 'transform') return;
      animating = false;
      if (cur === real + 1) { cur = 1; setX(false); dotsUpd(); return; }
      if (cur === 0) { cur = real; setX(false); dotsUpd(); return; }
      dotsUpd();
    });
    const start = () => { timer = setInterval(next, 4500); };
    const reset = () => { clearInterval(timer); start(); };
    $('#heroNext')?.addEventListener('click', () => { next(); reset(); });
    $('#heroPrev')?.addEventListener('click', () => { prev(); reset(); });
    $('#heroNextText')?.addEventListener('click', () => { next(); reset(); });
    $('#heroPrevText')?.addEventListener('click', () => { prev(); reset(); });
    dotsWrap.addEventListener('click', (e) => { const b = e.target.closest('button'); if (b) { goTo(+b.dataset.i); reset(); } });
    root.addEventListener('mouseenter', () => clearInterval(timer));
    root.addEventListener('mouseleave', start);
    setX(false); dotsUpd(); start();
  }

  /* ---------- Page motion / AOS ---------- */
  function initMotionEnhancements() {
    const setAos = (selector, effect, delayStep = 70) => {
      $$(selector).forEach((el, i) => {
        if (el.hasAttribute('data-aos')) return;
        el.setAttribute('data-aos', effect);
        el.setAttribute('data-aos-delay', String(Math.min(i * delayStep, 420)));
      });
    };

    setAos('.layout > .nav-rail', 'fade-right', 0);
    setAos('.main > section', 'fade-up', 90);
    setAos('.series-item', 'zoom-in', 70);
    setAos('.sale-box .card', 'fade-up', 80);
    setAos('#newGrid .card', 'fade-up', 80);
    setAos('.bs-item', 'fade-right', 55);
    setAos('.site-footer__top > *', 'fade-up', 80);

    if (window.AOS) {
      window.AOS.init({
        duration: 720,
        easing: 'ease-out-cubic',
        once: true,
        offset: 80,
        mirror: false
      });
      setTimeout(() => window.AOS.refresh(), 120);
    } else {
      const reveal = (el) => el.classList.add('aos-init', 'aos-animate');
      const animated = $$('[data-aos]');
      if ('IntersectionObserver' in window) {
        const io = new IntersectionObserver((entries) => {
          entries.forEach((entry) => {
            if (!entry.isIntersecting) return;
            reveal(entry.target);
            io.unobserve(entry.target);
          });
        }, { rootMargin: '0px 0px -10% 0px', threshold: 0.12 });
        animated.forEach((el) => io.observe(el));
      } else {
        animated.forEach(reveal);
      }
    }

    const progress = $('#scrollProgress');
    const header = $('.brand-bar');
    const onScroll = () => {
      const doc = document.documentElement;
      const max = Math.max(doc.scrollHeight - window.innerHeight, 1);
      const pct = Math.min((window.scrollY / max) * 100, 100);
      if (progress) progress.style.width = pct + '%';
      if (header) header.classList.toggle('is-scrolled', window.scrollY > 12);
    };
    onScroll();
    window.addEventListener('scroll', onScroll, { passive: true });
  }

  /* ---------- Sale carousel ---------- */
  function initSaleCarousel() {
    const track = $('#dealGrid'); if (!track) return;
    const step = () => { const c = track.querySelector('.card'); return c ? c.offsetWidth + 20 : 300; };
    $('#dealNext')?.addEventListener('click', () => track.scrollBy({ left: step(), behavior: 'smooth' }));
    $('#dealPrev')?.addEventListener('click', () => track.scrollBy({ left: -step(), behavior: 'smooth' }));
  }

  /* ---------- Search suggestions ---------- */
  function initSearch() {
    const wrap = $('#searchWrap'), input = $('#searchInput'); if (!wrap || !input) return;
    input.addEventListener('focus', () => wrap.classList.add('is-open'));
    document.addEventListener('click', (e) => { if (!wrap.contains(e.target)) wrap.classList.remove('is-open'); });
  }

  /* #region PRODUCT-DETAIL */
  // Hàm khởi tạo trang chi tiết sản phẩm
  // Công dụng: Gắn sự kiện đổi ảnh, chọn phiên bản, chỉnh số lượng và thêm sản phẩm vào giỏ
  function initProductDetail() {
    const detail = $('#detailProduct'); if (!detail) return;
    const mainImage = $('#detailMainImage');
    const qtyText = $('#detailQty');
    let qty = 1;

    // Hàm đổi ảnh chính của sản phẩm
    // Công dụng: Lấy ảnh từ thumbnail được bấm và cập nhật trạng thái đang chọn
    $('#detailThumbs')?.addEventListener('click', (e) => {
      const thumb = e.target.closest('.product-detail__thumb'); if (!thumb || !mainImage) return;
      $$('.product-detail__thumb').forEach((item) => item.classList.remove('is-active'));
      thumb.classList.add('is-active');
      mainImage.src = thumb.dataset.img;
      detail.dataset.img = thumb.dataset.img;
    });

    // Hàm chọn phiên bản sản phẩm
    // Công dụng: Lưu phiên bản khách đang chọn để đưa vào giỏ hàng
    $$('.detail-variant').forEach((btn) => {
      btn.addEventListener('click', () => {
        $$('.detail-variant').forEach((item) => item.classList.remove('is-active'));
        btn.classList.add('is-active');
        detail.dataset.variant = btn.dataset.variant || 'Standard';
      });
    });

    // Hàm cập nhật số lượng sản phẩm
    // Công dụng: Tăng/giảm số lượng nhưng không cho nhỏ hơn 1
    $$('.detail-qty-btn').forEach((btn) => {
      btn.addEventListener('click', () => {
        qty = Math.max(1, qty + (+btn.dataset.step || 0));
        if (qtyText) qtyText.textContent = qty;
      });
    });

    // Hàm thêm sản phẩm chi tiết vào giỏ hàng
    // Công dụng: Đưa đúng tên, giá, ảnh, phiên bản và số lượng đang chọn vào cart drawer
    $('.js-detail-add')?.addEventListener('click', () => {
      const item = {
        name: detail.dataset.name || 'Sản phẩm ichiE',
        price: +detail.dataset.price || 0,
        img: detail.dataset.img || mainImage?.getAttribute('src') || '',
        variant: detail.dataset.variant || 'Standard'
      };
      for (let i = 0; i < qty; i++) addToCart(item);
      openCart();
    });
  }
  /* #endregion */

  /* #region CART-PAGE */
  const CART_PAGE_FREESHIP = 4000000;
  const CART_PAGE_DISCOUNT = 100000;
  let cartPageItems = [
    {
      brand: 'Bandai',
      name: 'MG Wing Gundam Zero Custom Ver.Ka',
      meta: 'Tỷ lệ: 1/100 | MG',
      price: 1200000,
      oldPrice: 0,
      qty: 1,
      img: 'assets/images/products/gundam/blockcross-bcg-009-wing-gundam-zero/1.jpg',
      badge: ''
    },
    {
      brand: 'Bandai Namco',
      name: 'DX Zeztz Driver & Inazuma Blaster Special Set',
      meta: 'Tokusatsu | Pre-order',
      price: 1200000,
      oldPrice: 0,
      qty: 2,
      img: 'assets/images/products/tokusatsu/dx-zeztz-driver-inazuma-blaster-special/1.jpg',
      badge: 'Pre-order'
    },
    {
      brand: 'Kotobukiya',
      name: 'M.S.G. Heavy Weapon Unit 62 Plasma Arms',
      meta: 'Tools & Accessories',
      price: 380000,
      oldPrice: 450000,
      qty: 1,
      img: 'assets/images/products/accessory/msg-unit-62-plasma-arms-kotobukiya-mh62/1.jpg',
      badge: 'Sale'
    }
  ];

  // Hàm định dạng tiền cho trang giỏ hàng
  // Công dụng: Hiển thị số tiền theo chuẩn Việt Nam và luôn dùng ký hiệu đ
  function vndCart(value) {
    return (value || 0).toLocaleString('vi-VN') + 'đ';
  }

  // Hàm tính tổng tiền trang giỏ hàng
  // Công dụng: Gom số lượng, tạm tính, giảm giá, phí vận chuyển và tổng cộng
  function getCartPageTotals() {
    const count = cartPageItems.length;
    const subtotal = cartPageItems.reduce((sum, item) => sum + item.price * item.qty, 0);
    const discount = subtotal > 0 ? CART_PAGE_DISCOUNT : 0;
    const shipping = 0;
    const total = Math.max(subtotal - discount + shipping, 0);
    return { count, subtotal, discount, shipping, total };
  }

  // Hàm render từng sản phẩm trong giỏ hàng
  // Công dụng: Tạo HTML item gồm ảnh, thương hiệu, tên, số lượng, giá và nút xoá
  function cartPageItemTemplate(item, index) {
    const badge = item.badge ? `<span class="cart-page-item__badge badge ${item.badge === 'Sale' ? 'badge--sale' : 'badge--preorder'}">${item.badge}</span>` : '';
    const oldPrice = item.oldPrice ? `<del>${vndCart(item.oldPrice)}</del>` : '';
    return `
      <article class="cart-page-item" data-index="${index}">
        <div class="cart-page-item__media">
          ${badge}
          <img src="${item.img}" alt="${item.name}">
        </div>
        <div class="cart-page-item__info">
          <span class="cart-page-item__brand">${item.brand}</span>
          <h3 class="cart-page-item__name">${item.name}</h3>
          <span class="cart-page-item__meta">${item.meta}</span>
          <div class="qty-control cart-page-item__qty" aria-label="Số lượng">
            <button type="button" class="cart-page-qty" data-step="-1" aria-label="Giảm số lượng">-</button>
            <span>${item.qty}</span>
            <button type="button" class="cart-page-qty" data-step="1" aria-label="Tăng số lượng">+</button>
          </div>
        </div>
        <div class="cart-page-item__price">
          ${oldPrice}
          <strong>${vndCart(item.price * item.qty)}</strong>
        </div>
        <button class="cart-page-item__remove" type="button" aria-label="Xóa sản phẩm"><i class="fa-regular fa-trash-can"></i></button>
      </article>`;
  }

  // Hàm cập nhật tóm tắt đơn hàng
  // Công dụng: Đồng bộ số lượng, thanh freeship, mã giảm giá và tổng cộng sau mỗi thay đổi
  function updateCartPageSummary() {
    const totals = getCartPageTotals();
    const shipLeft = Math.max(CART_PAGE_FREESHIP - totals.subtotal, 0);
    const progress = CART_PAGE_FREESHIP ? Math.min(Math.round((totals.subtotal / CART_PAGE_FREESHIP) * 100), 100) : 0;

    const count = $('#cartPageCount'); if (count) count.textContent = totals.count;
    const subtotal = $('#cartPageSubtotal'); if (subtotal) subtotal.textContent = vndCart(totals.subtotal);
    const discount = $('#cartPageDiscount'); if (discount) discount.textContent = '-' + vndCart(totals.discount);
    const shipping = $('#cartPageShipping'); if (shipping) shipping.textContent = totals.shipping ? vndCart(totals.shipping) : 'Miễn phí';
    const total = $('#cartPageTotal'); if (total) total.textContent = vndCart(totals.total);
    const shipMore = $('#cartPageShipMore'); if (shipMore) shipMore.textContent = shipLeft ? vndCart(shipLeft) : '0đ';
    const shipPercent = $('#cartPageShipPercent'); if (shipPercent) shipPercent.textContent = progress + '%';
    const shipBar = $('#cartPageShipBar'); if (shipBar) shipBar.style.width = progress + '%';
  }

  // Hàm render trang giỏ hàng
  // Công dụng: Vẽ danh sách sản phẩm và trạng thái rỗng khi khách xoá hết giỏ hàng
  function renderCartPage() {
    const box = $('#cartPageItems'); if (!box) return;
    if (!cartPageItems.length) {
      box.innerHTML = '<div class="cart-page-empty"><i class="fa-solid fa-cart-shopping"></i>Giỏ hàng của bạn đang trống</div>';
    } else {
      box.innerHTML = cartPageItems.map(cartPageItemTemplate).join('');
    }
    updateCartPageSummary();
  }

  // Hàm khởi tạo mã giảm giá
  // Công dụng: Hiển thị phản hồi rõ ràng khi khách bấm áp dụng mã
  function initCartPageCoupon() {
    const apply = $('#couponApply'), input = $('#couponInput'), msg = $('#couponMsg');
    if (!apply || !input || !msg) return;
    apply.addEventListener('click', () => {
      const code = input.value.trim().toUpperCase();
      if (code === 'ICHIE2024') {
        msg.textContent = 'Mã ICHIE2024 đang được áp dụng.';
        msg.style.color = 'var(--c-green)';
      } else {
        msg.textContent = 'Mã chưa hợp lệ. Bạn có thể thử ICHIE2024.';
        msg.style.color = 'var(--c-red-dark)';
      }
    });
  }

  // Hàm khởi tạo trang giỏ hàng
  // Công dụng: Gắn sự kiện tăng giảm số lượng, xoá sản phẩm, xoá tất cả và áp dụng coupon
  function initCartPage() {
    const box = $('#cartPageItems'); if (!box) return;
    renderCartPage();
    initCartPageCoupon();

    box.addEventListener('click', (e) => {
      const row = e.target.closest('.cart-page-item'); if (!row) return;
      const index = +row.dataset.index;
      const qtyBtn = e.target.closest('.cart-page-qty');
      if (qtyBtn) {
        cartPageItems[index].qty += +qtyBtn.dataset.step || 0;
        if (cartPageItems[index].qty <= 0) cartPageItems.splice(index, 1);
        renderCartPage();
        return;
      }
      if (e.target.closest('.cart-page-item__remove')) {
        cartPageItems.splice(index, 1);
        renderCartPage();
      }
    });

    $('#cartPageClear')?.addEventListener('click', () => {
      cartPageItems = [];
      renderCartPage();
    });
  }
  /* #endregion */

  /* #region CHECKOUT-PAGE */
  const CHECKOUT_SUBTOTAL = 2200000;
  let checkoutShipping = 30000;
  let checkoutDiscount = 0;
  let checkoutPayment = 'COD';

  // Hàm định dạng tiền cho trang thanh toán
  // Công dụng: Hiển thị tiền theo chuẩn Việt Nam và giữ ký hiệu đ nhất quán
  function vndCheckout(value) {
    return (value || 0).toLocaleString('vi-VN') + 'đ';
  }

  // Hàm cập nhật tóm tắt thanh toán
  // Công dụng: Đồng bộ tạm tính, phí vận chuyển, giảm giá và tổng cộng
  function updateCheckoutSummary() {
    const total = Math.max(CHECKOUT_SUBTOTAL + checkoutShipping - checkoutDiscount, 0);
    const subtotal = $('#checkoutSubtotal'); if (subtotal) subtotal.textContent = vndCheckout(CHECKOUT_SUBTOTAL);
    const shipping = $('#checkoutShipping'); if (shipping) shipping.textContent = vndCheckout(checkoutShipping);
    const discount = $('#checkoutDiscount'); if (discount) discount.textContent = '-' + vndCheckout(checkoutDiscount);
    const totalEl = $('#checkoutTotal'); if (totalEl) totalEl.textContent = vndCheckout(total);
  }

  // Hàm khởi tạo lựa chọn vận chuyển
  // Công dụng: Cho khách chọn tiêu chuẩn hoặc hỏa tốc và cập nhật phí ship
  function initCheckoutShipping() {
    const wrap = $('#shippingOptions'); if (!wrap) return;
    wrap.addEventListener('click', (e) => {
      const option = e.target.closest('.shipping-option'); if (!option) return;
      $$('.shipping-option', wrap).forEach((item) => {
        item.classList.remove('is-active');
        const icon = item.querySelector('i'); if (icon) icon.className = 'fa-regular fa-circle';
      });
      option.classList.add('is-active');
      const icon = option.querySelector('i'); if (icon) icon.className = 'fa-regular fa-circle-check';
      checkoutShipping = +option.dataset.fee || 0;
      updateCheckoutSummary();
    });
  }

  // Hàm khởi tạo lựa chọn thanh toán
  // Công dụng: Lưu phương thức khách chọn để dùng khi tạo đơn hàng
  function initCheckoutPayment() {
    const wrap = $('#paymentOptions'); if (!wrap) return;
    wrap.addEventListener('click', (e) => {
      const option = e.target.closest('.payment-option'); if (!option) return;
      $$('.payment-option', wrap).forEach((item) => item.classList.remove('is-active'));
      option.classList.add('is-active');
      checkoutPayment = option.dataset.payment || 'COD';
    });
  }

  // Hàm khởi tạo mã giảm giá thanh toán
  // Công dụng: Áp dụng mã thử nghiệm ICHIE2024 và phản hồi trạng thái cho khách
  function initCheckoutCoupon() {
    const input = $('#checkoutCoupon'), btn = $('#checkoutCouponApply'), msg = $('#checkoutCouponMsg');
    if (!input || !btn || !msg) return;
    btn.addEventListener('click', () => {
      const code = input.value.trim().toUpperCase();
      if (code === 'ICHIE2024') {
        checkoutDiscount = 100000;
        msg.textContent = 'Đã áp dụng mã ICHIE2024, bạn được giảm 100.000đ.';
        msg.style.color = 'var(--c-green)';
      } else if (!code) {
        checkoutDiscount = 0;
        msg.textContent = 'Bạn có thể nhập ICHIE2024 để thử ưu đãi.';
        msg.style.color = 'var(--c-text-faint)';
      } else {
        checkoutDiscount = 0;
        msg.textContent = 'Mã chưa hợp lệ. Vui lòng kiểm tra lại.';
        msg.style.color = 'var(--c-red-dark)';
      }
      updateCheckoutSummary();
    });
  }

  // Hàm khởi tạo nút đặt hàng
  // Công dụng: Kiểm tra thao tác đặt hàng demo và chuyển sang trang hoàn tất khi có trang đích
  function initCheckoutSubmit() {
    const btn = $('#checkoutSubmit'); if (!btn) return;
    btn.addEventListener('click', () => {
      btn.innerHTML = `Đang tạo đơn hàng <i class="fa-solid fa-spinner fa-spin"></i>`;
      btn.classList.add('is-submitted');
      window.setTimeout(() => {
        window.location.href = 'order-success.html';
      }, 450);
    });
  }

  // Hàm khởi tạo trang thanh toán
  // Công dụng: Gắn toàn bộ tương tác của vận chuyển, thanh toán, coupon và tổng tiền
  function initCheckoutPage() {
    if (!$('.checkout-page')) return;
    initCheckoutShipping();
    initCheckoutPayment();
    initCheckoutCoupon();
    initCheckoutSubmit();
    updateCheckoutSummary();
  }
  /* #endregion */

  /* #region ACCOUNT-PAGES */
  // Hàm khởi tạo bộ lọc lịch sử đơn hàng
  // Công dụng: Cho khách lọc đơn theo trạng thái mà không cần tải lại trang
  function initOrderHistoryTabs() {
    const tabs = $('#orderHistoryTabs');
    const list = $('#orderHistoryList');
    if (!tabs || !list) return;

    tabs.addEventListener('click', (e) => {
      const btn = e.target.closest('button'); if (!btn) return;
      const status = btn.dataset.status || 'all';
      $$('button', tabs).forEach((item) => item.classList.remove('is-active'));
      btn.classList.add('is-active');
      $$('.order-history-card', list).forEach((card) => {
        card.classList.toggle('is-hidden', status !== 'all' && card.dataset.status !== status);
      });
    });
  }
  /* #endregion */

  /* #region CONTACT-PAGE */
  // Hàm khởi tạo form liên hệ
  // Công dụng: Hiển thị phản hồi xác nhận khi khách gửi yêu cầu hỗ trợ
  function initContactForm() {
    const form = $('#contactForm');
    if (!form) return;

    const message = document.createElement('p');
    message.className = 'contact-form__message';
    message.setAttribute('role', 'status');
    form.appendChild(message);

    form.addEventListener('submit', () => {
      message.textContent = 'ichiE đã nhận thông tin. Tụi mình sẽ phản hồi bạn trong vòng 24 giờ làm việc.';
    });
  }
  /* #endregion */

  document.addEventListener('DOMContentLoaded', function () {
    renderBestSellers();
    renderSeries();
    renderDeals();
    renderNew('all');
    initCountdown();
    initCart();
    initWishlist();
    initTabs();
    initRail();
    initProfile();
    initMarquee();
    initHeroSlider();
    initSaleCarousel();
    initSearch();
    initProductDetail();
    initCartPage();
    initCheckoutPage();
    initOrderHistoryTabs();
    initContactForm();
    initMotionEnhancements();
  });
})();
