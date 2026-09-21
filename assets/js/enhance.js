/* ichiE Shop — Premium polish layer (enhance.js)
   Lớp nâng cấp trải nghiệm, ĐỘC LẬP với main.js: toast, skeleton ảnh (blur-up),
   stepper động, count-up số liệu, hiệu ứng nhấn số lượng, thanh freeship.
   Mọi tính năng bọc try/catch riêng -> một lỗi không làm hỏng phần còn lại.
   Không phụ thuộc thư viện ngoài. */
(function () {
  'use strict';
  var doc = document;
  var reduce = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  var $$ = function (sel, ctx) { return Array.prototype.slice.call((ctx || doc).querySelectorAll(sel)); };
  function safe(fn) { try { fn(); } catch (e) { /* tránh vỡ trang vì 1 hiệu ứng */ } }

  /* ============================ TOAST ============================ */
  var toastHost = null;
  function ensureToastHost() {
    if (toastHost && doc.body.contains(toastHost)) return toastHost;
    toastHost = doc.createElement('div');
    toastHost.className = 'ichi-toasts';
    toastHost.setAttribute('aria-live', 'polite');
    doc.body.appendChild(toastHost);
    return toastHost;
  }
  var TOAST_ICON = { success: 'fa-circle-check', info: 'fa-circle-info', warn: 'fa-triangle-exclamation', error: 'fa-circle-xmark' };
  function ichiToast(message, type) {
    type = type || 'success';
    var host = ensureToastHost();
    var el = doc.createElement('div');
    el.className = 'ichi-toast ichi-toast--' + type;
    el.innerHTML = '<i class="fa-solid ' + (TOAST_ICON[type] || TOAST_ICON.info) + '"></i><span></span>';
    el.querySelector('span').textContent = message;
    host.appendChild(el);
    requestAnimationFrame(function () { el.classList.add('is-in'); });
    var ttl = setTimeout(close, 2600);
    function close() {
      clearTimeout(ttl);
      el.classList.remove('is-in');
      el.classList.add('is-out');
      setTimeout(function () { if (el.parentNode) el.parentNode.removeChild(el); }, 320);
    }
    el.addEventListener('click', close);
    return el;
  }
  window.ichiToast = ichiToast;

  // Hook toast vào các hành động sẵn có (bubble-phase, chạy SAU main.js -> đọc đúng trạng thái)
  function initToastHooks() {
    doc.addEventListener('click', function (e) {
      var t = e.target;
      if (t.closest('.js-add') || t.closest('.js-detail-add')) { ichiToast('Đã thêm vào giỏ hàng', 'success'); return; }
      if (t.closest('.js-detail-buy')) { ichiToast('Đang chuyển đến thanh toán…', 'info'); return; }
      if (t.closest('.js-rm') || t.closest('.cart-page-item__remove')) { ichiToast('Đã xoá khỏi giỏ hàng', 'info'); return; }
      var clearBtn = t.closest('.cart-list__head button');
      if (clearBtn) { ichiToast('Đã xoá toàn bộ giỏ hàng', 'info'); return; }
      var wish = t.closest('.js-wish');
      if (wish) { ichiToast(wish.classList.contains('is-active') ? 'Đã thêm vào yêu thích' : 'Đã bỏ khỏi yêu thích', 'success'); return; }
    });
  }

  /* ==================== SKELETON / BLUR-UP ẢNH ==================== */
  // Bọc ảnh trong .card__media, gallery, item giỏ/checkout bằng shimmer cho tới khi ảnh tải xong.
  var MEDIA_SEL = '.card__media, .product-detail__image, .product-detail__slide, .cart-page-item__media, .checkout-summary__item div, .order-product-line a, .cart-mini-card, .account-wishlist-card';
  function applyMediaSkeleton(scope) {
    $$(MEDIA_SEL, scope).forEach(function (wrap) {
      if (wrap.dataset.skel) return;
      var img = wrap.querySelector('img');
      if (!img) return;
      wrap.dataset.skel = '1';
      wrap.classList.add('media-skel');
      var done = function () { wrap.classList.add('is-loaded'); };
      if (img.complete && img.naturalWidth > 0) { done(); }
      else { img.addEventListener('load', done, { once: true }); img.addEventListener('error', done, { once: true }); }
    });
  }

  /* ==================== STEPPER ĐỘNG ==================== */
  // Đổ màu các đoạn nối nằm trước/đúng bước hiện tại + pulse ở chấm active (pulse do CSS lo).
  function initTrackers() {
    $$('.order-tracker, .detail-tracker').forEach(function (tr) {
      var kids = Array.prototype.slice.call(tr.children);
      // tìm vị trí bước "active" cuối cùng
      var lastActive = -1;
      kids.forEach(function (k, i) {
        var isStep = k.classList.contains('order-tracker__step') || k.tagName === 'SPAN';
        if (isStep && (k.classList.contains('is-active') || k.classList.contains('is-done'))) lastActive = i;
      });
      kids.forEach(function (k, i) {
        var isLine = k.classList.contains('order-tracker__line') || (k.tagName === 'I');
        if (isLine && i < lastActive) k.classList.add('is-active');
      });
    });
  }

  /* ==================== THANH FREESHIP ==================== */
  function refreshShip() {
    $$('.ship-progress').forEach(function (box) {
      var bar = box.querySelector('.ship-progress__bar span');
      if (!bar) return;
      var w = parseFloat(bar.style.width) || 0;
      box.classList.toggle('is-complete', w >= 99.5);
    });
  }
  function initShip() {
    refreshShip();
    var box = doc.querySelector('.ship-progress');
    if (box && 'MutationObserver' in window) {
      new MutationObserver(refreshShip).observe(box, { attributes: true, subtree: true, attributeFilter: ['style'] });
    }
  }

  /* ==================== ĐẾM SỐ (COUNT-UP) ==================== */
  var COUNT_SEL = '.summary-total strong, .checkout-summary__total strong, .payment-summary__total strong, .order-success-summary__price, .account-stat-card strong';
  function parseNum(text) {
    var m = String(text).match(/^(\D*)([\d.,]+)(.*)$/s);
    if (!m) return null;
    var digits = m[2].replace(/[.,\s]/g, '');
    if (!digits) return null;
    return { prefix: m[1], value: parseInt(digits, 10), suffix: m[3] };
  }
  function countUp(el) {
    if (el.dataset.counted) return;
    var parsed = parseNum(el.textContent);
    if (!parsed || el.childElementCount > 0) return;
    el.dataset.counted = '1';
    el.classList.add('is-countup');
    if (reduce) return; // giữ nguyên giá trị, không animate
    var dur = 950, start = null, from = 0, to = parsed.value, finished = false;
    var render = function (v) { el.textContent = parsed.prefix + v.toLocaleString('vi-VN') + parsed.suffix; };
    var finish = function () { if (finished) return; finished = true; render(to); };
    render(0);
    function tick(ts) {
      if (finished) return;
      if (start === null) start = ts;
      var p = Math.min(1, (ts - start) / dur);
      var eased = 1 - Math.pow(1 - p, 3);
      render(Math.round(from + (to - from) * eased));
      if (p < 1) requestAnimationFrame(tick); else finish();
    }
    requestAnimationFrame(tick);
    // An toàn: nếu rAF bị treo (tab nền/headless) vẫn đặt giá trị cuối, không bao giờ kẹt ở 0
    setTimeout(finish, dur + 600);
  }
  var cuIO = null;
  function inViewport(el) {
    var r = el.getBoundingClientRect();
    if (r.width === 0 && r.height === 0) return false;
    return r.top < (window.innerHeight || 0) && r.bottom > 0;
  }
  function scanCountUp() {
    var els = $$(COUNT_SEL).filter(function (el) { return !el.dataset.cuObs && !el.dataset.counted; });
    if (!els.length) return;
    var useIO = 'IntersectionObserver' in window;
    if (useIO && !cuIO) {
      cuIO = new IntersectionObserver(function (entries) {
        entries.forEach(function (en) { if (en.isIntersecting) { countUp(en.target); cuIO.unobserve(en.target); } });
      }, { threshold: 0.35 });
    }
    els.forEach(function (el) {
      el.dataset.cuObs = '1';
      if (inViewport(el)) { countUp(el); }      // đã hiện -> đếm ngay (không phụ thuộc IO)
      else if (useIO) { cuIO.observe(el); }     // dưới màn hình -> đợi cuộn tới
      else { countUp(el); }
    });
  }

  /* ==================== POP SỐ LƯỢNG ==================== */
  function initQtyPop() {
    doc.addEventListener('click', function (e) {
      var btn = e.target.closest('.qty-control button, .cart-line__qty button, .detail-qty-btn, .cart-page-qty, .js-inc, .js-dec');
      if (!btn) return;
      var wrap = btn.parentNode;
      var num = wrap && wrap.querySelector('span');
      if (!num) return;
      num.classList.remove('qty-pop'); void num.offsetWidth; num.classList.add('qty-pop');
    });
  }

  /* ==================== NÚT LOADING (tiện ích dùng lại) ==================== */
  window.ichiButtonLoading = function (btn, on) {
    if (!btn) return;
    btn.classList.toggle('is-loading', on !== false);
    if (on === false) btn.classList.remove('is-loading');
  };

  /* ==================== PHẢN HỒI FORM (toast + nút loading) ==================== */
  // Các form demo dùng onsubmit="return false" nên không reload -> bổ sung phản hồi tức thì.
  function initFormFeedback() {
    doc.addEventListener('submit', function (e) {
      var form = e.target;
      if (!form || form.nodeName !== 'FORM') return;
      if (form.id === 'contactForm') {
        var btn = form.querySelector('.contact-form__submit');
        if (btn) { btn.classList.add('is-loading'); setTimeout(function () { btn.classList.remove('is-loading'); }, 760); }
        ichiToast('Đã gửi yêu cầu — ichiE phản hồi trong 24 giờ', 'success');
      } else if (form.classList.contains('newsletter')) {
        var inp = form.querySelector('input');
        var ok = inp && inp.value.trim();
        ichiToast(ok ? 'Đã đăng ký nhận tin ✓' : 'Vui lòng nhập email của bạn', ok ? 'success' : 'warn');
        if (ok) inp.value = '';
      } else if (form.classList.contains('showcase-form') || form.classList.contains('contact-form')) {
        ichiToast('Đã gửi thông tin thành công', 'success');
      }
    });
  }

  /* ==================== AOS REVEAL (vá lỗi nội dung render động) ==================== */
  // AOS.init() chạy trước khi main.js render lưới -> thẻ kẹt opacity:0. Gọi refreshHard()
  // sau khi render + gắn lại data-aos cho thẻ mới (lọc/đổi trang) để reveal luôn hoạt động.
  var REVEAL_GROUPS = [['.catalog-card', 55], ['.cart-page-item', 60], ['.cart-mini-card', 55]];
  function tagReveal() {
    REVEAL_GROUPS.forEach(function (g) {
      $$(g[0]).forEach(function (el, i) {
        if (el.hasAttribute('data-aos')) return;
        el.setAttribute('data-aos', 'fade-up');
        el.setAttribute('data-aos-delay', String(Math.min(i * g[1], 420)));
      });
    });
  }
  function refreshAOS() { if (window.AOS && window.AOS.refreshHard) window.AOS.refreshHard(); }
  // Lưới an toàn: tự reveal mọi phần tử [data-aos] đang nằm trong viewport mà chưa hiện.
  // Đảm bảo KHÔNG bao giờ có phần tử kẹt ẩn dù AOS bỏ sót (init sai thời điểm, cuộn nhanh…).
  function revealInView() {
    var vh = window.innerHeight || doc.documentElement.clientHeight || 0;
    $$('[data-aos]:not(.aos-animate)').forEach(function (el) {
      var r = el.getBoundingClientRect();
      if (r.width === 0 && r.height === 0) return;
      if (r.top < vh * 0.92 && r.bottom > 0) el.classList.add('aos-init', 'aos-animate');
    });
  }
  var revealTick = false;
  function onScrollReveal() {
    if (revealTick) return; revealTick = true;
    requestAnimationFrame(function () { revealTick = false; safe(revealInView); });
  }

  /* ==================== KHỞI CHẠY ==================== */
  function boot() {
    safe(initToastHooks);
    safe(function () { applyMediaSkeleton(doc); });
    safe(initTrackers);
    safe(initShip);
    safe(scanCountUp);
    safe(initQtyPop);
    safe(initFormFeedback);
    // Sau khi main.js đã render xong -> gắn data-aos cho thẻ động, refresh AOS, reveal phần đang hiện.
    safe(function () { setTimeout(function () { tagReveal(); refreshAOS(); revealInView(); }, 60); });
    safe(function () { setTimeout(revealInView, 700); }); // chốt chặn lần 2 cho nội dung render trễ
    // Lưới an toàn theo scroll/resize: phần tử vào viewport luôn được hiện.
    window.addEventListener('scroll', onScrollReveal, { passive: true });
    window.addEventListener('resize', onScrollReveal, { passive: true });
    // Theo dõi DOM để áp skeleton + count-up cho nội dung render động (lọc sản phẩm, render giỏ…)
    // Debounce: count-up đổi textContent mỗi frame -> tránh quét lại DOM liên tục.
    if ('MutationObserver' in window) {
      var pending = 0;
      var flush = function () {
        pending = 0;
        safe(function () { applyMediaSkeleton(doc); }); safe(refreshShip); safe(scanCountUp);
        safe(tagReveal); safe(refreshAOS); safe(revealInView);
      };
      var mo = new MutationObserver(function (muts) {
        var added = false;
        for (var i = 0; i < muts.length; i++) { if (muts[i].addedNodes && muts[i].addedNodes.length) { added = true; break; } }
        if (added && !pending) pending = setTimeout(flush, 160);
      });
      safe(function () { mo.observe(doc.body, { childList: true, subtree: true }); });
    }
  }
  if (doc.readyState === 'loading') doc.addEventListener('DOMContentLoaded', boot); else boot();
})();
