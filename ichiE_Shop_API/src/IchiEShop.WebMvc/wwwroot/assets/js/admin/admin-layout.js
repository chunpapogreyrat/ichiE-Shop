// Script dùng chung của _AdminLayout: menu mobile, modal CRUD nạp qua fetch, ảnh sản phẩm trong modal, dropdown topbar, chuông thông báo, AOS.
// Tách khỏi _AdminLayout.cshtml (trước đây là <script> nội tuyến ~200 dòng).
(function () {
    /* ── Sidebar mobile toggle ── */
    var sidebar   = document.getElementById('adminSidebar');
    var backdrop  = document.getElementById('adminBackdrop');
    var toggleBtn = document.getElementById('sidebarToggle');

    function openSidebar()  { sidebar.classList.add('is-open');  backdrop.classList.add('is-open');  }
    function closeSidebar() { sidebar.classList.remove('is-open'); backdrop.classList.remove('is-open'); }

    if (toggleBtn)  toggleBtn.addEventListener('click', function () {
        sidebar.classList.contains('is-open') ? closeSidebar() : openSidebar();
    });
    if (backdrop)   backdrop.addEventListener('click', closeSidebar);

    /* ── Modal helpers (openModal / closeModal) ── */
    var modalBackdrop = document.getElementById('adminModal');

    window.openModal = function (id) {
        var target = id ? document.getElementById(id) : modalBackdrop;
        if (target) target.classList.add('is-open');
    };
    window.closeModal = function (id) {
        var target = id ? document.getElementById(id) : modalBackdrop;
        if (target) target.classList.remove('is-open');
    };

    // đóng khi click ra ngoài modal hoặc nút [data-close-modal]
    if (modalBackdrop) {
        modalBackdrop.addEventListener('click', function (e) {
            if (e.target === modalBackdrop) closeModal();
        });
    }
    document.addEventListener('click', function (e) {
        if (e.target.closest('[data-close-modal]')) closeModal();
    });

    /* ── Modal CRUD dùng chung: nút [data-modal-url] nạp form (partial) qua fetch,
          submit form trong modal bằng AJAX; JSON success → reload, HTML → swap lại (giữ lỗi validate) ── */
    var modalTitle = document.getElementById('adminModalTitle');
    var modalBody  = document.getElementById('adminModalBody');
    var modalFoot  = modalBackdrop ? modalBackdrop.querySelector('.admin-modal__foot') : null;

    document.addEventListener('click', function (e) {
        var btn = e.target.closest('[data-modal-url]');
        if (!btn) return;
        fetch(btn.dataset.modalUrl, { headers: { 'X-Requested-With': 'XMLHttpRequest' }, credentials: 'same-origin' })
            .then(function (r) { return r.text(); })
            .then(function (html) {
                modalTitle.textContent = btn.dataset.modalTitle || 'Thông tin';
                modalBody.innerHTML = html;
                modalBody.dataset.currentUrl = btn.dataset.modalUrl;   // để làm mới lại đúng form sau khi sửa ảnh (bên dưới)
                if (modalFoot) modalFoot.style.display = 'none';
                openModal();
            });
    });

    if (modalBody) {
        modalBody.addEventListener('submit', function (e) {
            var form = e.target.closest('form');
            if (!form) return;
            e.preventDefault();
            var submitBtn = form.querySelector('button[type="submit"]');
            if (submitBtn) submitBtn.disabled = true;

            fetch(form.action, {
                method: 'POST',
                headers: { 'X-Requested-With': 'XMLHttpRequest' },
                body: new FormData(form),
                credentials: 'same-origin'
            }).then(function (r) {
                var ct = r.headers.get('content-type') || '';
                if (ct.indexOf('application/json') !== -1) return r.json().then(function (data) { return { json: data }; });
                return r.text().then(function (html) { return { html: html }; });
            }).then(function (result) {
                if (result.json && result.json.success) { window.location.reload(); return; }
                if (result.html) modalBody.innerHTML = result.html;
                if (submitBtn) submitBtn.disabled = false;
            }).catch(function () {
                if (submitBtn) submitBtn.disabled = false;
                alert('Không kết nối được máy chủ.');
            });
        });
    }

    /* ── Ảnh sản phẩm trong form Sửa (Sprint B4): tải lên / xóa / đặt ảnh chính.
          KHÔNG phải submit của #productForm (dùng type="button" để không đụng nút Lưu chính) —
          gọi thẳng API qua ApiClient (Areas/Admin/Controllers/ProductsController.UploadImage/DeleteImage/SetPrimaryImage),
          xong thì nạp lại đúng form đang mở (modalBody.dataset.currentUrl) để lưới ảnh cập nhật. ── */
    function refreshModalBody() {
        if (!modalBody || !modalBody.dataset.currentUrl) return Promise.resolve();
        return fetch(modalBody.dataset.currentUrl, { headers: { 'X-Requested-With': 'XMLHttpRequest' }, credentials: 'same-origin' })
            .then(function (r) { return r.text(); })
            .then(function (html) { modalBody.innerHTML = html; });
    }
    function csrfToken() {
        var el = modalBody && modalBody.querySelector('input[name="__RequestVerificationToken"]');
        return el ? el.value : '';
    }
    function setImageStatus(text, isError) {
        var status = document.getElementById('productImageStatus');
        if (!status) return;
        status.textContent = text || '';
        status.classList.toggle('admin-upload__status--error', !!isError);
    }

    // Ô chọn ảnh gửi kèm form (banner, Sprint B5): xem trước ảnh + tên file ngay khi chọn. Ủy quyền trên document nên
    // chạy cả trong modal (nội dung nạp qua innerHTML, script trong partial không tự chạy) lẫn trang Create/Edit riêng.
    document.addEventListener('change', function (e) {
        var input = e.target.closest('[data-upload-input]');
        if (!input) return;
        var box = input.closest('.admin-upload');
        var file = input.files && input.files[0];
        var img = box && box.querySelector('[data-upload-preview]');
        var name = box && box.querySelector('[data-upload-name]');
        if (img && file) img.src = URL.createObjectURL(file);
        if (name) name.textContent = file ? file.name + ' (' + Math.round(file.size / 1024) + ' KB)' : '';
    });

    // Khu "Biến thể" trong modal Sửa sản phẩm: điền form để sửa, lưu (thêm/sửa), xóa — xong nạp lại modal.
    function variantField(name) { return document.querySelector('#variantEditor [data-v-field="' + name + '"]'); }
    function resetVariantEditor() {
        ['variantId', 'edition', 'color', 'sku', 'price', 'salePrice'].forEach(function (n) { var f = variantField(n); if (f) f.value = ''; });
        variantField('stockQuantity').value = '0';
        variantField('stockQuantity').readOnly = false;   // biến thể mới: nhập tồn ban đầu
        variantField('position').value = '0';
        variantField('isActive').checked = true;
        var label = document.querySelector('#variantSaveBtn span'); if (label) label.textContent = 'Thêm biến thể';
        setVariantStatus('');
    }
    function setVariantStatus(text, isError) {
        var st = document.getElementById('variantStatus'); if (!st) return;
        st.textContent = text || '';
        st.classList.toggle('admin-upload__status--error', !!isError);
    }
    if (modalBody) {
        modalBody.addEventListener('click', function (e) {
            var box = document.getElementById('productVariants');
            if (!box || !box.contains(e.target)) return;
            var productId = box.dataset.productId;
            var editBtn = e.target.closest('[data-edit-variant]');
            var delBtn = e.target.closest('[data-delete-variant]');
            if (e.target.closest('#variantResetBtn')) { resetVariantEditor(); return; }
            if (editBtn) {
                var d = editBtn.dataset;
                variantField('variantId').value = d.id;
                variantField('edition').value = d.edition || '';
                variantField('color').value = d.color || '';
                variantField('sku').value = d.sku || '';
                variantField('price').value = d.price || '';
                variantField('salePrice').value = d.sale || '';
                variantField('stockQuantity').value = d.stock || '0';
                // Tồn của biến thể đã có do kho (Inventory service) quản lý — đổi ở trang Kho hàng.
                variantField('stockQuantity').readOnly = true;
                variantField('position').value = d.position || '0';
                variantField('isActive').checked = d.active === '1';
                document.querySelector('#variantSaveBtn span').textContent = 'Lưu biến thể';
                variantField('edition').focus();
                return;
            }
            var params = new URLSearchParams();
            params.set('id', productId);
            params.set('__RequestVerificationToken', csrfToken());
            var url;
            if (delBtn) {
                if (!confirm('Xóa biến thể này? Đơn cũ vẫn giữ tên biến thể đã bán.')) return;
                params.set('variantId', delBtn.dataset.deleteVariant);
                url = '/Admin/Products/DeleteVariant';
            } else if (e.target.closest('#variantSaveBtn')) {
                ['variantId', 'edition', 'color', 'sku', 'price', 'salePrice', 'stockQuantity', 'position'].forEach(function (n) {
                    if (n === 'stockQuantity' && variantField(n).readOnly) return;
                    var v = variantField(n).value.trim(); if (v !== '') params.set(n, v);
                });
                params.set('isActive', variantField('isActive').checked ? 'true' : 'false');
                url = '/Admin/Products/SaveVariant';
                setVariantStatus('Đang lưu...');
            } else return;
            fetch(url, { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: params.toString(), credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (data) {
                    if (!data.success) { setVariantStatus(data.message || 'Thao tác thất bại.', true); return; }
                    refreshModalBody();
                })
                .catch(function () { setVariantStatus('Không kết nối được máy chủ.', true); });
        });

        modalBody.addEventListener('change', function (e) {
            var input = e.target.closest('#productImageFile');
            if (!input) return;
            var uploadBtn = document.getElementById('productImageUploadBtn');
            if (uploadBtn) uploadBtn.disabled = !(input.files && input.files.length);
            setImageStatus('');
        });

        modalBody.addEventListener('click', function (e) {
            var uploadBtn = e.target.closest('#productImageUploadBtn');
            var deleteBtn = e.target.closest('[data-delete-image]');
            var primaryBtn = e.target.closest('[data-set-primary]');
            if (!uploadBtn && !deleteBtn && !primaryBtn) return;

            var gallery = document.getElementById('productImageGallery');
            var productId = gallery ? gallery.dataset.productId : null;
            if (!productId) return;

            if (uploadBtn) {
                var input = document.getElementById('productImageFile');
                if (!input || !input.files || !input.files.length) return;
                var body = new FormData();
                body.append('file', input.files[0]);
                body.append('__RequestVerificationToken', csrfToken());
                uploadBtn.disabled = true;
                setImageStatus('Đang tải lên...');
                fetch('/Admin/Products/UploadImage?id=' + productId, { method: 'POST', body: body, credentials: 'same-origin' })
                    .then(function (r) { return r.json(); })
                    .then(function (data) {
                        if (!data.success) { setImageStatus(data.message || 'Tải ảnh lên thất bại.', true); uploadBtn.disabled = false; return; }
                        refreshModalBody();
                    })
                    .catch(function () { setImageStatus('Không kết nối được máy chủ.', true); uploadBtn.disabled = false; });
                return;
            }

            var imageId = (deleteBtn || primaryBtn).dataset.imageId;
            var action = deleteBtn ? 'DeleteImage' : 'SetPrimaryImage';
            if (deleteBtn && !confirm('Xóa ảnh này khỏi sản phẩm?')) return;

            var params = new URLSearchParams();
            params.set('id', productId);
            params.set('imageId', imageId);
            params.set('__RequestVerificationToken', csrfToken());
            fetch('/Admin/Products/' + action, {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
                body: params.toString(),
                credentials: 'same-origin'
            })
                .then(function (r) { return r.json(); })
                .then(function (data) {
                    if (!data.success) { alert(data.message || 'Thao tác thất bại.'); return; }
                    refreshModalBody();
                })
                .catch(function () { alert('Không kết nối được máy chủ.'); });
        });
    }

    /* ── Dropdown ở topbar (hồ sơ + chuông thông báo): chỉ mở một menu tại một thời điểm ── */
    function bindDropdown(box, trigger) {
        if (!box) return;
        function setOpen(open) {
            box.classList.toggle('is-open', open);
            trigger.setAttribute('aria-expanded', String(open));
        }
        trigger.addEventListener('click', function (e) {
            var willOpen = !box.classList.contains('is-open');
            document.dispatchEvent(new Event('click'));      // đóng mọi menu đang mở
            setOpen(willOpen);
            e.stopPropagation();
        });
        box.addEventListener('keydown', function (e) { if (e.key === 'Escape') setOpen(false); });
        document.addEventListener('click', function () { setOpen(false); });
    }
    var userMenu = document.getElementById('adminUserMenu');
    bindDropdown(userMenu, userMenu);
    var notif = document.getElementById('adminNotif');
    bindDropdown(notif, document.getElementById('adminNotifBtn'));

    /* ── Chuông thông báo: số việc đang chờ xử lý lấy từ API (Đơn Pending, Liên hệ mới, Bài chờ duyệt, Hàng 2nd chờ định giá) ── */
    if (notif) {
        fetch('/Admin/Notifications/Summary', { headers: { 'X-Requested-With': 'XMLHttpRequest' }, credentials: 'same-origin' })
            .then(function (r) { return r.ok ? r.json() : null; })
            .then(function (data) {
                if (!data) return;
                notif.querySelectorAll('[data-notif]').forEach(function (row) {
                    var n = Number(data[row.dataset.notif]) || 0;
                    row.querySelector('.admin-notif-menu__count').textContent = n;
                    row.classList.toggle('is-zero', n === 0);
                });
                document.getElementById('adminNotifDot').hidden = !(Number(data.total) > 0);
                document.getElementById('adminNotifBtn').title = data.total > 0 ? data.total + ' việc đang chờ xử lý' : 'Không có việc chờ xử lý';
            })
            .catch(function () { /* chuông chỉ là tiện ích: lỗi mạng thì giữ nguyên trạng thái ẩn */ });
    }

    /* ── AOS init ── */
    if (typeof AOS !== 'undefined') AOS.init({ once: true, duration: 480 });
})();
