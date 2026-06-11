/* ichiE Shop — main.js: render dữ liệu + tương tác (vanilla, không jQuery) */
(function () {
  'use strict';
  const D = window.ICHIE || {};
  const $ = (s, ctx = document) => ctx.querySelector(s);
  const $$ = (s, ctx = document) => Array.from(ctx.querySelectorAll(s));
  const vnd = (n) => n.toLocaleString('vi-VN') + ' đ';
  const stars = (n = 5) => '<i class="fa-solid fa-star"></i>'.repeat(5);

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
            <button class="card__add card__add--circle js-add" aria-label="Thêm ${p.name} vào giỏ"><i class="fa-solid fa-cart-plus"></i></button>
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
          <div class="card__rating">${stars(p.rating)} <span>(${p.reviews} đánh giá)</span></div>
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
    let left = 2 * 3600 + 14 * 60 + 55; // 02:14:55
    const pad = (n) => String(n).padStart(2, '0');
    const tick = () => {
      if (left < 0) left = 0;
      const h = Math.floor(left / 3600), m = Math.floor((left % 3600) / 60), s = left % 60;
      el.innerHTML = `<span>${pad(h)}</span>:<span>${pad(m)}</span>:<span>${pad(s)}</span>`;
      if (left > 0) left--;
    };
    tick(); setInterval(tick, 1000);
  }

  /* ---------- Cart badge ---------- */
  function initCart() {
    const badge = $('#cartBadge');
    document.addEventListener('click', (e) => {
      const btn = e.target.closest('.js-add'); if (!btn || !badge) return;
      badge.textContent = (parseInt(badge.textContent, 10) || 0) + 1;
      btn.classList.add('is-added');
      setTimeout(() => btn.classList.remove('is-added'), 250);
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

  /* ---------- Tabs (new arrivals) ---------- */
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
    const toggle = (state) => {
      rail.classList.toggle('is-open', state);
      if (bd) bd.classList.toggle('is-open', state);
    };
    if (open) open.addEventListener('click', () => toggle(true));
    if (bd) bd.addEventListener('click', () => toggle(false));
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
  });
})();
