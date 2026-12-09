/* Thư quảng cáo (Admin): xem trước khi đang soạn, chọn sản phẩm, theo dõi tiến độ gửi. */
(function () {
  'use strict';
  var MAX_PRODUCTS = 6;

  function debounce(fn, ms) {
    var t;
    return function () { clearTimeout(t); t = setTimeout(fn, ms); };
  }

  function money(v) {
    return Number(v || 0).toLocaleString('vi-VN') + 'đ';
  }

  /* ---------- Form soạn thư ---------- */
  var form = document.getElementById('campaignForm');
  if (form) {
    var frame = document.querySelector('[data-preview-frame]');
    var subjectEl = document.querySelector('[data-preview-subject]');
    var chips = form.querySelector('[data-product-chips]');
    var results = form.querySelector('[data-product-results]');
    var search = form.querySelector('[data-product-search]');

    var refresh = debounce(function () {
      var body = new URLSearchParams(new FormData(form));
      fetch(form.dataset.previewUrl, { method: 'POST', body: body, credentials: 'same-origin', headers: { 'X-Requested-With': 'XMLHttpRequest' } })
        .then(function (r) { return r.json(); })
        .then(function (d) {
          if (d.success) {
            frame.srcdoc = d.html;
            subjectEl.textContent = d.subject;
          } else {
            subjectEl.textContent = d.message || 'Chưa xem trước được';
          }
        })
        .catch(function () { subjectEl.textContent = 'Chưa xem trước được (mất kết nối?)'; });
    }, 600);

    form.addEventListener('input', function (e) {
      if (e.target === search) return;
      refresh();
    });

    function chosenIds() {
      return Array.prototype.map.call(chips.querySelectorAll('input[name="ProductIds"]'), function (i) { return i.value; });
    }

    function addChip(p) {
      if (chosenIds().indexOf(String(p.id)) >= 0) return;
      if (chosenIds().length >= MAX_PRODUCTS) { alert('Tối đa ' + MAX_PRODUCTS + ' sản phẩm trong một thư.'); return; }
      var el = document.createElement('div');
      el.className = 'mail-chip';
      el.innerHTML = '<img alt=""><span class="mail-chip__name"></span><span class="admin-muted"></span>' +
        '<input type="hidden" name="ProductIds">' +
        '<button type="button" class="admin-icon-btn admin-icon-btn--danger" data-remove title="Bỏ khỏi thư"><i class="fa-solid fa-xmark"></i></button>';
      var img = el.querySelector('img');
      img.src = p.image || '/assets/images/placeholder.svg';
      img.onerror = function () { this.onerror = null; this.src = '/assets/images/placeholder.svg'; };
      el.querySelector('.mail-chip__name').textContent = p.name;
      el.querySelector('.admin-muted').textContent = money(p.price);
      el.querySelector('input').value = p.id;
      chips.appendChild(el);
      refresh();
    }

    chips.addEventListener('click', function (e) {
      var btn = e.target.closest('[data-remove]');
      if (!btn) return;
      btn.closest('.mail-chip').remove();
      refresh();
    });

    function doSearch() {
      var q = search.value.trim();
      results.innerHTML = '<span class="admin-muted">Đang tìm...</span>';
      fetch(form.dataset.searchUrl + '?q=' + encodeURIComponent(q), { credentials: 'same-origin' })
        .then(function (r) { return r.json(); })
        .then(function (items) {
          results.innerHTML = '';
          if (!items.length) { results.innerHTML = '<span class="admin-muted">Không thấy sản phẩm nào.</span>'; return; }
          items.forEach(function (p) {
            var b = document.createElement('button');
            b.type = 'button';
            b.className = 'mail-picker__item';
            b.innerHTML = '<img alt=""><span class="mail-chip__name"></span><span class="admin-muted"></span><i class="fa-solid fa-plus"></i>';
            var img = b.querySelector('img');
            img.src = p.image || '/assets/images/placeholder.svg';
            img.onerror = function () { this.onerror = null; this.src = '/assets/images/placeholder.svg'; };
            b.querySelector('.mail-chip__name').textContent = p.name;
            b.querySelector('.admin-muted').textContent = money(p.price);
            b.addEventListener('click', function () { addChip(p); b.remove(); });
            results.appendChild(b);
          });
        })
        .catch(function () { results.innerHTML = '<span class="admin-muted">Không tìm được, thử lại sau.</span>'; });
    }

    search.addEventListener('keydown', function (e) {
      if (e.key === 'Enter') { e.preventDefault(); doSearch(); }
    });
    form.querySelector('[data-product-search-btn]').addEventListener('click', doSearch);

    refresh();
  }

  /* ---------- Tiến độ gửi ---------- */
  var box = document.querySelector('[data-campaign-progress]');
  if (box && box.dataset.status === 'Sending') {
    var timer = setInterval(function () {
      fetch(box.dataset.url, { credentials: 'same-origin', cache: 'no-store' })
        .then(function (r) { return r.json(); })
        .then(function (d) {
          var done = d.sent + d.failed + d.skipped;
          box.querySelector('[data-p-bar]').style.width = (d.totalRecipients ? Math.round(100 * done / d.totalRecipients) : 0) + '%';
          box.querySelector('[data-p-sent]').textContent = d.sent;
          box.querySelector('[data-p-pending]').textContent = d.pending;
          box.querySelector('[data-p-failed]').textContent = d.failed;
          box.querySelector('[data-p-skipped]').textContent = d.skipped;
          if (d.status !== 'Sending') { clearInterval(timer); location.reload(); }
        })
        .catch(function () { /* thử lại nhịp sau */ });
    }, 4000);
  }
})();
