/* ichiE Shop — main.js: render dữ liệu + tương tác (vanilla, không jQuery) */
(function () {
  'use strict';
  const D = window.ICHIE || {};
  const $ = (s, ctx = document) => ctx.querySelector(s);
  const $$ = (s, ctx = document) => Array.from(ctx.querySelectorAll(s));
  const vnd = (n) => (n || 0).toLocaleString('vi-VN') + ' đ';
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

  /* ---------- Render: Series circles ---------- */

  /* ---------- Render: Deals ---------- */

  /* ---------- Render: New & Pre-order ---------- */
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
        <div class="cart-line" data-product-id="${it.productId}" data-key="${escapeHtml(it.key)}">
          <a class="cart-line__media" href="${escapeHtml(it.href)}" aria-label="Xem chi tiết ${escapeHtml(it.name)}">
            <img class="cart-line__img" src="${escapeHtml(it.image)}" alt="${escapeHtml(it.name)}">
          </a>
          <div class="cart-line__info">
            <a class="cart-line__name" href="${escapeHtml(it.href)}">${escapeHtml(it.name)}</a>
            <div class="cart-line__variant">${escapeHtml(it.variant || '')}</div>
            <div class="cart-line__price">${vnd(it.price)}</div>
            <div class="cart-line__qty">
              ${it.isUsed ? '<span>1 chiếc</span>' : `<button class="js-dec" aria-label="Giảm">−</button>
              <span>${it.quantity}</span>
              <button class="js-inc" aria-label="Tăng">+</button>`}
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

  // Tham số gửi /Cart/Add lấy từ form server-render: productId, quantity và (trang chi tiết) biến thể / món 2nd đã chọn
  function cartParams(form) {
    const val = (n) => form.querySelector(`[name="${n}"]`)?.value || '';
    const params = { productId: val('productId'), quantity: val('quantity') || 1 };
    if (val('variantId')) params.variantId = val('variantId');
    if (val('consignmentItemId')) params.consignmentItemId = val('consignmentItemId');
    return params;
  }

  // Sản phẩm có nhiều phiên bản mà thêm từ thẻ (chưa chọn) → server trả needVariant: báo khách rồi mở trang chi tiết
  function handleNeedVariant(data) {
    if (!data || !data.needVariant) return false;
    if (window.ichiToast) window.ichiToast(data.message || 'Chọn phiên bản trước khi thêm vào giỏ nhé.', 'info');
    window.setTimeout(() => { window.location.href = data.url; }, 600);
    return true;
  }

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
      const params = cartParams(form);
      if (!params.productId) return;
      e.preventDefault();
      if (form.dataset.needsChoice === '1' && !params.variantId && !params.consignmentItemId) {
        if (window.ichiToast) window.ichiToast('Chọn phiên bản / tình trạng trước khi thêm vào giỏ nhé.', 'info');
        return;
      }
      if (btn.dataset.busy === '1') return;   // chặn bấm dồn trong lúc đang gửi
      btn.dataset.busy = '1';
      postCart('/Cart/Add', params, form).then((data) => {
        if (handleNeedVariant(data)) return;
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
      const params = cartParams(form);
      if (!params.productId) return;
      e.preventDefault();
      if (form.dataset.needsChoice === '1' && !params.variantId && !params.consignmentItemId) {
        if (window.ichiToast) window.ichiToast('Chọn phiên bản / tình trạng trước khi mua nhé.', 'info');
        return;
      }
      postCart('/Cart/Add', params, form).then((data) => {
        if (handleNeedVariant(data)) return;
        window.location.href = '/Checkout';
      }).catch(cartError);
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
      const key = line.dataset.key;
      const current = (cartData.items || []).find((it) => it.key === key);
      if (!current) return;
      if (e.target.closest('.js-inc')) {
        postCart('/Cart/Update', { key, quantity: current.quantity + 1 }).then((data) => { cartData = data; renderCart(); }).catch(cartUpdateError);
      } else if (e.target.closest('.js-dec')) {
        const next = current.quantity - 1;
        const url = next <= 0 ? '/Cart/Remove' : '/Cart/Update';
        const params = next <= 0 ? { key } : { key, quantity: next };
        postCart(url, params).then((data) => { cartData = data; renderCart(); }).catch(cartUpdateError);
      } else if (e.target.closest('.js-rm')) {
        postCart('/Cart/Remove', { key }).then((data) => { cartData = data; renderCart(); }).catch(cartUpdateError);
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
      event.preventDefault();   // banner có liên kết là thẻ <a>: bấm thẻ phía sau chỉ đưa nó lên đầu, chưa chuyển trang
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
      setAos('.products-page__head', 'fade-up', 0);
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

  /* Trang Chi tiết sản phẩm, Giỏ hàng, Sản phẩm, Cộng đồng, Bài viết đều render ở server + script riêng trong view;
     các hàm demo dựng từ dữ liệu giả window.ICHIE của bản tĩnh đã được gỡ (R19, 2026-10-14). */

  /* #region VN-ADDRESS — ô Phường/Xã chọn theo Tỉnh/Thành (34 tỉnh, 3.321 phường/xã từ 01/07/2025) */
  // Dữ liệu: /assets/data/vn-wards.json { "Tên tỉnh": ["Phường/Xã", ...] } — tải 1 lần, dùng chung cho mọi form.
  let wardData = null;
  const loadWards = () => wardData || (wardData = fetch('/assets/data/vn-wards.json', { credentials: 'same-origin' })
    .then((r) => (r.ok ? r.json() : {})).catch(() => ({})));

  // Đổ danh sách phường/xã của tỉnh vào <select data-ward-select>, chọn sẵn value (giá trị cũ không có trong danh mục vẫn giữ làm 1 lựa chọn)
  function fillWards(select, province, value) {
    if (!select) return Promise.resolve();
    return loadWards().then((data) => {
      const wards = (province && data[province]) || [];
      select.innerHTML = '';
      const first = document.createElement('option');
      first.value = '';
      first.textContent = province ? 'Chọn phường/xã' : 'Chọn tỉnh/thành trước';
      select.appendChild(first);
      wards.forEach((w) => { const o = document.createElement('option'); o.textContent = w; select.appendChild(o); });
      if (value && !wards.includes(value)) { const o = document.createElement('option'); o.textContent = value; select.appendChild(o); }
      select.value = value || '';
      select.disabled = !province && !value;
    });
  }
  window.ichiFillWards = fillWards;

  function initWardSelects() {
    $$('select[data-ward-select]').forEach((ward) => {
      const province = ward.form && ward.form.querySelector('[name="Province"]');
      if (!province) return;
      fillWards(ward, province.value, ward.dataset.value || ward.value);
      province.addEventListener('change', () => fillWards(ward, province.value, ''));
    });
  }
  /* #endregion */

  /* #region CHECKOUT-PAGE */
  // Hàm khởi tạo lựa chọn vận chuyển
  // Công dụng: Đổi trạng thái chọn (is-active + icon) giữa tiêu chuẩn/hỏa tốc. Phí ship + tổng tiền xem trước do script
  // riêng của Views/Checkout/Index.cshtml tính theo ShippingMethods (B3) — hàm này chỉ lo phần giao diện.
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
    });
  }

  // Hàm khởi tạo lựa chọn thanh toán
  // Công dụng: Đổi trạng thái chọn giữa các phương thức (giá trị gửi server do script của Views/Checkout/Index.cshtml ghi vào ô ẩn)
  function initCheckoutPayment() {
    const wrap = $('#paymentOptions'); if (!wrap) return;
    wrap.addEventListener('click', (e) => {
      const option = e.target.closest('.payment-option'); if (!option) return;
      $$('.payment-option', wrap).forEach((item) => item.classList.remove('is-active'));
      option.classList.add('is-active');
    });
  }

  // Hàm khởi tạo trang thanh toán
  // Công dụng: Gắn tương tác chọn vận chuyển/thanh toán (coupon, tổng tiền, đặt hàng do Views/Checkout/Index.cshtml + server lo)
  function initCheckoutPage() {
    if (!$('.checkout-page')) return;
    initCheckoutShipping();
    initCheckoutPayment();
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

  /* #region ERROR-PAGE */
  // Hàm khởi tạo chiều sâu tương tác trang 404
  // Công dụng: Cho khung mô hình phản hồi nhẹ theo con trỏ trên desktop, không chạy trên mobile hoặc chế độ giảm chuyển động.
  function initErrorPageEffects() {
    const page = $('.error-page');
    if (!page) return;
    // Nút "Quay lại" (thiết kế gốc dùng onclick nội tuyến — bản MVC gắn ở đây)
    $('[data-history-back]', page)?.addEventListener('click', () => history.back());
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

  /* #endregion */

  document.addEventListener('DOMContentLoaded', function () {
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
    initCheckoutPage();
    initWardSelects();
    initProfileAccount();
    initOrderHistoryTabs();
    initErrorPageEffects();
    initAuthPage();
    initContactTabs();
    initMotionEnhancements();
    initAboutPageEffects();
  });
})();
