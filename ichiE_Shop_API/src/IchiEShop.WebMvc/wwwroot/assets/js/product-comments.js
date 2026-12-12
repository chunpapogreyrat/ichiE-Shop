/* Bình luận sản phẩm (tab "Bình luận" ở trang chi tiết): gửi, trả lời, xóa, xem thêm.
   Gửi qua window.ichiPostCart của main.js để dùng chung cơ chế xin lại token CSRF khi trang mở đã lâu. */
(function () {
  const panel = document.getElementById('detailComments');
  const list = document.getElementById('commentList');
  if (!panel || !list) return;
  const productId = panel.dataset.productId;
  const form = document.getElementById('commentForm');
  const toast = (msg, type) => { if (window.ichiToast) window.ichiToast(msg, type); };

  const page = (n) => fetch(`/Products/Comments?id=${productId}&page=${n}`, {
    headers: { 'X-Requested-With': 'XMLHttpRequest' }, credentials: 'same-origin'
  }).then((r) => (r.ok ? r.text() : Promise.reject(r)));

  function setCount(n) {
    const el = document.getElementById('detailCommentCount');
    if (el && Number.isInteger(n)) el.textContent = n;
  }

  // Đọc lại từ server sau mỗi thay đổi: tên, nhãn "Đã mua hàng", quyền xóa đều do server quyết định.
  const refresh = () => page(1).then((html) => { list.innerHTML = html; });

  // Lỗi mạng / 401 / 429: server trả JSON kèm câu báo thì hiện đúng câu đó.
  function fail(err, fallback) {
    const show = (d) => {
      if (d && d.needLogin) { window.location.href = panel.dataset.loginUrl; return; }
      toast((d && d.message) || fallback, 'error');
    };
    if (err && typeof err.json === 'function') err.json().then(show, () => show(null)); else show(null);
  }

  function send(f) {
    const text = f.querySelector('textarea');
    const btn = f.querySelector('button[type="submit"]');
    const content = text.value.trim();
    if (content.length < 2) { toast('Bạn viết nội dung dài hơn một chút nhé.', 'info'); text.focus(); return; }
    if (btn.disabled) return;
    btn.disabled = true;
    const params = { productId, content };
    if (f.dataset.parentId) params.parentId = f.dataset.parentId;
    window.ichiPostCart('/Products/AddComment', params, panel).then((d) => {
      if (!d.success) { toast(d.message || 'Chưa gửi được bình luận.', 'error'); return null; }
      text.value = '';
      setCount(d.total);
      toast(d.message, 'success');
      return refresh();
    }).catch((e) => fail(e, 'Chưa gửi được bình luận. Bạn kiểm tra kết nối rồi thử lại nhé.'))
      .finally(() => { btn.disabled = false; });
  }

  if (form) form.addEventListener('submit', (e) => { e.preventDefault(); send(form); });

  // Mở ô trả lời ngay dưới cuộc trò chuyện (mỗi lúc một ô)
  function openReply(btn) {
    const old = list.querySelector('.comment-reply-form');
    if (old) old.remove();
    const f = document.createElement('form');
    f.className = 'comment-reply-form';
    f.dataset.parentId = btn.dataset.commentReply;
    f.innerHTML = '<textarea class="review-write__text" rows="2" maxlength="1000" required></textarea>'
      + '<div><button class="btn btn--primary btn--sm" type="submit">Gửi trả lời</button>'
      + '<button class="btn btn--outline btn--sm" type="button" data-comment-cancel>Hủy</button></div>';
    const text = f.querySelector('textarea');
    text.placeholder = `Trả lời ${btn.dataset.commentAuthor}...`;
    text.setAttribute('aria-label', text.placeholder);
    f.addEventListener('submit', (e) => { e.preventDefault(); send(f); });
    btn.closest('.comment-thread').appendChild(f);
    text.focus();
  }

  // Bấm "Xóa" lần đầu chỉ đổi chữ nút để hỏi lại; bấm lần hai trong 4 giây mới xóa thật.
  function remove(btn) {
    if (!btn.dataset.armed) {
      btn.dataset.armed = '1';
      btn.textContent = 'Bấm lần nữa để xóa';
      setTimeout(() => { if (btn.isConnected) { delete btn.dataset.armed; btn.textContent = 'Xóa'; } }, 4000);
      return;
    }
    btn.disabled = true;
    window.ichiPostCart('/Products/DeleteComment', { productId, id: btn.dataset.commentDelete }, panel).then((d) => {
      if (!d.success) { toast(d.message || 'Chưa xóa được bình luận.', 'error'); btn.disabled = false; return null; }
      setCount(d.total);
      toast('Đã xóa bình luận', 'success');
      return refresh();
    }).catch((e) => { btn.disabled = false; fail(e, 'Chưa xóa được bình luận. Bạn thử lại nhé.'); });
  }

  const loadMore = (btn) => {
    btn.disabled = true;
    return page(btn.dataset.commentMore).then((html) => { btn.insertAdjacentHTML('beforebegin', html); btn.remove(); })
      .catch((err) => { btn.disabled = false; throw err; });
  };

  // …#binh-luan-12 (thư báo "shop đã trả lời", trang quản trị): cuộn tới đúng cuộc trò chuyện, nằm ở trang sau thì tải thêm.
  async function showThread(id) {
    const find = () => list.querySelector(`[data-comment-thread="${id}"]`);
    for (let i = 0; i < 20 && !find(); i += 1) {
      const more = list.querySelector('[data-comment-more]');
      if (!more) return;   // đã bị ẩn hoặc xóa
      await loadMore(more);
    }
    const thread = find();
    if (!thread) return;
    thread.classList.add('is-target');
    thread.scrollIntoView({ block: 'start', behavior: 'instant' });
  }
  const target = /^#binh-luan-(\d+)$/.exec(window.location.hash);
  if (target) showThread(target[1]).catch(() => {});

  list.addEventListener('click', (e) => {
    const reply = e.target.closest('[data-comment-reply]'); if (reply) { openReply(reply); return; }
    const del = e.target.closest('[data-comment-delete]'); if (del) { remove(del); return; }
    if (e.target.closest('[data-comment-cancel]')) { e.target.closest('form').remove(); return; }
    const more = e.target.closest('[data-comment-more]');
    if (more) loadMore(more).catch((err) => fail(err, 'Chưa tải thêm được bình luận.'));
  });
})();
