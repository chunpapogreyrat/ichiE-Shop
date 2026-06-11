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
    initMotionEnhancements();
  });
})();
