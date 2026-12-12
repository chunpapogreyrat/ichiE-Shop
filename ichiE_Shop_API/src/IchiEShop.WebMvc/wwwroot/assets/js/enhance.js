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
      if (t.closest('.js-add')) return;   // main.js tự báo "Đã thêm"/lỗi theo kết quả thật từ server
      if (t.closest('.js-detail-buy')) { ichiToast('Đang chuyển đến thanh toán…', 'info'); return; }
      if (t.closest('.js-rm') || t.closest('.cart-page-item__remove')) { ichiToast('Đã xoá khỏi giỏ hàng', 'info'); return; }
      var clearBtn = t.closest('.cart-list__head button');
      if (clearBtn) { ichiToast('Đã xoá toàn bộ giỏ hàng', 'info'); return; }
      var wish = t.closest('.js-wish');
      if (wish) {
        // Khách chưa đăng nhập bị chuyển sang trang đăng nhập (main.js) nên không có trạng thái để báo.
        if (wish.dataset.productId && doc.body.dataset.auth !== '1') { ichiToast('Đăng nhập để lưu sản phẩm yêu thích', 'info'); return; }
        ichiToast(wish.classList.contains('is-active') ? 'Đã thêm vào yêu thích' : 'Đã bỏ khỏi yêu thích', 'success');
        return;
      }
    });
  }

  /* ==================== SKELETON / BLUR-UP ẢNH ==================== */
  // Bọc ảnh trong product card, gallery, item giỏ/checkout bằng shimmer cho tới khi ảnh tải xong.
  var MEDIA_SEL = '.product-card__media, .card__media, .product-detail__image, .product-detail__slide, .cart-page-item__media, .checkout-summary__item div, .order-product-line a, .cart-mini-card, .account-wishlist-card';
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

  /* ==================== FORM NHẬN TIN Ở FOOTER ==================== */
  // Đăng ký nhận thư quảng cáo (/Newsletter/Subscribe): server gửi thư xác nhận, khách bấm trong thư mới nhận tin
  // (đồng ý trước theo Nghị định 91/2020). Câu trả lời luôn như nhau, không lộ email nào đã đăng ký.
  function initFormFeedback() {
    doc.addEventListener('submit', function (e) {
      var form = e.target;
      if (!form || form.nodeName !== 'FORM' || !form.classList.contains('newsletter')) return;
      e.preventDefault();
      var inp = form.querySelector('input[type="email"]');
      var email = inp ? inp.value.trim() : '';
      if (!email || (inp && !inp.validity.valid)) { ichiToast('Vui lòng nhập email hợp lệ', 'warn'); return; }
      var btn = form.querySelector('button');
      if (btn) btn.disabled = true;
      fetch('/Cart/Token', { credentials: 'same-origin', cache: 'no-store' })
        .then(function (r) { return r.json(); })
        .then(function (t) {
          var body = new URLSearchParams({ __RequestVerificationToken: t.token, email: email });
          return fetch('/Newsletter/Subscribe', { method: 'POST', body: body, credentials: 'same-origin', headers: { 'X-Requested-With': 'XMLHttpRequest' } });
        })
        .then(function (r) { return r.json(); })
        .then(function (d) {
          if (d.success) { ichiToast(d.message || 'Đã gửi thư xác nhận — bạn kiểm tra hộp thư nhé', 'success'); inp.value = ''; }
          else ichiToast(d.message || 'Chưa đăng ký được, bạn thử lại sau nhé', 'warn');
        })
        .catch(function () { ichiToast('Chưa đăng ký được. Bạn kiểm tra kết nối rồi thử lại nhé', 'warn'); })
        .then(function () { if (btn) btn.disabled = false; });
    });
  }

  /* ==================== AOS REVEAL (vá lỗi nội dung render động) ==================== */
  // AOS.init() chạy trước khi main.js render lưới -> thẻ kẹt opacity:0. Gọi refreshHard()
  // sau khi render + gắn lại data-aos cho thẻ mới (lọc/đổi trang) để reveal luôn hoạt động.
  /* ==================== FLOATING CHATBOT ==================== */
  function initChatbot() {
    if (!doc.body || doc.querySelector('.chatbot-widget')) return;
    // Hai hướng: hỏi nhanh trợ lý AI (giới hạn câu mỗi ngày) hoặc nhắn thẳng người của shop qua Zalo / Messenger.
    var contactButtons =
      '<div class="chatbot-people">' +
        '<a class="chatbot-person chatbot-person--zalo" href="' + (doc.body.dataset.zalo || '/Home/Contact') + '" target="_blank" rel="noopener noreferrer" aria-label="Nhắn Zalo cho shop"><i class="fa-solid fa-comment" aria-hidden="true"></i> Zalo</a>' +
        '<a class="chatbot-person chatbot-person--messenger" href="' + (doc.body.dataset.messenger || '/Home/Contact') + '" target="_blank" rel="noopener noreferrer" aria-label="Nhắn Messenger cho shop"><i class="fa-brands fa-facebook-messenger" aria-hidden="true"></i> Messenger</a>' +
      '</div>';
    var root = doc.createElement('section');
    root.className = 'chatbot-widget';
    root.setAttribute('aria-label', 'Trợ lý hỗ trợ ichiE Shop');
    root.innerHTML =
      '<div class="chatbot-panel" id="ichiChatbotPanel" data-view="home" aria-hidden="true">' +
        '<div class="chatbot-header">' +
          '<button class="chatbot-head-btn chatbot-back" type="button" aria-label="Quay lại"><i class="fa-solid fa-arrow-left"></i></button>' +
          '<div class="chatbot-title"><strong id="chatbotTitle">ichiE Support</strong><span class="chatbot-status">Nhân viên: 8:30 – 21:00</span></div>' +
          '<button class="chatbot-head-btn" type="button" data-chat-go="track" aria-label="Theo dõi đơn hàng"><i class="fa-solid fa-bag-shopping"></i></button>' +
          '<button class="chatbot-head-btn chatbot-close" type="button" aria-label="Đóng chatbot"><i class="fa-solid fa-xmark"></i></button>' +
        '</div>' +
        '<div class="chatbot-body">' +
          '<div class="chatbot-view is-active" data-chat-view="home">' +
            '<h3 class="chatbot-hello">Xin chào!</h3>' +
            '<p class="chatbot-muted">Shop giúp gì được cho bạn?</p>' +
            '<div class="chatbot-card" data-chat-ai>' +
              '<h4><i class="fa-solid fa-wand-magic-sparkles" aria-hidden="true"></i> Hỏi nhanh trợ lý AI</h4>' +
              '<p class="chatbot-muted">Gợi ý vài món hợp ý bạn, trả lời về giá, giao hàng và đổi trả. <span data-chat-quota></span></p>' +
              '<div class="chatbot-actions"><button class="chatbot-action" type="button" data-chat-go="chat">Hỏi ngay</button></div>' +
            '</div>' +
            '<div class="chatbot-card">' +
              '<h4><i class="fa-solid fa-user-group" aria-hidden="true"></i> Gặp nhân viên hoặc chủ shop</h4>' +
              '<p class="chatbot-muted">Nhắn trực tiếp để đặt hàng, hỏi đơn hay nhờ tư vấn kỹ hơn.</p>' +
              contactButtons +
            '</div>' +
            '<div class="chatbot-card">' +
              '<button class="chatbot-row" type="button" data-chat-go="track"><span><strong>Theo dõi đơn hàng</strong><span>Kiểm tra trạng thái giao hàng của bạn</span></span><i class="fa-solid fa-chevron-right"></i></button>' +
              '<button class="chatbot-row" type="button" data-chat-go="help"><span><strong>Trung tâm trợ giúp</strong><span>Chính sách đổi trả, bảo quản, pre-order</span></span><i class="fa-solid fa-chevron-right"></i></button>' +
            '</div>' +
          '</div>' +
          '<div class="chatbot-view chatbot-view--chat" data-chat-view="chat">' +
            '<div class="chatbot-chat" id="chatbotMessages" role="log" aria-live="polite" tabindex="0" aria-label="Cuộc trò chuyện với trợ lý AI"></div>' +
            '<form class="chatbot-send" id="chatbotSend">' +
              '<input class="chatbot-input" id="chatbotText" type="text" maxlength="500" placeholder="Nhập câu hỏi của bạn" aria-label="Câu hỏi cho trợ lý AI" autocomplete="off" enterkeyhint="send">' +
              '<button type="submit" aria-label="Gửi câu hỏi"><i class="fa-solid fa-paper-plane"></i></button>' +
            '</form>' +
            '<p class="chatbot-note"><strong data-chat-quota></strong> <span data-chat-provider>AI</span> soạn câu trả lời nên có thể sai. Đừng nhập tên, số điện thoại hay địa chỉ.</p>' +
          '</div>' +
          '<div class="chatbot-view" data-chat-view="track">' +
            '<div class="chatbot-card">' +
              '<h4>Theo dõi đơn hàng</h4>' +
              '<form class="chatbot-form" id="chatbotTrackForm">' +
                '<input type="text" id="chatbotOrder" placeholder="Mã đơn, ví dụ ICE261015123456" autocomplete="off" maxlength="30">' +
                '<input type="tel" id="chatbotTrackContact" placeholder="Số điện thoại nhận hàng" autocomplete="tel" maxlength="20">' +
                '<button type="submit">Theo dõi</button>' +
              '</form>' +
              '<div class="chatbot-result" id="chatbotTrackResult" aria-live="polite"></div>' +
            '</div>' +
          '</div>' +
          '<div class="chatbot-view" data-chat-view="help">' +
            '<div class="chatbot-search"><input id="chatbotHelpSearch" type="search" placeholder="Tìm kiếm trợ giúp"><i class="fa-solid fa-magnifying-glass"></i></div>' +
            '<div class="chatbot-card" id="chatbotHelpList">' +
              '<button class="chatbot-row" type="button" data-help-key="giao hang"><span><strong>Giao hàng và kiểm hàng</strong><span class="chatbot-help-detail">Khi nhận hàng, bạn có thể quay video mở hộp và liên hệ shop nếu có lỗi vận chuyển.</span></span><i class="fa-solid fa-chevron-right"></i></button>' +
              '<button class="chatbot-row" type="button" data-help-key="tra gop preorder"><span><strong>Pre-order và đặt cọc</strong><span class="chatbot-help-detail">Sản phẩm pre-order sẽ được cập nhật tiến độ theo đợt hàng. Shop sẽ thông báo khi cần thanh toán phần còn lại.</span></span><i class="fa-solid fa-chevron-right"></i></button>' +
              '<button class="chatbot-row" type="button" data-help-key="doi tra bao hanh"><span><strong>Đổi trả và bảo hành</strong><span class="chatbot-help-detail">Đổi trả áp dụng cho sản phẩm lỗi sản xuất hoặc sai mẫu, cần giữ hóa đơn và tình trạng sản phẩm.</span></span><i class="fa-solid fa-chevron-right"></i></button>' +
            '</div>' +
          '</div>' +
          '<div class="chatbot-tabbar" role="tablist" aria-label="Điều hướng chatbot">' +
            '<button class="chatbot-tab is-active" type="button" data-chat-tab="home"><i class="fa-solid fa-house"></i><span>Trang chủ</span></button>' +
            '<button class="chatbot-tab" type="button" data-chat-tab="chat" data-chat-ai><i class="fa-solid fa-wand-magic-sparkles"></i><span>Hỏi AI</span></button>' +
            '<button class="chatbot-tab" type="button" data-chat-tab="track"><i class="fa-solid fa-truck-fast"></i><span>Theo dõi</span></button>' +
            '<button class="chatbot-tab" type="button" data-chat-tab="help"><i class="fa-regular fa-circle-question"></i><span>Trợ giúp</span></button>' +
          '</div>' +
        '</div>' +
      '</div>' +
      '<button class="chatbot-toggle" type="button" aria-controls="ichiChatbotPanel" aria-expanded="false" aria-label="Mở hỗ trợ trực tuyến"><i class="fa-regular fa-comment-dots"></i></button>';
    doc.body.appendChild(root);

    var panel = root.querySelector('.chatbot-panel');
    var toggle = root.querySelector('.chatbot-toggle');
    var title = root.querySelector('#chatbotTitle');
    var views = $$('.chatbot-view', root);
    var tabs = $$('.chatbot-tab', root);
    var titles = { home: 'ichiE Support', chat: 'Trợ lý AI', track: 'Theo dõi đơn hàng', help: 'Trợ giúp' };

    function setOpen(on) {
      panel.classList.toggle('is-open', on);
      root.classList.toggle('is-open', on);
      panel.setAttribute('aria-hidden', on ? 'false' : 'true');
      toggle.setAttribute('aria-expanded', on ? 'true' : 'false');
      if (on) loadStatus();
    }
    function setView(name) {
      panel.dataset.view = name;
      title.textContent = titles[name] || titles.home;
      views.forEach(function (view) { view.classList.toggle('is-active', view.dataset.chatView === name); });
      tabs.forEach(function (tab) { tab.classList.toggle('is-active', tab.dataset.chatTab === name); });
      setOpen(true);
      if (name === 'chat') openChat();
    }
    toggle.addEventListener('pointerenter', loadStatus);
    toggle.addEventListener('click', function () { setOpen(!panel.classList.contains('is-open')); });
    root.querySelector('.chatbot-close').addEventListener('click', function () { setOpen(false); });
    root.querySelector('.chatbot-back').addEventListener('click', function () { setView('home'); });
    root.addEventListener('click', function (e) {
      var go = e.target.closest('[data-chat-go]');
      if (go) setView(go.dataset.chatGo);
      var tab = e.target.closest('[data-chat-tab]');
      if (tab) setView(tab.dataset.chatTab);
      var help = e.target.closest('[data-help-key]');
      if (help) help.classList.toggle('is-open');
    });
    doc.addEventListener('keydown', function (e) { if (e.key === 'Escape') setOpen(false); });

    // POST kèm token chống CSRF: lấy token mới qua GET /Cart/Token (widget có mặt ở mọi trang, kể cả trang không có form).
    function postWithToken(url, fields) {
      return fetch('/Cart/Token', { credentials: 'same-origin', cache: 'no-store' })
        .then(function (r) { return r.json(); })
        .then(function (t) {
          var body = new URLSearchParams(fields);
          body.set('__RequestVerificationToken', t.token);
          return fetch(url, {
            method: 'POST', body: body, credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
          });
        })
        .then(function (r) { return r.json(); });
    }

    /* ---------- Trợ lý AI ---------- */
    var list = root.querySelector('#chatbotMessages');
    var send = root.querySelector('#chatbotSend');
    var input = root.querySelector('#chatbotText');
    var sendBtn = send.querySelector('button');
    var ADULT = 'ichie-assistant-18';   // khách đã trả lời câu hỏi tuổi trong tab này: 'yes' | 'no'
    var STORE = 'ichie-assistant';   // sessionStorage: bấm xem món được gợi ý rồi mở lại khung chat vẫn còn cuộc trò chuyện
    var SUGGESTIONS = ['Gundam dưới 500k cho người mới', 'Đang có món nào giảm giá?', 'Phí giao hàng và đổi trả thế nào?'];
    var turns = [];
    var statusLoad = null;
    var chatReady = false;
    var provider = 'AI';
    var adultsOnly = true;   // chưa hỏi được máy chủ thì cứ coi như cần xác nhận tuổi
    var adult = null;
    try { adult = sessionStorage.getItem(ADULT); } catch (err) { /* trình duyệt chặn lưu: hỏi lại mỗi trang */ }
    var pending = false;
    var remaining = null;

    function el(tag, className, text) {
      var node = doc.createElement(tag);
      if (className) node.className = className;
      if (text) node.textContent = text;
      return node;
    }
    function setQuota(left, limit) {
      remaining = left;
      $$('[data-chat-quota]', root).forEach(function (n) { n.textContent = 'Còn ' + left + '/' + limit + ' câu hôm nay.'; });
      syncComposer();
    }
    function syncComposer() {
      var out = remaining === 0;
      var locked = adultsOnly && adult !== 'yes';
      input.disabled = out || locked;
      input.placeholder = out ? 'Bạn đã dùng hết lượt hôm nay' : locked ? 'Dành cho người từ 18 tuổi' : 'Nhập câu hỏi của bạn';
      sendBtn.disabled = out || locked || pending;
    }
    // Hỏi máy chủ một lần khi khách sắp mở khung: shop chưa đặt khóa AI thì giấu hẳn phần AI, chỉ còn Zalo / Messenger.
    function loadStatus() {
      if (statusLoad) return statusLoad;
      statusLoad = fetch('/Home/AssistantStatus', { credentials: 'same-origin', cache: 'no-store' })
        .then(function (r) { return r.json(); })
        .then(function (d) {
          if (d.enabled) {
            provider = d.provider || provider;
            adultsOnly = d.adultsOnly;
            $$('[data-chat-provider]', root).forEach(function (n) { n.textContent = provider; });
            setQuota(d.remaining, d.limit);
            return;
          }
          $$('[data-chat-ai]', root).forEach(function (n) { n.hidden = true; });
          if (panel.dataset.view === 'chat') setView('home');
        })
        .catch(function () { statusLoad = null; });
      return statusLoad;
    }
    function addMessage(text, who) {
      var msg = list.appendChild(el('div', 'chatbot-message chatbot-message--' + who, text));
      list.scrollTop = list.scrollHeight;
      return msg;
    }
    function addPeople() {
      var box = el('div');
      box.innerHTML = contactButtons;
      list.appendChild(box.firstChild);
    }
    function addAnswer(turn) {
      addMessage(turn.reply, 'bot');
      if (turn.products && turn.products.length) {
        var group = list.appendChild(el('div', 'chatbot-products'));
        turn.products.forEach(function (p) {
          var card = group.appendChild(el('a', 'chatbot-product'));
          card.href = p.url;
          var img = card.appendChild(el('img'));
          img.src = p.image; img.alt = ''; img.width = 56; img.height = 56; img.loading = 'lazy';
          var info = card.appendChild(el('span', 'chatbot-product__info'));
          info.appendChild(el('strong', '', p.name));
          var price = info.appendChild(el('span', 'chatbot-product__price', p.price));
          if (p.oldPrice) price.appendChild(el('del', '', p.oldPrice));
          if (p.preOrder) price.appendChild(el('em', '', 'Pre-order'));
        });
      }
      if (turn.contact) addPeople();
    }
    // Điều khoản Gemini API: chỉ người từ 18 tuổi được dùng, và phải nói rõ câu hỏi được gửi cho ai.
    function showAgeCheck() {
      list.textContent = '';
      syncComposer();
      if (adult === 'no') {
        addMessage('Trợ lý AI chỉ dành cho người từ 18 tuổi. Bạn nhắn shop nhé, có người thật trả lời bạn.', 'bot');
        addPeople();
        return;
      }
      addMessage('Trợ lý dùng ' + provider + ', chỉ dành cho người từ 18 tuổi. Google có thể đọc câu hỏi để cải thiện dịch vụ, nên bạn đừng nhập tên, số điện thoại hay địa chỉ nhé.', 'bot');
      var choices = list.appendChild(el('div', 'chatbot-chips'));
      [['yes', 'Mình đủ 18 tuổi'], ['no', 'Mình chưa đủ 18 tuổi']].forEach(function (c) {
        var chip = choices.appendChild(el('button', 'chatbot-chip', c[1]));
        chip.type = 'button';
        chip.addEventListener('click', function () {
          adult = c[0];
          try { sessionStorage.setItem(ADULT, adult); } catch (err) { /* hỏi lại ở trang sau */ }
          renderChat();
        });
      });
    }
    function openChat() { loadStatus().then(renderChat); }
    function renderChat() {
      if (!chatReady && adultsOnly && adult !== 'yes') { showAgeCheck(); return; }
      if (!chatReady) {
        chatReady = true;
        list.textContent = '';
        syncComposer();
        try { turns = JSON.parse(sessionStorage.getItem(STORE)) || []; } catch (err) { turns = []; }
        addMessage('Xin chào, mình là Ichi, trợ lý AI của ichiE Shop. Bạn cho mình biết dòng mô hình hoặc tầm giá, mình gợi ý vài món đang có nhé.', 'bot');
        if (turns.length) {
          turns.forEach(function (t) { addMessage(t.q, 'user'); addAnswer(t); });
        } else {
          var chips = list.appendChild(el('div', 'chatbot-chips'));
          SUGGESTIONS.forEach(function (text) {
            var chip = chips.appendChild(el('button', 'chatbot-chip', text));
            chip.type = 'button';
            chip.addEventListener('click', function () { ask(text); });
          });
        }
        if (remaining === 0) addPeople();
      }
      list.scrollTop = list.scrollHeight;
      // Máy tính: đặt sẵn con trỏ. Điện thoại thì không, kẻo bàn phím bật lên che mất nội dung.
      if (window.matchMedia('(hover: hover)').matches) input.focus({ preventScroll: true });
    }
    function ask(text) {
      if (pending || remaining === 0 || !text) return;
      pending = true;
      syncComposer();
      var chips = list.querySelector('.chatbot-chips');
      if (chips) chips.remove();
      var mine = addMessage(text, 'user');
      input.value = '';
      var typing = addMessage('', 'bot');
      typing.classList.add('chatbot-message--typing');
      typing.setAttribute('aria-label', 'Ichi đang trả lời');
      typing.innerHTML = '<i></i><i></i><i></i>';

      var history = turns.slice(-3).map(function (t) {
        return { question: t.q, reply: t.reply, productIds: (t.products || []).map(function (p) { return p.id; }), contactShop: !!t.contact };
      });
      postWithToken('/Home/AskAssistant', { question: text, history: JSON.stringify(history), adult: adult === 'yes' }).then(function (d) {
        typing.remove();
        if (!d.success) throw new Error(d.message || '');
        var turn = { q: text, reply: d.reply, products: d.products, contact: d.contactShop };
        addAnswer(turn);
        setQuota(d.remaining, d.limit);
        if (d.remaining === 0 && !turn.contact) addPeople();   // vừa dùng câu cuối cùng trong ngày
        if (d.answered) {
          turns = turns.concat(turn).slice(-10);
          try { sessionStorage.setItem(STORE, JSON.stringify(turns)); } catch (err) { /* trình duyệt chặn lưu: bỏ qua */ }
        } else {
          input.value = text;
        }
      }).catch(function (err) {
        typing.remove();
        // Lỗi mạng là TypeError của trình duyệt (tiếng Anh); lỗi từ máy chủ mang sẵn câu tiếng Việt.
        addMessage((err instanceof TypeError || err instanceof SyntaxError ? '' : err.message) || 'Chưa gửi được câu hỏi. Bạn kiểm tra kết nối rồi thử lại nhé.', 'bot');
        input.value = text;
      }).then(function () {
        pending = false;
        syncComposer();
        // Câu hỏi lên đầu khung để đọc câu trả lời từ trên xuống.
        list.scrollTop = mine.offsetTop - 10;
      });
    }
    send.addEventListener('submit', function (e) {
      e.preventDefault();
      ask(input.value.trim());
    });

    root.querySelector('#chatbotTrackForm').addEventListener('submit', function (e) {
      e.preventDefault();
      var result = root.querySelector('#chatbotTrackResult');
      var code = root.querySelector('#chatbotOrder').value.trim();
      var phone = root.querySelector('#chatbotTrackContact').value.trim();
      var show = function (text) { result.textContent = text; result.classList.add('is-visible'); };
      if (!code || !phone) { show('Nhập mã đơn và số điện thoại nhận hàng.'); return; }
      show('Đang tra cứu…');
      postWithToken('/Home/TrackOrder', { code: code, phone: phone }).then(function (d) {
        show(d.success
          ? 'Đơn ' + d.code + ' (đặt ' + d.createdAt + '): ' + d.status + ' · ' + d.items + ' sản phẩm · ' + d.total + (d.payment ? ' · ' + d.payment : '')
          : (d.message || 'Không tìm thấy đơn.'));
      }).catch(function () { show('Chưa tra cứu được. Bạn kiểm tra kết nối rồi thử lại nhé.'); });
    });
    root.querySelector('#chatbotHelpSearch').addEventListener('input', function (e) {
      var q = e.target.value.trim().toLowerCase();
      $$('[data-help-key]', root).forEach(function (row) {
        row.style.display = row.dataset.helpKey.indexOf(q) >= 0 || row.textContent.toLowerCase().indexOf(q) >= 0 ? '' : 'none';
      });
    });
  }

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
    safe(initChatbot);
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
