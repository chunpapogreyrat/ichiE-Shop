/* ichiE Shop — main.js: render dữ liệu + tương tác (vanilla, không jQuery) */
(function () {
  'use strict';
  const D = window.ICHIE || {};
  const $ = (s, ctx = document) => ctx.querySelector(s);
  const $$ = (s, ctx = document) => Array.from(ctx.querySelectorAll(s));
  const vnd = (n) => (n || 0).toLocaleString('vi-VN') + ' đ';
  const stars = () => '<i class="fa-solid fa-star"></i>'.repeat(5);
  const escapeHtml = (s) => String(s).replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
  const prefersReducedMotion = () => window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  // Hàm chuẩn hoá dữ liệu dò sản phẩm
  // Công dụng: Đưa tên/ảnh về cùng một dạng để tìm slug chi tiết sản phẩm ổn định.
  function normalizeLookup(value) {
    return String(value || '')
      .toLowerCase()
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '')
      .replace(/[^a-z0-9]+/g, ' ')
      .trim();
  }

  // Hàm lấy slug từ đường dẫn ảnh sản phẩm
  // Công dụng: Tận dụng cấu trúc assets/images/products/nhom-san-pham/slug/anh.jpg khi item chưa có slug.
  function productSlugFromImage(img) {
    const match = String(img || '').match(/assets\/images\/products\/[^/]+\/([^/]+)\//);
    return match ? match[1] : '';
  }

  // Hàm lấy slug chi tiết sản phẩm
  // Công dụng: Dò slug theo slug có sẵn, đường dẫn ảnh hoặc tên để mọi điểm bấm sản phẩm đều về trang chi tiết.
  function productSlugOf(item) {
    if (!item) return '';
    if (item.slug) return item.slug;
    const products = D.products || [];
    const imgSlug = productSlugFromImage(item.img);
    if (imgSlug) return imgSlug;

    const itemImg = String(item.img || '');
    const byImg = itemImg ? products.find((p) => p.img && (p.img === itemImg || p.img.includes(itemImg) || itemImg.includes(p.img))) : null;
    if (byImg?.slug) return byImg.slug;

    const itemName = normalizeLookup(item.name);
    const byName = itemName ? products.find((p) => normalizeLookup(p.name) === itemName) : null;
    if (byName?.slug) return byName.slug;

    const softName = itemName ? products.find((p) => {
      const name = normalizeLookup(p.name);
      return name && (name.includes(itemName) || itemName.includes(name));
    }) : null;
    return softName?.slug || '';
  }

  // Hàm tạo link trang chi tiết sản phẩm
  // Công dụng: Dùng chung cho card, best seller, giỏ hàng và các danh sách gợi ý.
  function productDetailLink(item) {
    const slug = productSlugOf(item);
    return slug ? `detail.html?slug=${encodeURIComponent(slug)}` : 'detail.html';
  }

  // Hàm lấy dữ liệu sản phẩm từ một card trên giao diện
  // Công dụng: Cho phép card tĩnh vẫn tự điều hướng về trang chi tiết dựa trên tên và ảnh.
  function productInfoFromCard(card) {
    return {
      name: (card?.querySelector('.product-card__title')?.textContent || card?.querySelector('.card__name')?.textContent || '').trim(),
      img: card?.querySelector('.product-card__image')?.getAttribute('src') || card?.querySelector('img')?.getAttribute('src') || ''
    };
  }

  // Hàm tạo class trạng thái card trang chủ
  // Công dụng: Gắn LED/hiệu ứng riêng cho sản phẩm mới, sale hoặc pre-order.
  function homeCardStateClass(product) {
    if (product?.tag === 'preorder') return 'product-card--preorder';
    if (product?.sale) return 'product-card--sale';
    if (product?.tag === 'new') return 'product-card--new';
    return 'product-card--standard';
  }

  // Hàm tạo nhóm thao tác nhanh trên ảnh sản phẩm
  // Công dụng: Hiện nút yêu thích và xem nhanh khi hover mà không làm rối bố cục card.
  function cardQuickActions(href, name) {
    return `
      <div class="product-card__quick" aria-label="Thao tác nhanh">
        <button class="product-card__quick-btn js-wish" type="button" aria-label="Yêu thích ${name}"><i class="fa-regular fa-heart"></i></button>
        <a class="product-card__quick-btn" href="${href}" aria-label="Xem chi tiết ${name}"><i class="fa-regular fa-eye"></i></a>
      </div>`;
  }

  // Hàm làm icon giỏ hàng nảy lên
  // Công dụng: Báo hiệu trực quan khi vừa có sản phẩm rơi vào giỏ
  function bumpCart() {
    const cart = $('#openCart'); if (!cart) return;
    cart.classList.remove('is-bumping');
    void cart.offsetWidth;
    cart.classList.add('is-bumping');
  }

  // Hàm tạo hiệu ứng ngôi sao bay vào giỏ hàng
  // Công dụng: Bắn 1 ngôi sao từ nút "thêm" bay theo vòng cung tới icon giỏ; xong thì gọi onDone (vd mở giỏ)
  function flyToCart(origin, onDone) {
    const cart = $('#openCart');
    if (!cart || !origin || prefersReducedMotion()) { bumpCart(); if (onDone) onDone(); return; }
    const o = origin.getBoundingClientRect();
    const t = cart.getBoundingClientRect();
    const startX = o.left + o.width / 2, startY = o.top + o.height / 2;
    const dx = (t.left + t.width / 2) - startX, dy = (t.top + t.height / 2) - startY;
    const star = document.createElement('i');
    star.className = 'fly-star fa-solid fa-star';
    star.style.left = startX + 'px';
    star.style.top = startY + 'px';
    document.body.appendChild(star);
    // Đảm bảo luôn dọn sao + nảy giỏ + mở giỏ, dù animation bị trình duyệt throttle (tab nền)
    let done = false;
    const finish = () => { if (done) return; done = true; star.remove(); bumpCart(); if (onDone) onDone(); };
    const anim = star.animate([
      { transform: 'translate(-50%,-50%) scale(.4) rotate(0deg)', opacity: 0 },
      { transform: 'translate(-50%,-50%) scale(1.25) rotate(40deg)', opacity: 1, offset: 0.18 },
      { transform: `translate(calc(-50% + ${dx * 0.5}px), calc(-50% + ${dy * 0.5 - 90}px)) scale(1.15) rotate(180deg)`, opacity: 1, offset: 0.6 },
      { transform: `translate(calc(-50% + ${dx}px), calc(-50% + ${dy}px)) scale(.25) rotate(320deg)`, opacity: .35 }
    ], { duration: 780, easing: 'cubic-bezier(.5,-0.1,.7,1)' });
    anim.onfinish = finish;
    anim.oncancel = finish;
    setTimeout(finish, 880);
  }

  /* ---------- Render: Best Seller ---------- */
  function renderBestSellers() {
    const box = $('#bestSeller'); if (!box || !D.bestSellers) return;
    box.innerHTML = D.bestSellers.map((p) => `
      <a class="bs-item" href="${productDetailLink(p)}">
        <img class="bs-item__img" src="${p.img}" alt="${p.name}">
        <div>
          <div class="bs-item__name">${p.name}</div>
          <div class="bs-item__price">${vnd(p.price)}</div>
        </div>
      </a>`).join('');
  }

  /* ---------- Render: Series circles ---------- */
  // Hàm lấy link series trang chủ
  // Công dụng: Gắn từng series về đúng bộ lọc sản phẩm thay vì chỉ trỏ chung về products.html
  function getSeriesLink(label) {
    const key = String(label || '').toLowerCase();
    if (key.includes('gundam')) return 'products.html?category=gundam';
    if (key.includes('kamen')) return 'products.html?category=tokusatsu&search=kamen%20rider';
    if (key.includes('nendoroid')) return 'products.html?category=figure&search=nendoroid';
    if (key.includes('pok')) return 'products.html?category=figure&search=pokemon';
    if (key.includes('demon')) return 'products.html?category=figure&search=demon%20slayer';
    return 'products.html?search=' + encodeURIComponent(label || '');
  }

  function renderSeries() {
    const box = $('#seriesRow'); if (!box || !D.series) return;
    // Hàm render icon series trang chủ
    // Công dụng: Chỉ hiển thị series có ảnh icon chính thức để hàng danh mục luôn gọn và đồng bộ.
    const series = D.series.filter((s) => s.img);
    box.innerHTML = series.map((s, index) => `
      <a class="series-item${index === 0 ? ' is-active' : ''}" href="${getSeriesLink(s.label)}">
        <span class="series-item__circle"><img src="${s.img}" alt="${s.label}" loading="lazy"></span>
        <span class="series-item__label">${s.label}</span>
      </a>`).join('');
  }

  /* ---------- Render: Deals ---------- */
  function renderDeals() {
    const box = $('#dealGrid'); if (!box || !D.deals) return;
    box.innerHTML = D.deals.map((p) => {
      const href = productDetailLink(p);
      return `
      <article class="product-card sale-card product-card--sale" data-detail-href="${href}">
        <div class="product-card__media">
          <a class="product-card__media-link" href="${href}" aria-label="Xem chi tiết ${p.name}">
            <span class="product-card__badge badge badge--sale">-${p.off}%</span>
            <img class="product-card__image" src="${p.img}" alt="${p.name}">
          </a>
          ${cardQuickActions(href, p.name)}
        </div>
        <div class="product-card__body">
          <div class="product-card__meta">
            <span class="product-card__brand">${p.brand}</span>
          </div>
          <a class="product-card__title-link" href="${href}"><h3 class="product-card__title">${p.name}</h3></a>
          <div class="product-card__rating"><i class="fa-solid fa-star"></i> <span>${p.rating}</span></div>
          <div class="product-card__actions">
            <div class="product-card__price">
              <span class="product-card__old">${vnd(p.old)}</span>
              <span class="product-card__price-current">${vnd(p.price)}</span>
            </div>
            <button class="product-card__add product-card__add--circle js-add" aria-label="Thêm vào giỏ"><i class="fa-solid fa-cart-plus"></i></button>
          </div>
        </div>
      </article>`;
    }).join('');
  }

  /* ---------- Render: New & Pre-order ---------- */
  function badgeFor(p) {
    if (p.tag === 'preorder') return '<span class="product-card__badge badge badge--preorder">Pre-order</span>';
    if (p.sale) return `<span class="product-card__badge badge badge--sale">-${p.sale}%</span>`;
    if (p.tag === 'new') return '<span class="product-card__badge badge badge--new">Mới</span>';
    return '';
  }
  function renderNew(filter = 'all') {
    const box = $('#newGrid'); if (!box || !D.newArrivals) return;
    const items = D.newArrivals.filter((p) => filter === 'all' || p.group === filter);
    box.innerHTML = items.map((p) => {
      const href = productDetailLink(p);
      return `
      <article class="product-card ${homeCardStateClass(p)}" data-detail-href="${href}">
        <div class="product-card__media">
          <a class="product-card__media-link" href="${href}" aria-label="Xem chi tiết ${p.name}">
            ${badgeFor(p)}
            <img class="product-card__image" src="${p.img}" alt="${p.name}">
          </a>
          ${cardQuickActions(href, p.name)}
        </div>
        <div class="product-card__body">
          <div class="product-card__meta">
            <span class="product-card__brand">${p.brand}</span>
            <span class="product-card__spec">${p.spec}</span>
          </div>
          <a class="product-card__title-link" href="${href}"><h3 class="product-card__title">${p.name}</h3></a>
          <div class="product-card__rating">${stars()} <span>(${p.reviews} đánh giá)</span></div>
          <div class="product-card__actions">
            <div class="product-card__price">
              <span class="product-card__price-current">${vnd(p.price)}</span>
            </div>
            <button class="btn btn--primary btn--sm js-add"><i class="fa-solid fa-cart-plus"></i> Thêm</button>
          </div>
        </div>
      </article>`;
    }).join('');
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

  /* ========================================================= CART (đồng bộ giỏ hàng thật từ server) ========= */
  // Ngưỡng miễn ship lấy từ server (/Cart/Summary → freeship = ShippingMethods.FreeShipThreshold), không viết cứng ở JS (R16)
  let cartData = { items: [], subtotal: 0, count: 0, freeship: 0 };

  // Hàm lấy CSRF token gần nút vừa bấm nhất (form của card/detail), nếu không có thì lấy token ẩn dùng chung
  function getAntiForgeryToken(scopeEl) {
    const el = (scopeEl && scopeEl.querySelector('input[name="__RequestVerificationToken"]'))
      || document.querySelector('input[name="__RequestVerificationToken"]');
    return el ? el.value : '';
  }

  // Hàm gọi API giỏ hàng (Add/Update/Remove) qua AJAX, trả về JSON tóm tắt giỏ mới nhất
  function postCart(url, params, scopeEl) {
    const send = (token) => {
      const body = new URLSearchParams(params);
      if (token) body.set('__RequestVerificationToken', token);
      return fetch(url, {
        method: 'POST',
        headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'X-Requested-With': 'XMLHttpRequest' },
        body: body.toString(),
        credentials: 'same-origin'
      });
    };
    return send(getAntiForgeryToken(scopeEl)).then((r) => {
      // 400 = token CSRF trên trang đã cũ (vd đăng nhập/đăng xuất ở tab khác sau khi mở trang này): xin token mới rồi thử lại 1 lần.
      if (r.status !== 400) return r;
      return fetch('/Cart/Token', { headers: { 'X-Requested-With': 'XMLHttpRequest' }, credentials: 'same-origin' })
        .then((t) => (t.ok ? t.json() : Promise.reject(r)))
        .then((t) => {
          $$('input[name="__RequestVerificationToken"]').forEach((el) => { el.value = t.token; });
          return send(t.token);
        });
    }).then((r) => (r.ok ? r.json() : Promise.reject(r)));
  }

  // Báo cho khách biết thao tác giỏ hàng không thành công (trước đây lỗi bị nuốt, nút bấm "không có gì xảy ra")
  function cartError() {
    if (window.ichiToast) window.ichiToast('Chưa thêm được vào giỏ hàng. Bạn kiểm tra kết nối rồi thử lại nhé.', 'error');
  }
  function cartUpdateError() {
    if (window.ichiToast) window.ichiToast('Chưa cập nhật được giỏ hàng. Bạn kiểm tra kết nối rồi thử lại nhé.', 'error');
  }
  // Trang /Cart (script riêng trong Views/Cart/Index.cshtml) dùng chung hàm này để có luôn cơ chế xin lại token CSRF khi bị 400
  window.ichiPostCart = postCart;
  window.ichiCartUpdateError = cartUpdateError;

  // Hàm nạp giỏ hàng thật từ session server (thay cho seedCart giả lập cũ)
  function loadCart() {
    return fetch('/Cart/Summary', { headers: { 'X-Requested-With': 'XMLHttpRequest' }, credentials: 'same-origin' })
      .then((r) => (r.ok ? r.json() : null))
      .then((data) => { if (data) { cartData = data; renderCart(); } })
      .catch(() => {});
  }

  function renderCart() {
    const wrap = $('#cartItems'); if (!wrap) return;
    const items = cartData.items || [];
    if (!items.length) {
      wrap.innerHTML = '<div class="cart-empty"><i class="fa-solid fa-cart-shopping"></i>Giỏ hàng đang trống</div>';
    } else {
      // image đã được server chuẩn hóa (ImageUrl.Resolve: "/assets/..." hoặc URL tuyệt đối của API) → dùng nguyên, không ghép "/" (R17)
      wrap.innerHTML = items.map((it) => `
        <div class="cart-line" data-product-id="${it.productId}">
          <a class="cart-line__media" href="${escapeHtml(it.href)}" aria-label="Xem chi tiết ${escapeHtml(it.name)}">
            <img class="cart-line__img" src="${escapeHtml(it.image)}" alt="${escapeHtml(it.name)}">
          </a>
          <div class="cart-line__info">
            <a class="cart-line__name" href="${escapeHtml(it.href)}">${escapeHtml(it.name)}</a>
            <div class="cart-line__variant">${escapeHtml(it.variant)}</div>
            <div class="cart-line__price">${vnd(it.price)}</div>
            <div class="cart-line__qty">
              <button class="js-dec" aria-label="Giảm">−</button>
              <span>${it.quantity}</span>
              <button class="js-inc" aria-label="Tăng">+</button>
            </div>
          </div>
          <button class="cart-line__rm js-rm" aria-label="Xoá"><i class="fa-solid fa-trash-can"></i></button>
        </div>`).join('');
    }
    const total = cartData.subtotal || 0, count = cartData.count || 0;
    const badge = $('#cartBadge'); if (badge) badge.textContent = count;
    const cnt = $('#cartCount'); if (cnt) cnt.textContent = count;
    const tot = $('#cartTotal'); if (tot) tot.textContent = vnd(total);
    const msg = $('#cartShipMsg'), bar = $('#cartProgress');
    const freeship = cartData.freeship || 0;
    if (msg && bar && freeship > 0) {
      if (total >= freeship) {
        msg.innerHTML = '<i class="fa-solid fa-truck-fast"></i> Bạn được giao hàng miễn phí!';
        bar.style.width = '100%';
      } else {
        msg.innerHTML = `<i class="fa-solid fa-truck-fast"></i> Mua thêm ${vnd(freeship - total)} để được freeship`;
        bar.style.width = Math.round((total / freeship) * 100) + '%';
      }
    }
  }

  function openCart() { $('#cartDrawer')?.classList.add('is-open'); $('#cartBackdrop')?.classList.add('is-open'); }
  function closeCart() { $('#cartDrawer')?.classList.remove('is-open'); $('#cartBackdrop')?.classList.remove('is-open'); }

  function initCart() {
    loadCart();
    $('#openCart')?.addEventListener('click', openCart);
    $('#cartClose')?.addEventListener('click', closeCart);
    $('#cartBackdrop')?.addEventListener('click', closeCart);
    document.addEventListener('keydown', (e) => { if (e.key === 'Escape') closeCart(); });

    // Thêm vào giỏ: đọc productId/quantity từ chính form server-render (không rời trang, giữ hiệu ứng bay-sao + mở giỏ)
    document.addEventListener('click', (e) => {
      const btn = e.target.closest('.js-add'); if (!btn) return;
      const form = btn.closest('form'); if (!form) return;
      const productId = form.querySelector('[name="productId"]')?.value;
      const quantity = form.querySelector('[name="quantity"]')?.value || 1;
      if (!productId) return;
      e.preventDefault();
      if (btn.dataset.busy === '1') return;   // chặn bấm dồn trong lúc đang gửi
      btn.dataset.busy = '1';
      postCart('/Cart/Add', { productId, quantity }, form).then((data) => {
        cartData = data; renderCart();
        showAddedState(btn);
        flyToCart(btn);   // chỉ nảy icon + tăng số trên giỏ, KHÔNG tự mở ngăn giỏ hàng (đỡ làm phiền khách đang xem hàng)
        if (window.ichiToast) window.ichiToast('Đã thêm vào giỏ hàng', 'success');   // chỉ báo khi server xác nhận đã thêm
      }).catch(cartError).finally(() => { delete btn.dataset.busy; });
    });

    // Mua ngay: thêm vào giỏ rồi chuyển thẳng sang Thanh toán (bám hành vi checkout.html gốc)
    document.addEventListener('click', (e) => {
      const btn = e.target.closest('.js-detail-buy'); if (!btn) return;
      const form = btn.closest('form'); if (!form) return;
      const productId = form.querySelector('[name="productId"]')?.value;
      const quantity = form.querySelector('[name="quantity"]')?.value || 1;
      if (!productId) return;
      e.preventDefault();
      postCart('/Cart/Add', { productId, quantity }, form).then(() => { window.location.href = '/Checkout'; }).catch(cartError);
    });

    // Điều hướng khi bấm vào vùng trống của card sản phẩm
    // Công dụng: Giữ nút thêm giỏ/yêu thích hoạt động riêng, còn phần card còn lại dẫn về chi tiết.
    document.addEventListener('click', (e) => {
      const card = e.target.closest('.product-card') || e.target.closest('.card'); if (!card) return;
      if (e.target.closest('a, button, input, select, textarea, label')) return;
      const href = card.dataset.detailHref || card.querySelector('a[href^="detail.html"]')?.getAttribute('href') || productDetailLink(productInfoFromCard(card));
      if (href) window.location.href = href;
    });

    // Tăng/giảm/xoá trong drawer — gọi thẳng server, không còn mảng cục bộ giả lập
    $('#cartItems')?.addEventListener('click', (e) => {
      const line = e.target.closest('.cart-line'); if (!line) return;
      const productId = line.dataset.productId;
      const current = (cartData.items || []).find((it) => String(it.productId) === String(productId));
      if (!current) return;
      if (e.target.closest('.js-inc')) {
        postCart('/Cart/Update', { productId, quantity: current.quantity + 1 }).then((data) => { cartData = data; renderCart(); }).catch(cartUpdateError);
      } else if (e.target.closest('.js-dec')) {
        const next = current.quantity - 1;
        const url = next <= 0 ? '/Cart/Remove' : '/Cart/Update';
        const params = next <= 0 ? { productId } : { productId, quantity: next };
        postCart(url, params).then((data) => { cartData = data; renderCart(); }).catch(cartUpdateError);
      } else if (e.target.closest('.js-rm')) {
        postCart('/Cart/Remove', { productId }).then((data) => { cartData = data; renderCart(); }).catch(cartUpdateError);
      }
    });
  }

  // Hàm báo trạng thái đã thêm vào giỏ
  // Công dụng: Đổi nội dung nút trong một giây, giữ nguyên kích thước card và tránh người dùng bấm nhầm liên tiếp.
  function showAddedState(button) {
    if (!button) return;
    const oldHtml = button.dataset.oldHtml || button.innerHTML;
    button.dataset.oldHtml = oldHtml;
    clearTimeout(button._addedTimer);
    button.classList.add('is-added');
    button.setAttribute('aria-label', 'Đã thêm vào giỏ');
    button.innerHTML = button.classList.contains('product-card__add--circle') || button.classList.contains('card__add--circle')
      ? '<i class="fa-solid fa-check"></i>'
      : '<i class="fa-solid fa-check"></i> Đã thêm';
    button._addedTimer = setTimeout(() => {
      button.classList.remove('is-added');
      button.innerHTML = oldHtml;
      button.setAttribute('aria-label', 'Thêm vào giỏ');
    }, 1000);
  }

  /* ---------- Wishlist toggle ---------- */
  function initWishlist() {
    const isAuth = document.body.dataset.auth === '1';
    const setActive = (btn, on) => {
      btn.classList.toggle('is-active', on);
      const ic = btn.querySelector('i');
      if (ic) ic.className = on ? 'fa-solid fa-heart' : 'fa-regular fa-heart';
    };

    // Nạp danh sách yêu thích thật từ server để tô sẵn các trái tim trong `scope` (mặc định: cả trang).
    // Tách riêng để trang Sản phẩm gọi lại sau mỗi lần tải lưới bằng AJAX (Sprint B2) — trái tim của các
    // card MỚI thêm vào DOM cũng cần đồng bộ, không chỉ những card có sẵn lúc tải trang.
    function syncWishlistHearts(scope) {
      if (!isAuth) return;
      fetch('/Wishlist/Ids', { headers: { 'X-Requested-With': 'XMLHttpRequest' }, credentials: 'same-origin' })
        .then((r) => (r.ok ? r.json() : null))
        .then((data) => {
          if (!data || !data.authenticated) return;
          const ids = new Set(data.ids.map(String));
          $$('.js-wish[data-product-id]', scope || document).forEach((btn) => setActive(btn, ids.has(btn.dataset.productId)));
        })
        .catch(() => {});
    }
    window.ichiSyncWishlistHearts = syncWishlistHearts;

    syncWishlistHearts();

    document.addEventListener('click', (e) => {
      const btn = e.target.closest('.js-wish'); if (!btn) return;
      const productId = btn.dataset.productId;

      // Chưa đăng nhập: yêu thích cần tài khoản → chuyển sang trang đăng nhập, quay lại đúng trang này sau đó.
      if (productId && !isAuth) {
        window.location.href = '/Auth/Login?returnUrl=' + encodeURIComponent(window.location.pathname + window.location.search);
        return;
      }

      const next = !btn.classList.contains('is-active');
      setActive(btn, next);          // cập nhật ngay (toast của enhance.js đọc trạng thái này)
      if (!productId) return;

      postCart('/Wishlist/Toggle', { productId, active: next }, btn.closest('article') || document)
        .then((res) => {
          if (res && res.needLogin) { window.location.href = '/Auth/Login'; return; }
          if (!res || !res.success) setActive(btn, !next);   // server từ chối → trả lại trạng thái cũ
        })
        .catch(() => setActive(btn, !next));
    });
  }

  /* ---------- Tabs ---------- */
  // Tab "Tất cả / Hàng mới / Pre-order" ở trang chủ: lọc thẻ server đã render sẵn trong #homeNewGrid
  // (Tất cả = 8 sản phẩm mới nhất có data-latest; 2 tab còn lại theo data-status). Trước đây gọi renderNew() dựng từ
  // dữ liệu giả window.ICHIE — trên MVC không có dữ liệu đó nên bấm tab chỉ đổi màu nút, lưới không đổi.
  function initTabs() {
    const grid = $('#homeNewGrid');
    const statusOf = { new: 'New', preorder: 'PreOrder' };
    let empty = null;
    $$('.js-tab').forEach((t) => t.addEventListener('click', () => {
      $$('.js-tab').forEach((x) => x.classList.remove('is-active'));
      t.classList.add('is-active');
      if (!grid) return;
      const status = statusOf[t.dataset.filter];
      let shown = 0;
      $$('.product-card', grid).forEach((card) => {
        const show = status ? card.dataset.status === status : card.dataset.latest === '1';
        card.hidden = !show;
        if (show) shown++;
      });
      if (!empty) {
        empty = document.createElement('div');
        empty.className = 'products-empty';
        empty.innerHTML = '<i class="fa-solid fa-box-open"></i><p>Chưa có sản phẩm nào trong mục này. Bạn quay lại sau nhé!</p>';
        grid.after(empty);
      }
      empty.style.display = shown ? 'none' : '';
      if (window.AOS) window.AOS.refresh();   // thẻ vừa hiện chưa từng có vị trí → để AOS tính lại, tránh kẹt ở trạng thái ẩn
    }));
  }

  /* ---------- Mobile nav rail ---------- */
  function initRail() {
    const rail = $('#navRail'), bd = $('#railBackdrop'), open = $('#railToggle');
    if (!rail) return;
    const toggle = (state) => { rail.classList.toggle('is-open', state); if (bd) bd.classList.toggle('is-open', state); };
    if (open) open.addEventListener('click', () => toggle(true));
    if (bd) bd.addEventListener('click', () => toggle(false));
    $$('.rail-tree__root-link').forEach((link) => {
      link.addEventListener('click', (e) => e.stopPropagation());
    });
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
  // Hàm khởi tạo banner xếp thẻ
  // Công dụng: Kế thừa cách luân phiên DOM của SKT Gaming Store để vòng lặp liền mạch và vẫn giữ nguyên ảnh ichiE.
  function initHeroSlider() {
    const root = $('#heroSlider'), track = $('#heroTrack'); if (!root || !track) return;
    const slides = $$('.hero-slider__slide', track); const total = slides.length; if (!total) return;
    const dotsWrap = $('#heroDots'); if (!dotsWrap) return;
    dotsWrap.innerHTML = slides.map((_, i) => `<button data-i="${i}" aria-label="Banner ${i + 1}">${i + 1}</button>`).join('');
    const dots = $$('button', dotsWrap);
    const bg = $('#heroBg'), current = $('#heroCurrent'), progress = $('#heroProgress');
    let locked = false, timer = null;

    // Hàm đồng bộ trạng thái banner đang xem
    // Công dụng: Cập nhật nền, số thứ tự, chấm điều hướng và thanh thời gian sau mỗi lần xoay thẻ.
    function updateHero() {
      const active = track.firstElementChild; if (!active) return;
      const index = Number(active.dataset.bannerIndex || 0);
      const src = active.querySelector('img')?.getAttribute('src');
      if (bg && src) bg.style.backgroundImage = `url("${src}")`;
      if (current) current.textContent = String(index + 1).padStart(2, '0');
      dots.forEach((dot, dotIndex) => dot.classList.toggle('is-active', dotIndex === index));
      Array.from(track.children).forEach((slide, position) => slide.setAttribute('aria-hidden', position === 0 ? 'false' : 'true'));
      if (progress) {
        progress.classList.remove('is-running');
        void progress.offsetWidth;
        progress.classList.add('is-running');
      }
    }

    // Hàm xoay banner tới hoặc lui một bước
    // Công dụng: Di chuyển node đầu/cuối thay vì kéo cả track nên điểm nối vòng không bị giật.
    function rotate(direction) {
      if (locked) return;
      locked = true;
      root.classList.add('is-switching');
      if (direction > 0) track.appendChild(track.firstElementChild);
      else track.insertBefore(track.lastElementChild, track.firstElementChild);
      updateHero();
      setTimeout(() => { locked = false; root.classList.remove('is-switching'); }, 620);
    }

    function goTo(index) {
      let guard = total;
      while (Number(track.firstElementChild?.dataset.bannerIndex) !== index && guard > 0) {
        track.appendChild(track.firstElementChild);
        guard--;
      }
      updateHero();
    }

    function stop() { clearInterval(timer); timer = null; root.classList.add('is-paused'); }
    function start() {
      if (prefersReducedMotion() || timer) return;
      root.classList.remove('is-paused');
      timer = setInterval(() => rotate(1), 4300);
    }
    function reset() { stop(); start(); }

    $('#heroNext')?.addEventListener('click', () => { rotate(1); reset(); });
    $('#heroPrev')?.addEventListener('click', () => { rotate(-1); reset(); });
    dotsWrap.addEventListener('click', (event) => {
      const button = event.target.closest('button'); if (!button) return;
      goTo(Number(button.dataset.i)); reset();
    });
    track.addEventListener('click', (event) => {
      const preview = event.target.closest('.hero-slider__slide');
      if (!preview || preview === track.firstElementChild) return;
      goTo(Number(preview.dataset.bannerIndex)); reset();
    });
    root.addEventListener('mouseenter', stop);
    root.addEventListener('mouseleave', start);
    root.addEventListener('focusin', stop);
    root.addEventListener('focusout', start);
    updateHero(); start();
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

    const isHomePage = document.body.classList.contains('home-page');
    const isAboutPage = Boolean($('.about-page'));
    if (isHomePage) {
      // nav-rail KHÔNG dùng AOS — tránh AOS chèn transform xung đột với drawer mobile
      setAos('.trust-bar', 'fade-up', 0);
      setAos('.home-quick-card', 'fade-up', 70);
      setAos('.main .section__head, .sale-box__head', 'fade-up', 0);
      setAos('.series-item', 'fade-up', 65);
      setAos('.sale-box .product-card:not([data-sale-clone])', 'fade-up', 70);
      setAos('#newGrid .product-card', 'fade-up', 70);
      setAos('.partner-chip', 'fade-up', 60);
    } else {
      // nav-rail KHÔNG dùng AOS — tránh AOS chèn transform xung đột với drawer mobile
      setAos('.main > section', 'fade-up', 90);
      setAos('.site-footer__top > *', 'fade-up', 80);

      // Reveal hạt mịn theo từng trang — stagger từng thẻ/dòng cho cảm giác sang trọng khi cuộn.
      // (đều là phần tử "lá" nằm trong section -> tạo hiệu ứng đổ tầng, không phá layout)
      setAos('.products-page__head, .product-filter-card', 'fade-up', 0);
      setAos('.catalog-card', 'fade-up', 55);
      setAos('.cart-page-item', 'fade-up', 60);
      setAos('.cart-mini-card', 'fade-up', 55);
      setAos('.coupon-box, .summary-card, .cart-trust, .ship-progress', 'fade-left', 60);
      setAos('.checkout-card', 'fade-up', 70);
      setAos('.shipping-option, .payment-option', 'fade-up', 55);
      setAos('.checkout-summary__card', 'fade-left', 0);
      setAos('.related-grid .product-card, .related-carousel .product-card', 'fade-up', 55);
      setAos('.review-card', 'fade-up', 55);
      setAos('.order-history-card', 'fade-up', 65);
      setAos('.order-product-line', 'fade-up', 55);
      setAos('.payment-summary, .order-products, .order-shipping-info', 'fade-up', 70);
      setAos('.order-success-summary, .order-tracker, .order-success-banner', 'fade-up', 70);
      setAos('.account-stat-card', 'zoom-in', 60);
      setAos('.account-panel, .account-card, .account-menu, .account-menu--tabs', 'fade-up', 65);
      setAos('.contact-info-card a, .contact-support-card > div', 'fade-up', 55);
      setAos('.setup-card', 'fade-up', 45);
      setAos('.setups-filter__btn', 'zoom-in', 40);

      if (isAboutPage) {
        setAos('.about-stats article', 'fade-up', 70);
        setAos('.about-info-card', 'fade-up', 90);
        setAos('.about-value-card', 'fade-up', 90);
        setAos('.team-card, .about-team-card--photo, .about-team-card', 'fade-up', 90);
        setAos('.about-cta', 'zoom-in', 0);
      }
    }

    if (window.AOS) {
      window.AOS.init({
        duration: isAboutPage ? 920 : (isHomePage ? 560 : 720),
        easing: 'ease-out-cubic',
        once: !isAboutPage,
        offset: isAboutPage ? 70 : 80,
        mirror: isAboutPage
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
    const step = () => { const c = track.querySelector('.product-card') || track.querySelector('.card'); return c ? c.offsetWidth + 20 : 300; };

    // Hàm nhân đôi item sale
    // Công dụng: Tạo đường ray đủ dài để carousel tự chạy vòng lặp vô tận mà không giật về đầu.
    function prepareInfiniteTrack() {
      if (track.dataset.loopReady === 'true') return;
      const items = Array.from(track.children);
      items.forEach((item) => {
        const clone = item.cloneNode(true);
        clone.setAttribute('aria-hidden', 'true');
        clone.dataset.saleClone = 'true';
        track.appendChild(clone);
      });
      track.dataset.loopReady = 'true';
    }

    // Hàm giữ vị trí trong nửa đầu track
    // Công dụng: Khi đã chạy hết bộ sản phẩm gốc, lùi scrollLeft đúng một vòng để mắt nhìn vẫn liền mạch.
    function normalizeLoop() {
      const loopWidth = track.scrollWidth / 2;
      if (!loopWidth) return;
      if (track.scrollLeft >= loopWidth) track.scrollLeft -= loopWidth;
      if (track.scrollLeft < 0) track.scrollLeft += loopWidth;
    }

    prepareInfiniteTrack();
    $('#dealNext')?.addEventListener('click', () => {
      normalizeLoop();
      track.scrollBy({ left: step(), behavior: 'smooth' });
    });
    $('#dealPrev')?.addEventListener('click', () => {
      normalizeLoop();
      track.scrollBy({ left: -step(), behavior: 'smooth' });
    });

    if (prefersReducedMotion()) return;
    let last = performance.now(), frame = 0, paused = false, manualPauseUntil = 0;
    const speed = 78;

    // Hàm chạy carousel sale theo thời gian thực
    // Công dụng: Giữ tốc độ ổn định trên mọi màn hình và nối vòng bằng requestAnimationFrame.
    function animate(now) {
      const delta = Math.min(now - last, 48);
      last = now;
      if (!paused && now >= manualPauseUntil && !document.hidden) {
        track.scrollLeft += (delta / 1000) * speed;
        normalizeLoop();
      }
      frame = requestAnimationFrame(animate);
    }

    const pauseTemporarily = () => { manualPauseUntil = performance.now() + 900; };
    $('#dealNext')?.addEventListener('click', pauseTemporarily);
    $('#dealPrev')?.addEventListener('click', pauseTemporarily);
    track.addEventListener('mouseenter', () => { paused = true; });
    track.addEventListener('mouseleave', () => { paused = false; last = performance.now(); });
    track.addEventListener('focusin', () => { paused = true; });
    track.addEventListener('focusout', () => { paused = false; last = performance.now(); });
    frame = requestAnimationFrame(animate);
    window.addEventListener('pagehide', () => cancelAnimationFrame(frame), { once: true });
  }

  /* ---------- Search suggestions ---------- */
  // Lớp phủ tìm kiếm trượt từ trên xuống (kiểu SKT shop): mở bằng mọi nút [data-open-search], đóng bằng nút X / nền mờ / Esc
  function initSearch() {
    const overlay = $('#searchOverlay'), input = $('#searchInput'); if (!overlay) return;
    let lastTrigger = null;
    const open = (trigger) => {
      lastTrigger = trigger || null;
      overlay.classList.add('is-open');
      overlay.setAttribute('aria-hidden', 'false');
      document.body.classList.add('is-search-open');
      setTimeout(() => input?.focus(), prefersReducedMotion() ? 0 : 320);
    };
    const close = () => {
      if (!overlay.classList.contains('is-open')) return;
      overlay.classList.remove('is-open');
      overlay.setAttribute('aria-hidden', 'true');
      document.body.classList.remove('is-search-open');
      lastTrigger?.focus();
    };
    document.addEventListener('click', (e) => {
      const trigger = e.target.closest('[data-open-search]');
      if (trigger) { e.preventDefault(); open(trigger); }
    });
    $('#closeSearchBtn')?.addEventListener('click', close);
    $('#searchBackdrop')?.addEventListener('click', close);
    document.addEventListener('keydown', (e) => {
      if (e.key === 'Escape') close();
      // Phím tắt "/" mở tìm kiếm khi không đang gõ trong ô nhập nào
      if (e.key === '/' && !overlay.classList.contains('is-open') && !/^(INPUT|TEXTAREA|SELECT)$/.test(document.activeElement?.tagName || '')) { e.preventDefault(); open(null); }
    });
  }

  /* ---------- Back to top (chèn động, dùng chung mọi trang) ---------- */
  function initBackToTop() {
    const btn = document.createElement('button');
    btn.className = 'back-to-top';
    btn.id = 'backToTop';
    btn.setAttribute('aria-label', 'Lên đầu trang');
    btn.innerHTML = '<i class="fa-solid fa-chevron-up"></i>';
    document.body.appendChild(btn);
    const onScroll = () => btn.classList.toggle('is-show', window.scrollY > 500);
    window.addEventListener('scroll', onScroll, { passive: true });
    onScroll();
    btn.addEventListener('click', () => window.scrollTo({ top: 0, behavior: 'smooth' }));
  }

  /* #region PRODUCT-DETAIL */
  // Hàm dựng dải sao theo điểm đánh giá
  // Công dụng: Render sao đầy/nửa/rỗng cho đúng số điểm thực của sản phẩm
  function ratingStars(rating) {
    const full = Math.floor(rating);
    const half = rating - full >= 0.5;
    return '<i class="fa-solid fa-star"></i>'.repeat(full)
      + (half ? '<i class="fa-solid fa-star-half-stroke"></i>' : '')
      + '<i class="fa-regular fa-star"></i>'.repeat(Math.max(0, 5 - full - (half ? 1 : 0)));
  }

  // Hàm lấy tên grade đầy đủ
  // Công dụng: Đổi mã grade ngắn thành nhãn dễ đọc cho khách
  function getGradeLabel(grade) {
    const labels = {
      rg: 'Real Grade (RG)', mg: 'Master Grade (MG)', hg: 'High Grade (HG)',
      pg: 'Perfect Grade (PG)', sd: 'Super Deformed (SD)', dx: 'DX Henshin (Tokusatsu)',
      figure: 'Figure sơn sẵn', 'model-kit': 'Model kit lắp ráp'
    };
    return labels[grade] || 'Model kit lắp ráp';
  }

  // Hàm đoán chất liệu theo danh mục
  // Công dụng: Cung cấp thông số chất liệu hợp lý cho bảng thông số kỹ thuật
  function getMaterialLabel(category) {
    const labels = {
      gundam: 'Nhựa PS / ABS', 'model-kit': 'Nhựa PS / ABS / PE',
      figure: 'PVC / ABS (sơn sẵn)', tokusatsu: 'ABS + linh kiện điện tử (đèn/âm thanh)',
      accessory: 'Nhựa & phụ kiện kim loại'
    };
    return labels[category] || 'Nhựa cao cấp';
  }

  // Hàm khởi tạo trang chi tiết sản phẩm
  // Công dụng: Render động sản phẩm theo ?slug=, dựng gallery/thông số/tabs/đánh giá/sản phẩm tương tự và gắn tương tác
  function initProductDetail() {
    const root = $('#detailProduct'); if (!root) return;
    const list = D.products || [];
    if (!list.length) return;

    const slug = new URLSearchParams(location.search).get('slug');
    const found = list.findIndex((p) => p.slug === slug);
    const index = found >= 0 ? found : 0;
    const product = list[index];

    // Thông tin suy luận từ data (tái dùng helper của trang sản phẩm)
    const grade = getProductGrade(product);
    const scale = getProductScale(product);
    const catLabel = getProductCategoryLabel(product.category);
    const isPreorder = /pre-?order|\bdx\b/i.test(product.name);
    const onSale = isCatalogSale(product, index);
    const oldPrice = onSale ? Math.round(product.price * 1.15) : 0;
    const saving = onSale ? oldPrice - product.price : 0;
    const reviewCount = Math.max(12, Math.round(product.stock * 3 + product.stars * 9));
    const folder = product.img.replace(/\d+\.[a-z]+$/i, '');
    const ext = (product.img.match(/\.[a-z]+$/i) || ['.jpg'])[0];

    const variants = product.category === 'figure' ? ['Bản tiêu chuẩn', 'Bản giới hạn']
      : product.category === 'tokusatsu' ? ['Standard', 'Special Set']
        : ['Standard', 'Ver.Ka', 'Clear'];

    const state = { qty: 1, variant: variants[0], img: product.img };
    document.title = product.name + ' - ichiE Shop';

    // ----- Breadcrumb -----
    $('#detailCrumb').innerHTML = `
      <a href="index.html">Trang chủ</a>
      <i class="fa-solid fa-chevron-right"></i>
      <a href="products.html?cat=${product.category}">${catLabel}</a>
      <i class="fa-solid fa-chevron-right"></i>
      <span>${product.name}</span>`;

    // ----- Gallery: carousel ảnh (slide track + mũi tên + thumbnail đồng bộ) -----
    const galleryBadge = onSale ? '<span class="product-detail__sale badge badge--sale">-15%</span>'
      : isPreorder ? '<span class="product-detail__sale badge badge--preorder">Pre-order</span>' : '';
    $('#detailGallery').innerHTML = `
      ${galleryBadge}
      <button class="product-detail__zoom js-detail-zoom" type="button" aria-label="Phóng to ảnh"><i class="fa-solid fa-magnifying-glass-plus"></i></button>
      <div class="product-detail__image">
        <div class="product-detail__track" id="detailTrack">
          <div class="product-detail__slide"><img src="${product.img}" alt="${product.name}"></div>
        </div>
        <button class="product-detail__gnav product-detail__gnav--prev" id="galleryPrev" type="button" aria-label="Ảnh trước"><i class="fa-solid fa-chevron-left"></i></button>
        <button class="product-detail__gnav product-detail__gnav--next" id="galleryNext" type="button" aria-label="Ảnh sau"><i class="fa-solid fa-chevron-right"></i></button>
      </div>
      <div class="product-detail__thumbs" id="detailThumbs" aria-label="Ảnh sản phẩm"></div>`;

    // Dò các ảnh thực có trong thư mục rồi dựng carousel (tránh slide rỗng / ảnh vỡ)
    const candidates = [1, 2, 3, 4].map((n) => `${folder}${n}${ext}`);
    const probe = (src) => new Promise((res) => { const im = new Image(); im.onload = () => res(src); im.onerror = () => res(null); im.src = src; });
    Promise.all(candidates.map(probe)).then((res) => {
      const imgs = res.filter(Boolean);
      buildGallery(imgs.length ? imgs : [product.img]);
    });

    // Hàm dựng gallery dạng carousel vòng lặp vô tận
    // Công dụng: Clone ảnh đầu/cuối để trượt 1→2→3→1 liền mạch cùng 1 chiều (không tua ngược), kèm auto-play + đồng bộ thumbnail
    function buildGallery(imgs) {
      const track = $('#detailTrack'), thumbsBox = $('#detailThumbs');
      const real = imgs.length;
      thumbsBox.innerHTML = imgs.map((src, i) => `
        <button class="product-detail__thumb${i === 0 ? ' is-active' : ''}" type="button" data-i="${i}" aria-label="Ảnh ${i + 1}">
          <img src="${src}" alt="${product.name} ảnh ${i + 1}">
        </button>`).join('');

      // Một ảnh: không cần carousel
      if (real <= 1) {
        track.innerHTML = `<div class="product-detail__slide"><img src="${imgs[0]}" alt="${product.name}"></div>`;
        $('#galleryPrev').style.display = 'none';
        $('#galleryNext').style.display = 'none';
        state.img = imgs[0];
        return;
      }

      // [clone ảnh cuối][ảnh 1..n][clone ảnh đầu] để lặp liền mạch
      const order = [imgs[real - 1], ...imgs, imgs[0]];
      track.innerHTML = order.map((src) => `<div class="product-detail__slide"><img src="${src}" alt="${product.name}"></div>`).join('');

      const DUR = 500;
      let cur = 1, animating = false;
      const setX = (anim) => {
        track.style.transition = anim ? `transform ${DUR}ms ease` : 'none';
        track.style.transform = `translateX(${-cur * 100}%)`;
      };
      const realIndex = () => (cur - 1 + real) % real;
      const sync = () => {
        const a = realIndex();
        $$('.product-detail__thumb', thumbsBox).forEach((t, k) => t.classList.toggle('is-active', k === a));
        state.img = imgs[a];
      };
      // Trượt tới vị trí (gồm cả slide clone); xong thì "nhảy thầm" về slide thực để lặp vô tận.
      // Dùng setTimeout thay transitionend để không bị kẹt khi tab nền/animation bị throttle.
      const slideTo = (target) => {
        if (animating) return;
        animating = true;
        cur = target;
        setX(true);
        sync();
        window.setTimeout(() => {
          if (cur === real + 1) { cur = 1; setX(false); }   // qua clone-đầu → về ảnh 1
          else if (cur === 0) { cur = real; setX(false); }  // qua clone-cuối → về ảnh n
          animating = false;
        }, DUR + 30);
      };
      const next = () => slideTo(cur + 1);
      const prev = () => slideTo(cur - 1);
      const goTo = (i) => { if (i === realIndex()) return; slideTo(i + 1); };

      // Auto-play: trượt liên tục phải→trái, dừng khi hover
      let timer = null;
      function stop() { window.clearInterval(timer); }
      const start = () => { stop(); timer = window.setInterval(next, 4000); };

      $('#galleryPrev').style.display = '';
      $('#galleryNext').style.display = '';
      $('#galleryNext').addEventListener('click', () => { next(); start(); });
      $('#galleryPrev').addEventListener('click', () => { prev(); start(); });
      thumbsBox.addEventListener('click', (e) => { const t = e.target.closest('.product-detail__thumb'); if (t) { goTo(+t.dataset.i); start(); } });
      const gallery = $('.product-detail__gallery');
      gallery.addEventListener('mouseenter', stop);
      gallery.addEventListener('mouseleave', start);

      setX(false); sync(); start();
    }

    // ----- Panel thông tin & mua hàng -----
    const stockHtml = isPreorder
      ? '<span class="product-detail__stock product-detail__stock--pre"><i class="fa-solid fa-box-open"></i> Pre-order · đặt cọc giữ hàng</span>'
      : product.stock > 0
        ? `<span class="product-detail__stock"><i class="fa-regular fa-circle-check"></i> Còn hàng (${product.stock})</span>`
        : '<span class="product-detail__stock product-detail__stock--out"><i class="fa-regular fa-circle-xmark"></i> Tạm hết hàng</span>';
    $('#detailPanel').innerHTML = `
      <span class="product-detail__brand">${product.brand || 'ichiE'}</span>
      <h1>${product.name}</h1>
      <p class="product-detail__desc">${catLabel} · ${getGradeLabel(grade)}${scale !== 'non-scale' ? ' · tỉ lệ ' + scale : ''}.</p>
      <div class="product-detail__meta">
        <span class="product-detail__stars">${ratingStars(product.stars)}</span>
        <span>${product.stars.toFixed(1)} · ${reviewCount} đánh giá</span>
        ${stockHtml}
      </div>
      <div class="product-detail__price-row">
        <strong>${vnd(product.price)}</strong>
        ${onSale ? `<del>${vnd(oldPrice)}</del>` : ''}
      </div>
      ${onSale ? `<span class="product-detail__saving"><i class="fa-solid fa-tag"></i> Tiết kiệm ${vnd(saving)}</span>` : ''}
      <div class="product-detail__specs">
        <span><i class="fa-solid fa-layer-group"></i> ${getGradeLabel(grade)}</span>
        <span><i class="fa-solid fa-expand"></i> ${scale !== 'non-scale' ? 'Tỉ lệ ' + scale : 'Non-scale'}</span>
        <span><i class="fa-solid fa-cubes"></i> ${catLabel}</span>
        <span><i class="fa-solid fa-certificate"></i> Hàng chính hãng</span>
      </div>
      <div class="product-detail__variants">
        <span>Phiên bản:</span>
        ${variants.map((v, i) => `<button class="detail-variant${i === 0 ? ' is-active' : ''}" type="button" data-variant="${v}">${v}</button>`).join('')}
      </div>
      <div class="product-detail__buy-row">
        <div class="qty-control" aria-label="Số lượng">
          <button class="detail-qty-btn" type="button" data-step="-1" aria-label="Giảm số lượng">-</button>
          <span id="detailQty">1</span>
          <button class="detail-qty-btn" type="button" data-step="1" aria-label="Tăng số lượng">+</button>
        </div>
        <button class="btn btn--primary product-detail__cart js-detail-add" type="button"><i class="fa-solid fa-cart-plus"></i> Thêm vào giỏ</button>
      </div>
      <button class="btn btn--outline btn--block product-detail__buy-now js-detail-buy" type="button"><i class="fa-solid fa-bolt"></i> Mua ngay</button>
      <div class="product-detail__policies">
        <span><i class="fa-solid fa-truck-fast"></i> Freeship đơn 500K+</span>
        <span><i class="fa-solid fa-certificate"></i> Chính hãng 100%</span>
        <span><i class="fa-solid fa-rotate"></i> Đổi trả 7 ngày</span>
      </div>`;

    // ----- Tab: Mô tả chi tiết -----
    $('#detailDesc').innerHTML = `
      <p><strong>${product.name}</strong> là ${getGradeLabel(grade).toLowerCase()} thuộc thương hiệu <strong>${product.brand}</strong>, nằm trong dòng ${catLabel.toLowerCase()} được giới sưu tầm đánh giá ${product.stars.toFixed(1)}/5.</p>
      <ul class="detail-desc__list">
        <li><i class="fa-solid fa-check"></i> Khớp đa điểm, tạo dáng linh hoạt, chi tiết khuôn sắc nét.</li>
        <li><i class="fa-solid fa-check"></i> Màu sắc tách chi tiết, hạn chế sơn dặm khi lắp ráp.</li>
        <li><i class="fa-solid fa-check"></i> Hộp & linh kiện nguyên seal, nhập khẩu chính hãng từ Nhật Bản.</li>
        <li><i class="fa-solid fa-check"></i> Phù hợp cho cả người mới và modeler lâu năm trưng bày bộ sưu tập.</li>
      </ul>`;

    // ----- Tab: Thông số kỹ thuật -----
    const specRows = [
      ['Thương hiệu', product.brand],
      ['Danh mục', catLabel],
      ['Grade', getGradeLabel(grade)],
      ['Tỉ lệ', scale !== 'non-scale' ? scale : 'Non-scale'],
      ['Chất liệu', getMaterialLabel(product.category)],
      ['Tình trạng', isPreorder ? 'Pre-order' : product.stock > 0 ? 'Còn hàng' : 'Tạm hết hàng'],
      ['Mã sản phẩm', product.slug.toUpperCase().slice(-14)],
      ['Xuất xứ', 'Nhật Bản']
    ];
    $('#detailSpec').innerHTML = `<table class="spec-table"><tbody>${specRows.map(([k, v]) => `<tr><th>${k}</th><td>${v}</td></tr>`).join('')}</tbody></table>`;

    // ----- Tab: Đánh giá (tổng quan + thanh phân phối + form) -----
    const five = Math.min(96, Math.round(product.stars / 5 * 100));
    const four = Math.round((100 - five) * 0.62);
    const three = Math.round((100 - five - four) * 0.7);
    const two = Math.round((100 - five - four - three) * 0.6);
    const one = Math.max(0, 100 - five - four - three - two);
    const dist = [five, four, three, two, one];
    $('#detailReviewCount').textContent = reviewCount;
    $('#detailReview').innerHTML = `
      <div class="review-summary">
        <div class="review-summary__score">
          <strong>${product.stars.toFixed(1)}</strong>
          <div class="review-summary__stars">${ratingStars(product.stars)}</div>
          <span>${reviewCount} đánh giá</span>
        </div>
        <div class="review-summary__bars">
          ${[5, 4, 3, 2, 1].map((s, i) => `
            <div class="review-bar"><span>${s} sao</span><div class="review-bar__track"><i style="width:${dist[i]}%"></i></div><em>${dist[i]}%</em></div>`).join('')}
        </div>
      </div>
      <div class="review-grid" id="reviewList">
        <article class="review-card">
          <span class="review-card__avatar">NH</span>
          <div>
            <h3>Nguyễn Huy</h3>
            <div class="review-card__stars">${ratingStars(5)}</div>
            <p>Chi tiết sắc nét, khớp cứng cáp. Build xong ${product.name} rất hài lòng với độ vững của mô hình.</p>
          </div>
        </article>
        <article class="review-card">
          <span class="review-card__avatar">AT</span>
          <div>
            <h3>Anh Tuấn</h3>
            <div class="review-card__stars">${ratingStars(4.5)}</div>
            <p>Shop đóng gói rất kỹ, box không móp méo. Giao hàng nhanh, hàng chính hãng nguyên seal.</p>
          </div>
        </article>
      </div>
      <div class="review-write">
        <h3><i class="fa-solid fa-pen"></i> Viết bình luận của bạn</h3>
        <input type="text" id="reviewName" class="review-write__name" placeholder="Tên của bạn (vd: Minh Quân)" maxlength="40">
        <div class="review-write__stars">
          <span>Đánh giá:</span>
          <div class="review-card__picker" id="detailStarPicker" role="radiogroup" aria-label="Chấm sao">
            ${[1, 2, 3, 4, 5].map((n) => `<i class="fa-regular fa-star" data-val="${n}" role="radio" aria-label="${n} sao"></i>`).join('')}
          </div>
        </div>
        <textarea id="reviewText" class="review-write__text" rows="3" placeholder="Chia sẻ cảm nhận của bạn về ${catLabel.toLowerCase()} này..."></textarea>
        <button class="btn btn--primary js-detail-review" type="button"><i class="fa-solid fa-paper-plane"></i> Gửi bình luận</button>
        <p class="review-write__msg" id="reviewMsg" role="status"></p>
      </div>`;

    // ----- Sản phẩm tương tự (ưu tiên cùng danh mục, lấy nhiều để trượt carousel) -----
    let related = list.filter((p) => p.category === product.category && p.slug !== product.slug);
    if (related.length < 6) {
      const extra = list.filter((p) => p.slug !== product.slug && !related.includes(p));
      related = related.concat(extra);
    }
    related = related.slice(0, 12);
    $('#relatedGrid').innerHTML = related.map((p, index) => {
      const href = productDetailLink(p);
      return `
      <article class="product-card catalog-card ${catalogCardStateClass(p, index)}" data-detail-href="${href}">
        <div class="product-card__media">
          <a class="catalog-card__link product-card__media-link" href="${href}" aria-label="Xem chi tiết ${p.name}">
            ${getCatalogBadge(p, index)}
            <img class="product-card__image" src="${p.img}" alt="${p.name}">
          </a>
          ${cardQuickActions(href, p.name)}
        </div>
        <div class="product-card__body">
          <div class="product-card__meta">
            <span class="product-card__brand">${p.brand}</span>
            <span>${getProductCategoryLabel(p.category)} · ${getProductScale(p)}</span>
          </div>
          <a class="catalog-card__link product-card__title-link" href="${href}"><h3 class="product-card__title">${p.name}</h3></a>
          <div class="product-card__rating"><i class="fa-solid fa-star"></i> <span>${p.stars.toFixed(1)}</span></div>
          <div class="product-card__actions">
            <div class="product-card__price">
              <span class="product-card__price-current">${vnd(p.price)}</span>
            </div>
            <button class="product-card__add product-card__add--circle js-add" type="button" aria-label="Thêm vào giỏ"><i class="fa-solid fa-cart-plus"></i></button>
          </div>
        </div>
      </article>`;
    }).join('');

    // ----- Lightbox phóng ảnh -----
    function openLightbox(src) {
      const box = $('#detailLightbox'); if (!box) return;
      const img = $('#lightboxImg'); if (img) img.src = src;
      box.classList.add('is-open');
      box.setAttribute('aria-hidden', 'false');
    }
    function closeLightbox() {
      const box = $('#detailLightbox'); if (!box) return;
      box.classList.remove('is-open');
      box.setAttribute('aria-hidden', 'true');
    }

    // ----- Zoom ảnh chính (thumbnail & mũi tên đã xử lý trong buildGallery) -----
    $('#detailGallery').addEventListener('click', (e) => {
      if (e.target.closest('.js-detail-zoom')) openLightbox(state.img);
    });

    // ----- Tương tác panel: phiên bản, số lượng, thêm giỏ, mua ngay -----
    const panel = $('#detailPanel');
    const buildItem = () => ({ name: product.name, price: product.price, img: state.img, variant: state.variant, slug: product.slug });
    panel.addEventListener('click', (e) => {
      const variant = e.target.closest('.detail-variant');
      if (variant) {
        $$('.detail-variant', panel).forEach((b) => b.classList.remove('is-active'));
        variant.classList.add('is-active');
        state.variant = variant.dataset.variant || variants[0];
        return;
      }
      const step = e.target.closest('.detail-qty-btn');
      if (step) {
        state.qty = Math.max(1, state.qty + (+step.dataset.step || 0));
        $('#detailQty').textContent = state.qty;
        return;
      }
      if (e.target.closest('.js-detail-add')) {
        for (let i = 0; i < state.qty; i++) addToCart(buildItem());
        flyToCart(e.target.closest('.js-detail-add'), openCart);
        return;
      }
      if (e.target.closest('.js-detail-buy')) {
        for (let i = 0; i < state.qty; i++) addToCart(buildItem());
        window.location.href = 'checkout.html';
      }
    });

    // ----- Tabs mô tả / thông số / đánh giá -----
    const tabs = $('#detailTabs');
    tabs.addEventListener('click', (e) => {
      const btn = e.target.closest('.detail-tabs__btn'); if (!btn) return;
      const key = btn.dataset.tab;
      $$('.detail-tabs__btn', tabs).forEach((b) => b.classList.toggle('is-active', b === btn));
      $$('.detail-tabs__panel', tabs).forEach((p) => p.classList.toggle('is-active', p.dataset.tab === key));
    });

    // ----- Bộ chọn sao + viết bình luận thật -----
    const review = $('#detailReview');
    let pickedRating = 0;
    let liveCount = reviewCount;
    review.addEventListener('click', (e) => {
      const star = e.target.closest('#detailStarPicker i');
      if (star) {
        pickedRating = +star.dataset.val;
        $$('#detailStarPicker i').forEach((s) => {
          s.className = +s.dataset.val <= pickedRating ? 'fa-solid fa-star' : 'fa-regular fa-star';
        });
        return;
      }
      if (!e.target.closest('.js-detail-review')) return;

      const msg = $('#reviewMsg');
      const name = ($('#reviewName').value || '').trim() || 'Khách ichiE';
      const text = ($('#reviewText').value || '').trim();
      if (!pickedRating) { msg.textContent = 'Bạn hãy chọn số sao trước nhé.'; msg.className = 'review-write__msg is-err'; return; }
      if (!text) { msg.textContent = 'Bạn hãy nhập nội dung bình luận.'; msg.className = 'review-write__msg is-err'; return; }

      const initials = name.split(/\s+/).filter(Boolean).slice(-2).map((w) => w[0]).join('').toUpperCase().slice(0, 2) || 'K';
      const card = document.createElement('article');
      card.className = 'review-card review-card--mine';
      card.innerHTML = `
        <span class="review-card__avatar">${escapeHtml(initials)}</span>
        <div>
          <h3>${escapeHtml(name)} <span class="review-card__tag">Bình luận của bạn</span></h3>
          <div class="review-card__stars">${ratingStars(pickedRating)}</div>
          <p>${escapeHtml(text)}</p>
        </div>`;
      $('#reviewList').prepend(card);

      liveCount += 1;
      $('#detailReviewCount').textContent = liveCount;
      $('#reviewName').value = '';
      $('#reviewText').value = '';
      pickedRating = 0;
      $$('#detailStarPicker i').forEach((s) => { s.className = 'fa-regular fa-star'; });
      msg.textContent = 'Cảm ơn bạn! Bình luận đã được đăng.';
      msg.className = 'review-write__msg is-ok';
    });

    // ----- Đóng lightbox -----
    $('#detailLightbox')?.addEventListener('click', (e) => {
      if (e.target.id === 'detailLightbox' || e.target.closest('.lightbox__close')) closeLightbox();
    });
    document.addEventListener('keydown', (e) => { if (e.key === 'Escape') closeLightbox(); });

    // ----- Carousel sản phẩm tương tự (trượt prev/next) -----
    const relCar = $('#relatedGrid');
    const relStep = () => { const c = relCar.querySelector('.product-card') || relCar.querySelector('.card'); return c ? c.offsetWidth + 20 : 320; };
    $('#relatedNext')?.addEventListener('click', () => relCar.scrollBy({ left: relStep(), behavior: 'smooth' }));
    $('#relatedPrev')?.addEventListener('click', () => relCar.scrollBy({ left: -relStep(), behavior: 'smooth' }));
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
    const href = productDetailLink(item);
    return `
      <article class="cart-page-item" data-index="${index}">
        <a class="cart-page-item__media" href="${href}" aria-label="Xem chi tiết ${item.name}">
          ${badge}
          <img src="${item.img}" alt="${item.name}">
        </a>
        <div class="cart-page-item__info">
          <span class="cart-page-item__brand">${item.brand}</span>
          <a class="cart-page-item__link" href="${href}"><h3 class="cart-page-item__name">${item.name}</h3></a>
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
  // Hàm khởi tạo tab trang cá nhân
  // Công dụng: Chuyển nhanh giữa tổng quan, thông tin, đơn hàng, địa chỉ, wishlist và đổi mật khẩu
  function initProfileAccount() {
    const tabs = $('#profileTabs');
    if (!tabs) return;

    const buttons = $$('[data-profile-tab]', tabs);
    const panels = $$('[data-profile-panel]', tabs);

    const openProfilePanel = (key) => {
      buttons.forEach((button) => {
        button.classList.toggle('is-active', button.dataset.profileTab === key);
      });
      panels.forEach((panel) => {
        panel.classList.toggle('is-active', panel.dataset.profilePanel === key);
      });
      if (window.AOS) window.AOS.refresh();
    };

    tabs.addEventListener('click', (e) => {
      const tabButton = e.target.closest('[data-profile-tab]');
      const jumpButton = e.target.closest('[data-profile-jump]');
      if (!tabButton && !jumpButton) return;
      openProfilePanel((tabButton || jumpButton).dataset.profileTab || jumpButton.dataset.profileJump);
    });
  }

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

  /* #region PRODUCTS-PAGE */
  const PRODUCT_PAGE_SIZE = 6;
  let productPageState = {
    category: 'all',
    brand: 'all',
    tag: 'all',
    search: '',
    grade: 'all',
    scale: 'all',
    price: 'all',
    sort: 'newest',
    page: 1
  };

  // Hàm chuẩn hóa chuỗi tìm kiếm sản phẩm
  // Công dụng: So sánh brand, tên và query không phân biệt dấu/khoảng trắng
  function normalizeQuery(value) {
    return String(value || '')
      .toLowerCase()
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '')
      .replace(/[^a-z0-9]+/g, ' ')
      .trim();
  }

  // Hàm áp dụng tham số URL vào bộ lọc sản phẩm
  // Công dụng: Cho các link từ trang chủ/sidebar mở đúng danh mục, brand, tag hoặc từ khóa
  function applyProductQueryParams() {
    if (!$('#productGrid')) return;
    const params = new URLSearchParams(window.location.search);
    const category = params.get('category') || params.get('cat');
    const brand = params.get('brand');
    const tag = params.get('tag');
    const search = params.get('search') || params.get('q');
    const grade = params.get('grade');
    const scale = params.get('scale');
    const price = params.get('price');
    const sort = params.get('sort');

    if (category) productPageState.category = category;
    if (brand) productPageState.brand = brand;
    if (tag) productPageState.tag = tag;
    if (search) productPageState.search = search;
    if (grade) productPageState.grade = grade;
    if (scale) productPageState.scale = scale;
    if (price) productPageState.price = price;
    if (sort) productPageState.sort = sort;

    const tabs = $('#productCategoryTabs');
    if (tabs) {
      $$('button[data-category]', tabs).forEach((button) => {
        button.classList.toggle('is-active', button.dataset.category === productPageState.category);
      });
      if (!$('button.is-active[data-category]', tabs)) {
        $('button[data-category="all"]', tabs)?.classList.add('is-active');
      }
    }
    const gradeSelect = $('#productGrade'); if (gradeSelect) gradeSelect.value = productPageState.grade;
    const scaleSelect = $('#productScale'); if (scaleSelect) scaleSelect.value = productPageState.scale;
    const priceSelect = $('#productPrice'); if (priceSelect) priceSelect.value = productPageState.price;
    const sortSelect = $('#productSort'); if (sortSelect) sortSelect.value = productPageState.sort;
  }

  // Hàm lấy nhãn danh mục sản phẩm
  // Công dụng: Chuyển mã danh mục trong data thành tiếng Việt hiển thị trên giao diện
  function getProductCategoryLabel(category) {
    const labels = {
      gundam: 'Gunpla',
      'model-kit': 'Model kit',
      figure: 'Figure',
      tokusatsu: 'Tokusatsu',
      accessory: 'Phụ kiện'
    };
    return labels[category] || 'Sưu tầm';
  }

  // Hàm đoán grade sản phẩm
  // Công dụng: Suy luận grade từ tên và danh mục để phục vụ bộ lọc sản phẩm
  function getProductGrade(product) {
    const name = (product.name || '').toLowerCase();
    if (/\bmg\b/.test(name)) return 'mg';
    if (/\brg\b/.test(name)) return 'rg';
    if (/\bhg\b/.test(name)) return 'hg';
    if (/\bdx\b/.test(name)) return 'dx';
    if (product.category === 'figure') return 'figure';
    if (product.category === 'model-kit') return 'model-kit';
    return product.category || 'model-kit';
  }

  // Hàm đoán tỉ lệ sản phẩm
  // Công dụng: Lấy tỉ lệ từ tên sản phẩm, nếu không có thì trả về Non-scale
  function getProductScale(product) {
    const name = product.name || '';
    const scale = name.match(/1\/(?:64|100|144)/);
    return scale ? scale[0] : 'non-scale';
  }

  // Hàm lấy nhãn badge sản phẩm
  // Công dụng: Tạo nhãn Mới, Pre-order hoặc giảm giá cho card catalog
  function getCatalogBadge(product, index) {
    const name = (product.name || '').toLowerCase();
    if (name.includes('pre-order') || name.includes('preorder') || name.includes('dx')) {
      return '<span class="product-card__badge badge badge--preorder">Pre-order</span>';
    }
    if (isCatalogSale(product, index)) {
      return '<span class="product-card__badge badge badge--sale">-15%</span>';
    }
    if (index % 4 === 0) {
      return '<span class="product-card__badge badge badge--new">Mới</span>';
    }
    return '';
  }

  // Hàm tạo class trạng thái card catalog
  // Công dụng: Đồng bộ LED, spotlight và trạng thái hàng giữa products.html và trang chủ.
  function catalogCardStateClass(product, index) {
    const name = (product.name || '').toLowerCase();
    if ((product.stock || 0) <= 0) return 'product-card--out';
    if (name.includes('pre-order') || name.includes('preorder') || name.includes('dx')) return 'product-card--preorder';
    if (isCatalogSale(product, index)) return 'product-card--sale';
    if (index % 4 === 0) return 'product-card--new';
    return 'product-card--standard';
  }

  // Hàm kiểm tra sản phẩm đang giảm giá
  // Công dụng: Giữ badge sale và giá cũ đồng bộ với nhau trên card sản phẩm
  function isCatalogSale(product, index) {
    return product.price >= 1800000 && index % 3 === 0;
  }

  // Hàm kiểm tra khoảng giá
  // Công dụng: So sánh giá sản phẩm với lựa chọn trong bộ lọc
  function matchProductPrice(product, priceRange) {
    if (priceRange === 'under-500') return product.price < 500000;
    if (priceRange === '500-1500') return product.price >= 500000 && product.price <= 1500000;
    if (priceRange === 'over-1500') return product.price > 1500000;
    return true;
  }

  // Hàm lọc và sắp xếp sản phẩm
  // Công dụng: Gom các điều kiện hiện tại rồi trả về danh sách đúng với bộ lọc
  function getFilteredProducts() {
    const products = (D.products || []).filter((product) => {
      const categoryOk = productPageState.category === 'all' || product.category === productPageState.category;
      const brandOk = productPageState.brand === 'all' || normalizeQuery(product.brand).includes(normalizeQuery(productPageState.brand));
      const searchText = `${product.name || ''} ${product.brand || ''} ${product.category || ''}`;
      const searchOk = !productPageState.search || normalizeQuery(searchText).includes(normalizeQuery(productPageState.search));
      const tagKey = normalizeQuery(`${product.name || ''} ${product.tag || ''} ${product.group || ''}`);
      const preorderOk = productPageState.tag !== 'preorder' || tagKey.includes('preorder') || tagKey.includes('pre order') || tagKey.includes('dx');
      const saleOk = productPageState.tag !== 'sale' || isCatalogSale(product, D.products.indexOf(product));
      const tagOk = productPageState.tag === 'all' || preorderOk && saleOk;
      const gradeOk = productPageState.grade === 'all' || getProductGrade(product) === productPageState.grade;
      const scaleOk = productPageState.scale === 'all' || getProductScale(product) === productPageState.scale;
      const priceOk = matchProductPrice(product, productPageState.price);
      return categoryOk && brandOk && searchOk && tagOk && gradeOk && scaleOk && priceOk;
    });

    if (productPageState.sort === 'price-asc') return products.sort((a, b) => a.price - b.price);
    if (productPageState.sort === 'price-desc') return products.sort((a, b) => b.price - a.price);
    if (productPageState.sort === 'rating') return products.sort((a, b) => b.stars - a.stars);
    return products;
  }

  // Hàm tạo HTML card sản phẩm
  // Công dụng: Render ảnh, thương hiệu, tên, nhãn, đánh giá, giá và nút thêm giỏ hàng
  function productCardTemplate(product, index) {
    const oldPrice = isCatalogSale(product, index) ? `<span class="product-card__old">${vnd(Math.round(product.price * 1.15))}</span>` : '';
    const href = productDetailLink(product);
    return `
      <article class="product-card catalog-card ${catalogCardStateClass(product, index)}" data-detail-href="${href}">
        <div class="product-card__media">
          <a class="catalog-card__link product-card__media-link" href="${href}" aria-label="Xem chi tiết ${product.name}">
            ${getCatalogBadge(product, index)}
            <img class="product-card__image" src="${product.img}" alt="${product.name}">
          </a>
          ${cardQuickActions(href, product.name)}
        </div>
        <div class="product-card__body">
          <div class="product-card__meta">
            <span class="product-card__brand">${product.brand}</span>
            <span>${getProductCategoryLabel(product.category)} · ${getProductScale(product)}</span>
            <span>${product.stock > 0 ? 'Còn hàng' : 'Tạm hết'}</span>
          </div>
          <a class="catalog-card__link" href="${href}"><h3 class="product-card__title">${product.name}</h3></a>
          <div class="product-card__rating">${stars()} <span>${product.stars.toFixed(1)}</span></div>
          <div class="product-card__actions">
            <div class="product-card__price">
              ${oldPrice}
              <span class="product-card__price-current">${vnd(product.price)}</span>
            </div>
            <button class="product-card__add product-card__add--circle js-add" type="button" aria-label="Thêm vào giỏ"><i class="fa-solid fa-cart-plus"></i></button>
          </div>
        </div>
      </article>`;
  }

  // Hàm render phân trang sản phẩm
  // Công dụng: Hiển thị nút lùi, số trang và nút tiến theo tổng sản phẩm đã lọc
  function renderProductPagination(totalPages) {
    const box = $('#productPagination'); if (!box) return;
    if (totalPages <= 1) {
      box.innerHTML = '';
      return;
    }

    const pages = Array.from({ length: totalPages }, (_, i) => i + 1);
    box.innerHTML = `
      <button type="button" data-page="${productPageState.page - 1}" ${productPageState.page === 1 ? 'disabled' : ''} aria-label="Trang trước"><i class="fa-solid fa-chevron-left"></i></button>
      ${pages.map((page) => `<button type="button" class="${page === productPageState.page ? 'is-active' : ''}" data-page="${page}">${page}</button>`).join('')}
      <button type="button" data-page="${productPageState.page + 1}" ${productPageState.page === totalPages ? 'disabled' : ''}>Tiếp</button>`;
  }

  // Hàm render trang sản phẩm
  // Công dụng: Vẽ danh sách card, số lượng kết quả và phân trang sau mỗi lần lọc
  function renderProductsPage() {
    const grid = $('#productGrid'); if (!grid) return;
    const products = getFilteredProducts();
    const totalPages = Math.max(Math.ceil(products.length / PRODUCT_PAGE_SIZE), 1);
    productPageState.page = Math.min(productPageState.page, totalPages);
    const start = (productPageState.page - 1) * PRODUCT_PAGE_SIZE;
    const visible = products.slice(start, start + PRODUCT_PAGE_SIZE);

    grid.innerHTML = visible.length
      ? visible.map((product, index) => productCardTemplate(product, start + index)).join('')
      : '<div class="products-empty"><i class="fa-solid fa-box-open"></i>Chưa tìm thấy sản phẩm phù hợp với bộ lọc.</div>';

    const count = $('#productResultCount');
    if (count) count.textContent = `Hiển thị ${products.length} sản phẩm`;
    renderProductPagination(totalPages);
  }

  // Hàm khởi tạo trang sản phẩm
  // Công dụng: Gắn sự kiện cho tab danh mục, bộ lọc, sắp xếp và nút phân trang
  function initProductsPage() {
    if (!$('#productGrid')) return;
    applyProductQueryParams();
    const tabs = $('#productCategoryTabs');
    tabs?.addEventListener('click', (e) => {
      const btn = e.target.closest('button[data-category]'); if (!btn) return;
      $$('button[data-category]', tabs).forEach((item) => item.classList.remove('is-active'));
      btn.classList.add('is-active');
      productPageState.category = btn.dataset.category || 'all';
      productPageState.page = 1;
      renderProductsPage();
    });

    $('#productGrade')?.addEventListener('change', (e) => {
      productPageState.grade = e.target.value;
      productPageState.page = 1;
      renderProductsPage();
    });
    $('#productScale')?.addEventListener('change', (e) => {
      productPageState.scale = e.target.value;
      productPageState.page = 1;
      renderProductsPage();
    });
    $('#productPrice')?.addEventListener('change', (e) => {
      productPageState.price = e.target.value;
      productPageState.page = 1;
      renderProductsPage();
    });
    $('#productSort')?.addEventListener('change', (e) => {
      productPageState.sort = e.target.value;
      productPageState.page = 1;
      renderProductsPage();
    });
    $('#productPagination')?.addEventListener('click', (e) => {
      const btn = e.target.closest('button[data-page]'); if (!btn || btn.disabled) return;
      productPageState.page = +btn.dataset.page || 1;
      renderProductsPage();
      $('#productGrid')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    });

    renderProductsPage();
  }
  /* #endregion */

  /* #region SHOWCASE-PAGE */
  // Hàm khởi tạo bộ lọc Góc Trưng Bày
  // Công dụng: Lọc các góc trưng bày theo danh mục (Gundam/Tokusatsu/Figure/Model Kit) không tải lại trang
  // Hàm khởi tạo trang Cộng đồng: render blog (featured + lưới + lọc chủ đề) và chợ hàng 2nd (lưới + lọc tình trạng) từ window.ICHIE.
  function initCommunity() {
    const page = document.querySelector('.community-page');
    if (!page) return;
    const D = window.ICHIE || {};
    const posts = Array.isArray(D.blogPosts) ? D.blogPosts.slice() : [];
    const used = Array.isArray(D.usedItems) ? D.usedItems.slice() : [];

    const fmtDate = (s) => {
      const d = new Date(s);
      return isNaN(d.getTime()) ? s : `${String(d.getDate()).padStart(2, '0')}/${String(d.getMonth() + 1).padStart(2, '0')}/${d.getFullYear()}`;
    };

    // ----- Blog: bài nổi bật -----
    const featured = posts.find((p) => p.featured) || posts[0];
    const featuredBox = $('#blogFeatured');
    if (featuredBox && featured) {
      featuredBox.innerHTML = `
        <a class="blog-featured__media" href="post.html?slug=${featured.slug}"><img src="${featured.thumbnail}" alt="${featured.title}" loading="lazy"></a>
        <div class="blog-featured__body">
          <span class="blog-tag blog-tag--${featured.category}">${featured.categoryLabel}</span>
          <h2 class="blog-featured__title"><a href="post.html?slug=${featured.slug}">${featured.title}</a></h2>
          <p class="blog-featured__excerpt">${featured.excerpt}</p>
          <div class="blog-meta">
            <span><i class="fa-regular fa-user"></i> ${featured.author}</span>
            <span><i class="fa-regular fa-calendar"></i> ${fmtDate(featured.date)}</span>
            <span><i class="fa-regular fa-clock"></i> ${featured.readMinutes} phút đọc</span>
          </div>
          <a class="btn btn--primary btn--sm" href="post.html?slug=${featured.slug}">Đọc tiếp <i class="fa-solid fa-arrow-right"></i></a>
        </div>`;
    }

    // ----- Blog: lưới bài (trừ featured) + lọc chủ đề -----
    const grid = $('#blogGrid');
    const rest = posts;
    const blogCard = (p) => `
      <article class="blog-card" data-cat="${p.category}">
        <a class="blog-card__media" href="post.html?slug=${p.slug}"><img src="${p.thumbnail}" alt="${p.title}" loading="lazy"></a>
        <div class="blog-card__body">
          <span class="blog-tag blog-tag--${p.category}">${p.categoryLabel}</span>
          <h3 class="blog-card__title"><a href="post.html?slug=${p.slug}">${p.title}</a></h3>
          <p class="blog-card__excerpt">${p.excerpt}</p>
          <div class="blog-meta">
            <span><i class="fa-regular fa-calendar"></i> ${fmtDate(p.date)}</span>
            <span><i class="fa-regular fa-clock"></i> ${p.readMinutes} phút</span>
          </div>
        </div>
      </article>`;
    const renderBlog = (cat) => {
      if (!grid) return;
      const list = cat === 'all' ? rest : rest.filter((p) => p.category === cat);
      grid.innerHTML = list.length
        ? list.map(blogCard).join('')
        : '<div class="community-empty"><i class="fa-regular fa-newspaper"></i>Chưa có bài viết trong mục này.</div>';
    };
    renderBlog('all');

    const blogFilter = $('#blogFilter');
    if (blogFilter) {
      const btns = $$('.community-filter__btn', blogFilter);
      btns.forEach((b) => b.addEventListener('click', () => {
        btns.forEach((x) => x.classList.toggle('is-active', x === b));
        renderBlog(b.dataset.cat || 'all');
      }));
    }

    // ----- Chợ 2nd: lưới + lọc tình trạng -----
    const usedGrid = $('#usedGrid');
    const usedCard = (it) => {
      const off = it.originalPrice > it.usedPrice ? Math.round((1 - it.usedPrice / it.originalPrice) * 100) : 0;
      return `
      <article class="product-card product-card--used" data-cond="${it.condition}">
        <div class="product-card__media">
          <a class="product-card__media-link" href="detail.html?slug=${it.baseSlug}" aria-label="Xem chi tiết ${it.name}">
            <span class="product-card__badge badge--used">2ND</span>
            ${off ? `<span class="used-off">-${off}%</span>` : ''}
            <img class="product-card__image" src="${it.img}" alt="${it.name}" loading="lazy">
          </a>
        </div>
        <div class="product-card__body">
          <span class="used-cond used-cond--${it.condition}"><i class="fa-solid fa-circle-check"></i> ${it.conditionLabel}</span>
          <a href="detail.html?slug=${it.baseSlug}"><h3 class="product-card__title">${it.name}</h3></a>
          <p class="used-note">${it.note}</p>
          <div class="used-seller"><i class="fa-regular fa-user"></i> ${it.seller}</div>
          <div class="product-card__actions">
            <div class="product-card__price">
              <span class="product-card__old">${vnd(it.originalPrice)}</span>
              <span class="product-card__price-current">${vnd(it.usedPrice)}</span>
            </div>
            <a class="btn btn--primary btn--sm" href="detail.html?slug=${it.baseSlug}">Xem</a>
          </div>
        </div>
      </article>`;
    };
    const renderUsed = (cond) => {
      if (!usedGrid) return;
      const list = cond === 'all' ? used : used.filter((it) => it.condition === cond);
      usedGrid.innerHTML = list.length
        ? list.map(usedCard).join('')
        : '<div class="community-empty"><i class="fa-solid fa-box-open"></i>Chưa có món nào ở tình trạng này.</div>';
    };
    renderUsed('all');

    const usedFilter = $('#usedFilter');
    if (usedFilter) {
      const btns = $$('.community-filter__btn', usedFilter);
      btns.forEach((b) => b.addEventListener('click', () => {
        btns.forEach((x) => x.classList.toggle('is-active', x === b));
        renderUsed(b.dataset.cond || 'all');
      }));
    }
  }

  // Hàm khởi tạo carousel "Bài viết nổi bật" ở đầu trang Cộng đồng (JS thuần, không jQuery/owl).
  // Hiệu ứng: fade + Ken Burns, chữ trượt vào, auto-play có progress bar, dừng khi hover, tôn trọng reduced-motion.
  function initCommunityHero() {
    const track = document.getElementById('chsTrack');
    if (!track) return;
    const D = window.ICHIE || {};
    const all = Array.isArray(D.blogPosts) ? D.blogPosts.slice() : [];
    if (!all.length) return;
    const feat = all.filter((p) => p.featured);
    const others = all.filter((p) => !p.featured).sort((a, b) => new Date(b.date) - new Date(a.date));
    const slides = feat.concat(others).slice(0, 4);
    const fmtDate = (s) => {
      const d = new Date(s);
      return isNaN(d.getTime()) ? s : `${String(d.getDate()).padStart(2, '0')}/${String(d.getMonth() + 1).padStart(2, '0')}/${d.getFullYear()}`;
    };

    track.innerHTML = slides.map((p, i) => `
      <article class="chs__slide${i === 0 ? ' is-active' : ''}">
        <div class="chs__bg" style="background-image:url(${p.thumbnail})"></div>
        <div class="chs__overlay"></div>
        <div class="chs__content">
          <span class="blog-tag blog-tag--${p.category}">${p.categoryLabel}</span>
          <h2 class="chs__title"><a href="post.html?slug=${p.slug}">${p.title}</a></h2>
          <p class="chs__excerpt">${p.excerpt}</p>
          <div class="chs__meta"><span><i class="fa-regular fa-user"></i> ${p.author}</span><span><i class="fa-regular fa-calendar"></i> ${fmtDate(p.date)}</span><span><i class="fa-regular fa-clock"></i> ${p.readMinutes} phút đọc</span></div>
          <a class="btn btn--primary" href="post.html?slug=${p.slug}">Đọc bài viết <i class="fa-solid fa-arrow-right"></i></a>
        </div>
      </article>`).join('');

    const dotsBox = document.getElementById('chsDots');
    if (dotsBox) dotsBox.innerHTML = slides.map((_, i) => `<button class="chs__dot${i === 0 ? ' is-active' : ''}" type="button" data-go="${i}" aria-label="Bài ${i + 1}"></button>`).join('');

    const slideEls = Array.prototype.slice.call(track.querySelectorAll('.chs__slide'));
    const dotEls = dotsBox ? Array.prototype.slice.call(dotsBox.querySelectorAll('.chs__dot')) : [];
    const progress = document.getElementById('chsProgress');
    const DUR = 5000;
    let idx = 0, timer = null;

    function paintProgress() {
      if (!progress) return;
      progress.classList.remove('is-running');
      void progress.offsetWidth; // reflow để restart animation
      progress.classList.add('is-running');
    }
    function show(n) {
      idx = (n + slideEls.length) % slideEls.length;
      slideEls.forEach((el, i) => el.classList.toggle('is-active', i === idx));
      dotEls.forEach((el, i) => el.classList.toggle('is-active', i === idx));
      paintProgress();
    }
    function stop() { if (timer) { clearTimeout(timer); timer = null; } }
    function play() {
      stop();
      if (slideEls.length < 2 || prefersReducedMotion()) return;
      paintProgress();
      timer = setTimeout(function loop() { show(idx + 1); timer = setTimeout(loop, DUR); }, DUR);
    }

    const nextBtn = document.getElementById('chsNext');
    const prevBtn = document.getElementById('chsPrev');
    if (nextBtn) nextBtn.addEventListener('click', () => { show(idx + 1); play(); });
    if (prevBtn) prevBtn.addEventListener('click', () => { show(idx - 1); play(); });
    dotEls.forEach((d) => d.addEventListener('click', () => { show(parseInt(d.dataset.go, 10)); play(); }));

    const root = track.closest('.community-hero-slider');
    if (root) {
      root.addEventListener('mouseenter', stop);
      root.addEventListener('mouseleave', play);
    }
    play();
  }

  // Hàm khởi tạo form Ký gửi / Đăng bán đồ 2nd ở trang Cộng đồng (mock: submit -> hiện xác nhận, chưa có backend).
  function initSellForm() {
    const form = document.getElementById('sellForm');
    if (!form) return;

    // Chọn ảnh (mock, không upload thật) + đếm số ảnh
    const box = document.getElementById('sellUploadBox');
    const input = document.getElementById('sellPhotos');
    const text = document.getElementById('sellUploadText');
    if (box && input) {
      box.addEventListener('click', () => input.click());
      input.addEventListener('change', () => {
        const n = input.files.length;
        if (text) text.textContent = n ? `Đã chọn ${n} ảnh` : 'Bấm để chọn ảnh (tối đa 6)';
        box.classList.toggle('has-files', n > 0);
      });
    }

    // Bỏ trạng thái lỗi khi người dùng gõ lại
    form.querySelectorAll('input,select,textarea').forEach((el) => {
      const clear = () => el.classList.remove('is-invalid');
      el.addEventListener('input', clear);
      el.addEventListener('change', clear);
    });

    form.addEventListener('submit', (e) => {
      e.preventDefault();
      let ok = true, firstBad = null;
      form.querySelectorAll('[required]').forEach((f) => {
        const bad = !String(f.value).trim();
        f.classList.toggle('is-invalid', bad);
        if (bad && !firstBad) firstBad = f;
        if (bad) ok = false;
      });
      if (!ok) { if (firstBad) firstBad.focus(); return; }

      const itemName = form.querySelector('[name="itemName"]').value.trim();
      const block = form.closest('.sell-block');
      if (block) {
        block.classList.add('is-sent');
        block.innerHTML = `
          <div class="sell-success">
            <span class="sell-success__ic"><i class="fa-solid fa-circle-check"></i></span>
            <h3>Đã nhận thông tin ký gửi!</h3>
            <p>Cảm ơn bạn. Shop sẽ định giá <strong>${escapeHtml(itemName)}</strong> và liên hệ lại trong vòng 24 giờ.</p>
            <button type="button" class="btn btn--outline" id="sellAgain"><i class="fa-solid fa-plus"></i> Gửi món khác</button>
          </div>`;
        const again = document.getElementById('sellAgain');
        if (again) again.addEventListener('click', () => { location.reload(); });
      }
    });
  }

  // Hàm khởi tạo trang chi tiết bài viết (post.html?slug=...): render bài + bài liên quan cùng chủ đề.
  function initBlogPost() {
    const root = document.querySelector('.blog-post-page');
    if (!root) return;
    const D = window.ICHIE || {};
    const posts = Array.isArray(D.blogPosts) ? D.blogPosts : [];
    const slug = new URLSearchParams(location.search).get('slug');
    const post = posts.find((p) => p.slug === slug) || posts.find((p) => p.featured) || posts[0];

    const fmtDate = (s) => {
      const d = new Date(s);
      return isNaN(d.getTime()) ? s : `${String(d.getDate()).padStart(2, '0')}/${String(d.getMonth() + 1).padStart(2, '0')}/${d.getFullYear()}`;
    };

    const article = $('#postArticle');
    if (!post) {
      if (article) article.innerHTML = '<div class="community-empty"><i class="fa-regular fa-newspaper"></i>Không tìm thấy bài viết.</div>';
      return;
    }
    document.title = `${post.title} - ichiE Shop`;
    const bcTitle = $('#postBreadcrumbTitle');
    if (bcTitle) bcTitle.textContent = post.title;

    const shareUrl = encodeURIComponent(location.href);
    if (article) {
      article.innerHTML = `
        <span class="blog-tag blog-tag--${post.category}">${post.categoryLabel}</span>
        <h1 class="post-title">${post.title}</h1>
        <div class="post-meta">
          <span><i class="fa-regular fa-user"></i> ${post.author}</span>
          <span><i class="fa-regular fa-calendar"></i> ${fmtDate(post.date)}</span>
          <span><i class="fa-regular fa-clock"></i> ${post.readMinutes} phút đọc</span>
        </div>
        <div class="post-cover"><img src="${post.thumbnail}" alt="${post.title}"></div>
        <div class="post-body">${post.body || `<p>${post.excerpt}</p>`}</div>
        <div class="post-share">
          <span class="post-share__label">Chia sẻ bài viết:</span>
          <a class="post-share__btn" href="https://www.facebook.com/sharer/sharer.php?u=${shareUrl}" target="_blank" rel="noopener" aria-label="Chia sẻ Facebook"><i class="fa-brands fa-facebook-f"></i></a>
          <a class="post-share__btn" href="https://twitter.com/intent/tweet?url=${shareUrl}" target="_blank" rel="noopener" aria-label="Chia sẻ X"><i class="fa-brands fa-x-twitter"></i></a>
          <a class="post-share__btn" href="https://t.me/share/url?url=${shareUrl}" target="_blank" rel="noopener" aria-label="Chia sẻ Telegram"><i class="fa-brands fa-telegram"></i></a>
        </div>
        <div class="post-author">
          <span class="post-author__avatar"><i class="fa-solid fa-pen-nib"></i></span>
          <div>
            <strong>${post.author}</strong>
            <span>Đội ngũ nội dung ichiE — chia sẻ kiến thức &amp; trải nghiệm mô hình.</span>
          </div>
        </div>`;
    }

    // ----- Sidebar: mục lục tự sinh từ các tiểu mục h3 trong bài -----
    const tocBox = $('#postTocBox'), toc = $('#postToc');
    if (toc) {
      const heads = $$('#postArticle .post-body h3');
      if (heads.length >= 2) {
        heads.forEach((h, i) => { if (!h.id) h.id = 'muc-' + (i + 1); });
        toc.innerHTML = heads.map((h, i) => `<a href="#${h.id}" class="post-toc__link${i === 0 ? ' is-active' : ''}" data-toc="${h.id}">${h.textContent}</a>`).join('');
        if (tocBox) tocBox.hidden = false;

        // Scroll-spy: làm nổi mục đang đọc
        const links = $$('.post-toc__link', toc);
        const spy = () => {
          let current = heads[0].id;
          heads.forEach((h) => { if (h.getBoundingClientRect().top <= 160) current = h.id; });
          links.forEach((a) => a.classList.toggle('is-active', a.dataset.toc === current));
        };
        window.addEventListener('scroll', spy, { passive: true });
        spy();
      }
    }

    // ----- Sidebar: bài viết mới nhất -----
    const latestBox = $('#postLatest');
    if (latestBox) {
      const latest = posts.filter((p) => p.slug !== post.slug)
        .sort((a, b) => new Date(b.date) - new Date(a.date)).slice(0, 4);
      latestBox.innerHTML = latest.map((p) => `
        <a class="post-mini" href="post.html?slug=${p.slug}">
          <img src="${p.thumbnail}" alt="${p.title}" loading="lazy">
          <div>
            <strong>${p.title}</strong>
            <span><i class="fa-regular fa-calendar"></i> ${fmtDate(p.date)}</span>
          </div>
        </a>`).join('');
    }

    // ----- Sidebar: chủ đề (đếm số bài mỗi nhóm) -----
    const topicsBox = $('#postTopics');
    if (topicsBox) {
      const counts = {};
      posts.forEach((p) => {
        if (!counts[p.category]) counts[p.category] = { label: p.categoryLabel, n: 0 };
        counts[p.category].n++;
      });
      topicsBox.innerHTML = Object.keys(counts).map((key) => `
        <a class="post-topic${key === post.category ? ' is-active' : ''}" href="community.html#blog">
          <span>${counts[key].label}</span><em>${counts[key].n}</em>
        </a>`).join('');
    }

    const relBox = $('#relatedPosts');
    if (relBox) {
      let rel = posts.filter((p) => p.category === post.category && p.slug !== post.slug);
      if (rel.length < 3) {
        posts.forEach((p) => { if (p.slug !== post.slug && !rel.includes(p) && rel.length < 3) rel.push(p); });
      }
      rel = rel.slice(0, 3);
      relBox.innerHTML = rel.map((p) => `
        <article class="blog-card">
          <a class="blog-card__media" href="post.html?slug=${p.slug}"><img src="${p.thumbnail}" alt="${p.title}" loading="lazy"></a>
          <div class="blog-card__body">
            <span class="blog-tag blog-tag--${p.category}">${p.categoryLabel}</span>
            <h3 class="blog-card__title"><a href="post.html?slug=${p.slug}">${p.title}</a></h3>
            <div class="blog-meta"><span><i class="fa-regular fa-calendar"></i> ${fmtDate(p.date)}</span><span><i class="fa-regular fa-clock"></i> ${p.readMinutes} phút</span></div>
          </div>
        </article>`).join('');
    }
  }

  function initShowcaseFilter() {
    const filter = $('#showcaseFilter'), gallery = $('#setupGallery');
    if (!filter || !gallery) return;
    filter.setAttribute('data-aos', 'fade-up');
    filter.setAttribute('data-aos-delay', '90');
    filter.setAttribute('data-aos-duration', '560');
    $$('.setup-card', gallery).forEach((card, index) => {
      card.setAttribute('data-aos', index % 3 === 1 ? 'fade-up' : (index % 3 === 2 ? 'fade-left' : 'fade-right'));
      card.setAttribute('data-aos-delay', String(Math.min(140 + index * 65, 530)));
      card.setAttribute('data-aos-duration', '620');
      card.setAttribute('data-aos-once', 'true');
    });
    const buttons = $$('.setups-filter__btn', filter);
    buttons.forEach((button) => {
      button.setAttribute('role', 'tab');
      button.setAttribute('aria-selected', button.classList.contains('is-active') ? 'true' : 'false');
      button.addEventListener('click', () => {
        const cat = button.dataset.cat || 'all';
        buttons.forEach((item) => {
          const active = item === button;
          item.classList.toggle('is-active', active);
          item.setAttribute('aria-selected', active ? 'true' : 'false');
        });
        $$('.setup-card', gallery).forEach((card) => {
          const visible = cat === 'all' || card.dataset.cat === cat;
          card.classList.toggle('is-hidden', !visible);
          if (visible && !prefersReducedMotion()) {
            card.animate([
              { opacity: 0, transform: 'translateY(14px) scale(.98)' },
              { opacity: 1, transform: 'translateY(0) scale(1)' }
            ], { duration: 420, easing: 'cubic-bezier(.22,.61,.36,1)', fill: 'both' });
          }
        });
        if (window.AOS) window.AOS.refresh();
      });
    });
  }

  // Hàm khởi tạo lightbox Góc Trưng Bày
  // Công dụng: Cho phép xem ảnh lớn, chuyển ảnh bằng nút hoặc bàn phím và vẫn giữ hotspot hoạt động độc lập.
  function initShowcaseLightbox() {
    const gallery = $('#setupGallery');
    if (!gallery) return;
    const cards = $$('.setup-card', gallery);
    cards.forEach((card) => {
      const imageWrap = $('.setup-card__image', card);
      if (!imageWrap) return;
      imageWrap.setAttribute('tabindex', '0');
      imageWrap.setAttribute('role', 'button');
      imageWrap.setAttribute('aria-label', `Xem ảnh lớn: ${$('.setup-card__name', card)?.textContent || 'Góc trưng bày'}`);
    });

    const lightbox = document.createElement('div');
    lightbox.className = 'showcase-lightbox';
    lightbox.setAttribute('role', 'dialog');
    lightbox.setAttribute('aria-modal', 'true');
    lightbox.setAttribute('aria-label', 'Xem ảnh bộ sưu tập');
    lightbox.innerHTML = `
      <button class="showcase-lightbox__close" type="button" aria-label="Đóng ảnh"><i class="fa-solid fa-xmark"></i></button>
      <button class="showcase-lightbox__nav showcase-lightbox__nav--prev" type="button" aria-label="Ảnh trước"><i class="fa-solid fa-chevron-left"></i></button>
      <figure class="showcase-lightbox__figure">
        <img class="showcase-lightbox__image" alt="">
        <figcaption class="showcase-lightbox__caption"></figcaption>
      </figure>
      <button class="showcase-lightbox__nav showcase-lightbox__nav--next" type="button" aria-label="Ảnh tiếp theo"><i class="fa-solid fa-chevron-right"></i></button>`;
    document.body.appendChild(lightbox);

    const lightboxImage = $('.showcase-lightbox__image', lightbox);
    const caption = $('.showcase-lightbox__caption', lightbox);
    let activeCard = null;

    // Hàm hiển thị một card trong lightbox
    // Công dụng: Đồng bộ ảnh, mô tả và vị trí điều hướng theo nhóm card đang được lọc.
    function showCard(card) {
      const image = $('img', card); if (!image) return;
      activeCard = card;
      lightboxImage.src = image.currentSrc || image.src;
      lightboxImage.alt = image.alt || '';
      caption.textContent = $('.setup-card__name', card)?.textContent || image.alt || '';
    }

    function open(card) {
      showCard(card);
      lightbox.classList.add('is-open');
      document.body.classList.add('has-lightbox');
      $('.showcase-lightbox__close', lightbox)?.focus();
    }
    function close() {
      lightbox.classList.remove('is-open');
      document.body.classList.remove('has-lightbox');
      $('.setup-card__image', activeCard)?.focus();
    }
    function move(direction) {
      const visibleCards = cards.filter((card) => !card.classList.contains('is-hidden'));
      if (!visibleCards.length) return;
      const currentIndex = Math.max(visibleCards.indexOf(activeCard), 0);
      showCard(visibleCards[(currentIndex + direction + visibleCards.length) % visibleCards.length]);
    }

    gallery.addEventListener('click', (event) => {
      if (event.target.closest('.hotspot')) return;
      const imageWrap = event.target.closest('.setup-card__image');
      const card = imageWrap?.closest('.setup-card');
      if (card) open(card);
    });
    gallery.addEventListener('keydown', (event) => {
      if ((event.key === 'Enter' || event.key === ' ') && event.target.classList.contains('setup-card__image')) {
        event.preventDefault();
        open(event.target.closest('.setup-card'));
      }
    });
    $('.showcase-lightbox__close', lightbox)?.addEventListener('click', close);
    $('.showcase-lightbox__nav--prev', lightbox)?.addEventListener('click', () => move(-1));
    $('.showcase-lightbox__nav--next', lightbox)?.addEventListener('click', () => move(1));
    lightbox.addEventListener('click', (event) => { if (event.target === lightbox) close(); });
    document.addEventListener('keydown', (event) => {
      if (!lightbox.classList.contains('is-open')) return;
      if (event.key === 'Escape') close();
      if (event.key === 'ArrowLeft') move(-1);
      if (event.key === 'ArrowRight') move(1);
    });
  }

  // Hàm khởi tạo chiều sâu tương tác trang 404
  // Công dụng: Cho khung mô hình phản hồi nhẹ theo con trỏ trên desktop, không chạy trên mobile hoặc chế độ giảm chuyển động.
  function initErrorPageEffects() {
    const page = $('.error-page');
    if (!page) return;
    const code = $('.error-page__code', page);
    const divider = $('.error-page__divider', page);
    const title = $('.error-page__title', page);
    const description = $('.error-page__desc', page);
    const actions = $('.error-actions', page);
    const links = $('.error-links', page);
    const art = $('.error-art', page);
    const motionParts = [
      [code, 'zoom-in', 0, 680],
      [divider, 'fade-right', 100, 520],
      [title, 'fade-up', 150, 560],
      [description, 'fade-up', 210, 580],
      [actions, 'fade-up', 280, 600],
      [links, 'fade-up', 350, 620],
      [art, 'fade-left', 160, 720]
    ];
    motionParts.forEach(([element, effect, delay, duration]) => {
      if (!element) return;
      element.setAttribute('data-aos', effect);
      element.setAttribute('data-aos-delay', String(delay));
      element.setAttribute('data-aos-duration', String(duration));
      element.setAttribute('data-aos-once', 'true');
    });
    $$('.error-links a', page).forEach((link, index) => {
      link.setAttribute('data-aos', 'zoom-in');
      link.setAttribute('data-aos-delay', String(410 + index * 70));
      link.setAttribute('data-aos-duration', '480');
      link.setAttribute('data-aos-once', 'true');
    });

    if (!art || prefersReducedMotion() || window.matchMedia('(max-width: 991px)').matches) return;
    const frame = $('.error-art__frame', art); if (!frame) return;
    art.addEventListener('mousemove', (event) => {
      const rect = art.getBoundingClientRect();
      const rotateY = ((event.clientX - rect.left) / rect.width - .5) * 4;
      const rotateX = (.5 - (event.clientY - rect.top) / rect.height) * 4;
      frame.style.transform = `perspective(900px) rotateX(${rotateX}deg) rotateY(${rotateY}deg)`;
    });
    art.addEventListener('mouseleave', () => { frame.style.transform = ''; });
  }
  /* #endregion */

  /* #region ABOUT-PAGE */
  // Hàm khởi tạo hiệu ứng trang About
  // Công dụng: Tạo particle nền, chạy số thống kê, tilt card theo chuột và làm trang About sống động hơn mẫu tĩnh
  function initAboutPageEffects() {
    const page = $('.about-page');
    if (!page) return;
    page.classList.add('is-about-ready');

    const reduced = prefersReducedMotion();
    const hero = $('.about-hero', page);
    if (hero && !reduced && !$('.about-particle', hero)) {
      const particleCount = 16;
      for (let i = 0; i < particleCount; i++) {
        const particle = document.createElement('span');
        particle.className = 'about-particle';
        particle.style.setProperty('--x', `${8 + Math.random() * 84}%`);
        particle.style.setProperty('--y', `${10 + Math.random() * 76}%`);
        particle.style.setProperty('--size', `${12 + Math.random() * 28}px`);
        particle.style.setProperty('--speed', `${5 + Math.random() * 5}s`);
        particle.style.setProperty('--delay', `${Math.random() * -7}s`);
        particle.style.setProperty('--drift', `${Math.random() > 0.5 ? 1 : -1}${18 + Math.random() * 42}px`);
        hero.appendChild(particle);
      }
    }

    const runCounter = (el) => {
      if (el.dataset.counted === 'true') return;
      el.dataset.counted = 'true';
      const target = Number(el.dataset.count || '0');
      const suffix = el.dataset.suffix || '';
      const duration = reduced ? 1 : 1150;
      const started = performance.now();
      const parent = el.closest('article');
      parent?.classList.add('is-counted');

      const tick = (now) => {
        const progress = Math.min((now - started) / duration, 1);
        const eased = 1 - Math.pow(1 - progress, 3);
        el.textContent = `${Math.round(target * eased)}${suffix}`;
        if (progress < 1) requestAnimationFrame(tick);
      };
      requestAnimationFrame(tick);
    };

    const counters = $$('.about-stats strong[data-count]', page);
    const counterHost = $('.about-stats', page);
    const runAllCounters = () => counters.forEach(runCounter);
    const isCounterHostVisible = () => {
      if (!counterHost) return false;
      const rect = counterHost.getBoundingClientRect();
      return rect.top < window.innerHeight * 0.82 && rect.bottom > 0;
    };
    let countersDone = false;
    let counterTimer = null;
    const triggerCounters = () => {
      if (countersDone || !isCounterHostVisible()) return;
      countersDone = true;
      runAllCounters();
      window.removeEventListener('scroll', triggerCounters);
      window.removeEventListener('resize', triggerCounters);
      if (counterTimer) window.clearInterval(counterTimer);
    };

    window.addEventListener('scroll', triggerCounters, { passive: true });
    window.addEventListener('resize', triggerCounters);
    window.setTimeout(triggerCounters, 180);
    let counterChecks = 0;
    counterTimer = window.setInterval(() => {
      triggerCounters();
      counterChecks += 1;
      if (countersDone || counterChecks > 36) window.clearInterval(counterTimer);
    }, 220);

    if (counterHost && 'IntersectionObserver' in window) {
      const countObserver = new IntersectionObserver((entries) => {
        entries.forEach((entry) => {
          if (!entry.isIntersecting) return;
          triggerCounters();
          countObserver.unobserve(entry.target);
        });
      }, { rootMargin: '0px 0px -12% 0px', threshold: 0.2 });
      countObserver.observe(counterHost);
    } else {
      triggerCounters();
    }

    if (reduced) return;
    const tiltItems = $$('.about-info-card, .about-value-card, .about-team-card--photo, .about-hero__image', page);
    tiltItems.forEach((card) => {
      card.addEventListener('pointermove', (e) => {
        const rect = card.getBoundingClientRect();
        const px = (e.clientX - rect.left) / rect.width;
        const py = (e.clientY - rect.top) / rect.height;
        const rotateY = (px - 0.5) * 8;
        const rotateX = (0.5 - py) * 7;
        card.style.setProperty('--mx', `${Math.round(px * 100)}%`);
        card.style.setProperty('--my', `${Math.round(py * 100)}%`);
        card.style.transform = `perspective(900px) rotateX(${rotateX}deg) rotateY(${rotateY}deg) translateY(-4px)`;
      });
      card.addEventListener('pointerleave', () => {
        card.style.transform = '';
      });
    });
  }
  /* #endregion */

  /* #region AUTH-PAGE */
  // Hàm chuyển trạng thái form tài khoản
  // Công dụng: Hiển thị đăng nhập, đăng ký hoặc quên mật khẩu trong cùng một file auth.html
  function setAuthView(view) {
    const body = document.body;
    const card = $('#authCard');
    if (!card || !['login', 'register', 'forgot'].includes(view)) return;

    body.dataset.authView = view;
    $$('.auth-view', card).forEach((form) => form.classList.toggle('is-active', form.dataset.view === view));
    $$('.auth-tabs [data-auth-target]', card).forEach((btn) => btn.classList.toggle('is-active', btn.dataset.authTarget === view));
    $$('.auth-overlay [data-auth-target]', card).forEach((btn) => btn.setAttribute('aria-pressed', String(btn.dataset.authTarget === view)));
    try { history.replaceState(null, '', '#' + view); } catch (err) {}
  }

  // Hàm hiển thị thông báo auth
  // Công dụng: Tạo hoặc cập nhật dòng phản hồi sau khi khách thao tác với form tài khoản
  function setAuthMessage(form, type, text) {
    if (!form) return;
    let message = form.querySelector('.auth-message');
    if (!message) {
      message = document.createElement('div');
      form.insertBefore(message, form.querySelector('.auth-submit'));
    }
    message.className = `auth-message auth-message--${type}`;
    message.textContent = text;
  }

  // Hàm bật tắt mật khẩu auth
  // Công dụng: Đổi input password sang text và cập nhật icon con mắt
  function initAuthPasswordToggle() {
    $$('.toggle-auth-password').forEach((btn) => {
      btn.addEventListener('click', () => {
        const field = btn.closest('.auth-field');
        const input = field?.querySelector('input');
        const icon = btn.querySelector('i');
        if (!input || !icon) return;
        const showing = input.type === 'text';
        input.type = showing ? 'password' : 'text';
        icon.className = showing ? 'fa-regular fa-eye' : 'fa-regular fa-eye-slash';
        btn.setAttribute('aria-label', showing ? 'Hiện mật khẩu' : 'Ẩn mật khẩu');
      });
    });
  }

  // Hàm khởi tạo trang auth
  // Công dụng: Gắn chuyển form, validate demo và giữ trải nghiệm mượt trong một trang
  function initAuthPage() {
    const card = $('#authCard');
    if (!card) return;

    const initial = (location.hash || '#login').replace('#', '');
    setAuthView(['login', 'register', 'forgot'].includes(initial) ? initial : 'login');
    initAuthPasswordToggle();

    card.addEventListener('click', (e) => {
      const target = e.target.closest('[data-auth-target]');
      if (!target) return;
      e.preventDefault();
      setAuthView(target.dataset.authTarget || 'login');
    });

    $('#loginForm')?.addEventListener('submit', (e) => {
      e.preventDefault();
      setAuthMessage($('#loginForm'), 'ok', 'Đăng nhập demo thành công. Đang đưa bạn về ichiE Shop...');
      window.setTimeout(() => { window.location.href = 'index.html'; }, 650);
    });

    $('#registerForm')?.addEventListener('submit', (e) => {
      e.preventDefault();
      const password = $('#registerPassword')?.value || '';
      const confirm = $('#registerPasswordConfirm')?.value || '';
      const form = $('#registerForm');
      if (password !== confirm) {
        setAuthMessage(form, 'err', 'Mật khẩu xác nhận chưa khớp. Bạn kiểm tra lại giúp ichiE nhé.');
        card.classList.remove('is-shaking');
        void card.offsetWidth;
        card.classList.add('is-shaking');
        return;
      }
      setAuthMessage(form, 'ok', 'Tạo tài khoản thành công. Bạn có thể đăng nhập ngay.');
      window.setTimeout(() => setAuthView('login'), 700);
    });

    $('#forgotForm')?.addEventListener('submit', (e) => {
      e.preventDefault();
      const email = ($('#forgotEmail')?.value || '').trim();
      setAuthMessage($('#forgotForm'), 'ok', `ichiE đã gửi liên kết đặt lại mật khẩu đến ${email || 'email của bạn'}.`);
    });
  }
  /* #endregion */

  /* #region CONTACT-PAGE */
  // Hàm khởi tạo form liên hệ
  // Công dụng: Hiển thị phản hồi xác nhận khi khách gửi yêu cầu hỗ trợ
  // Hàm khởi tạo tab chuyển đổi 3 loại yêu cầu ở trang Liên hệ: Liên hệ chung / Gửi bài viết / Bán đồ cũ.
  function initContactTabs() {
    const bar = $('.contact-tabs');
    if (!bar) return;
    const btns = $$('.contact-tab-btn', bar);
    const panels = $$('.contact-tab-panel');
    const open = (target) => {
      btns.forEach((x) => { const active = x.dataset.target === target; x.classList.toggle('is-active', active); x.setAttribute('aria-selected', active ? 'true' : 'false'); });
      panels.forEach((p) => p.classList.toggle('is-active', p.dataset.panel === target));
    };
    btns.forEach((b) => b.addEventListener('click', () => open(b.dataset.target)));

    // Mở sẵn đúng tab khi vào từ link #sell (bán đồ cũ) hoặc #article (gửi bài viết)
    const fromHash = () => {
      const key = location.hash.replace('#', '');
      if (!key) return;
      const target = key === 'sell' ? 'sell' : (key === 'article' ? 'article' : null);
      if (!target) return;
      open(target);
      bar.scrollIntoView({ behavior: prefersReducedMotion() ? 'auto' : 'smooth', block: 'start' });
    };
    fromHash();
    window.addEventListener('hashchange', fromHash);
  }

  // Hàm khởi tạo form Gửi bài viết cộng đồng (trang Liên hệ, tab "Gửi bài viết") — mock: submit -> hiện xác nhận, chưa có backend.
  function initArticleForm() {
    const form = $('#articleForm');
    if (!form) return;

    const box = $('#articleUploadBox'), input = $('#articlePhotos'), text = $('#articleUploadText');
    if (box && input) {
      box.addEventListener('click', () => input.click());
      input.addEventListener('change', () => {
        const n = input.files.length;
        if (text) text.textContent = n ? `Đã chọn ${n} ảnh` : 'Bấm để chọn ảnh (tối đa 6)';
        box.classList.toggle('has-files', n > 0);
      });
    }

    $$('input,select,textarea', form).forEach((el) => {
      const clear = () => el.classList.remove('is-invalid');
      el.addEventListener('input', clear);
      el.addEventListener('change', clear);
    });

    form.addEventListener('submit', (e) => {
      e.preventDefault();
      let ok = true, firstBad = null;
      $$('[required]', form).forEach((f) => {
        const bad = !String(f.value).trim();
        f.classList.toggle('is-invalid', bad);
        if (bad && !firstBad) firstBad = f;
        if (bad) ok = false;
      });
      if (!ok) { if (firstBad) firstBad.focus(); return; }

      const titleVal = form.querySelector('[name="title"]').value.trim();
      const panel = form.closest('.contact-tab-panel');
      if (panel) {
        panel.innerHTML = `
          <div class="sell-success">
            <span class="sell-success__ic"><i class="fa-solid fa-circle-check"></i></span>
            <h3>Đã nhận bài viết!</h3>
            <p>Cảm ơn bạn đã chia sẻ <strong>${escapeHtml(titleVal)}</strong>. ichiE sẽ kiểm duyệt và đăng bài trong 2-3 ngày làm việc, kết quả sẽ được gửi qua liên hệ bạn cung cấp.</p>
            <button type="button" class="btn btn--outline" id="articleAgain"><i class="fa-solid fa-plus"></i> Gửi bài khác</button>
          </div>`;
        const again = $('#articleAgain');
        if (again) again.addEventListener('click', () => { location.reload(); });
      }
    });
  }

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
    initBackToTop();
    initProductDetail();
    initCartPage();
    initCheckoutPage();
    initProfileAccount();
    initOrderHistoryTabs();
    initProductsPage();
    initCommunity();
    initCommunityHero();
    initSellForm();
    initBlogPost();
    initErrorPageEffects();
    initAuthPage();
    initContactForm();
    initContactTabs();
    initArticleForm();
    initMotionEnhancements();
    initAboutPageEffects();
  });
})();
