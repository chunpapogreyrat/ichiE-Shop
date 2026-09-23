/* ichiE Shop Admin - logic render các trang quản trị */
(function () {
  const $ = (selector, root = document) => root.querySelector(selector);
  const $$ = (selector, root = document) => Array.from(root.querySelectorAll(selector));

  const NAV_ITEMS = [
    { key: 'dashboard', href: 'dashboard.html', icon: 'fa-gauge-high', label: 'Dashboard', group: 'Tổng quan' },
    { key: 'products', href: 'products.html', icon: 'fa-box', label: 'Sản phẩm', group: 'Quản lý' },
    { key: 'orders', href: 'orders.html', icon: 'fa-receipt', label: 'Đơn hàng', group: 'Quản lý' },
    { key: 'users', href: 'users.html', icon: 'fa-users', label: 'Tài khoản', group: 'Quản lý' },
    { key: 'coupons', href: 'coupons.html', icon: 'fa-ticket', label: 'Mã giảm giá', group: 'Quản lý' },
    { key: 'categories', href: 'categories.html', icon: 'fa-tags', label: 'Danh mục', group: 'Quản lý' },
    { key: 'posts', href: 'posts.html', icon: 'fa-newspaper', label: 'Bài viết blog', group: 'Cộng đồng' },
    { key: 'used-items', href: 'used-items.html', icon: 'fa-hand-holding-dollar', label: 'Hàng 2nd & ký gửi', group: 'Cộng đồng' },
    { key: 'contacts', href: 'contacts.html', icon: 'fa-inbox', label: 'Hộp thư liên hệ', group: 'Cộng đồng' },
    { key: 'revenue', href: 'revenue.html', icon: 'fa-chart-line', label: 'Doanh thu', group: 'Báo cáo' },
    { key: 'suppliers', href: 'suppliers.html', icon: 'fa-truck-ramp-box', label: 'Nhà phân phối', group: 'Đối tác' },
    { key: 'profile', href: 'profile.html', icon: 'fa-user-gear', label: 'Hồ sơ admin', group: 'Tài khoản' }
  ];

  const CATEGORY_ROWS = [
    ['Gundam', 'gundam', 'Mô hình Gunpla, SD, HG, RG, MG', 18, 'Hoạt động'],
    ['Figure', 'figure', 'Nendoroid, scale figure, action figure', 11, 'Hoạt động'],
    ['Tokusatsu', 'tokusatsu', 'Kamen Rider, Super Sentai, henshin gear', 8, 'Hoạt động'],
    ['Phụ kiện', 'accessory', 'Decal, display base, dụng cụ build kit', 6, 'Hoạt động']
  ];

  const ORDER_ROWS = [
    ['#ICHIE-284619', 'Nguyễn Minh Đức', 'MG 1/100 Barbatos Lupus', 1250000, 'Đang đóng gói', '15/05/2024'],
    ['#ICHIE-284500', 'Anh Tuấn', 'RG Nu Gundam', 1020000, 'Đang giao', '12/05/2024'],
    ['#ICHIE-PRE-001', 'Lê Khoa', 'DX Zeztz Driver Special Set', 2890000, 'Pre-order', '10/05/2024'],
    ['#ICHIE-284211', 'Minh Anh', 'Nendoroid Anya Forger', 950000, 'Hoàn tất', '08/05/2024']
  ];

  const USER_ROWS = [
    ['Nguyễn Minh Đức', 'collector_duc99@gmail.com', '0987 *** 321', 'Khách hàng', 'Gold Member'],
    ['Trần Hoàng Long', 'admin@ichie.vn', '0900 123 456', 'Admin', 'Hoạt động'],
    ['Nguyễn Minh Anh', 'curator@ichie.vn', '0901 234 567', 'Staff', 'Hoạt động'],
    ['Lê Quang Huy', 'warehouse@ichie.vn', '0902 345 678', 'Kho', 'Hoạt động']
  ];

  const COUPON_ROWS = [
    ['ICHIE2024', 'Giảm 100.000đ', 'Số tiền', 100000, 186, 500000, 500, '31/12/2026', 'Đang chạy'],
    ['GUNDAM15', 'Giảm 15% Gunpla', 'Phần trăm', 15, 74, 300000, 300, '30/09/2026', 'Đang chạy'],
    ['FREESHIP', 'Miễn phí vận chuyển', 'Số tiền', 30000, 221, 0, 800, '30/06/2026', 'Tạm dừng'],
    ['PREORDER5', 'Ưu đãi Pre-order', 'Phần trăm', 5, 42, 700000, 200, '15/08/2026', 'Đang chạy']
  ];

  const SUPPLIER_ROWS = [
    ['Bandai Namco', 'Gunpla, Tokusatsu', 'Tokyo, Japan', 'contact@bandai.co.jp', '0800 100 200', 'Nhật Bản', '31/12/2026', 'Đối tác chính'],
    ['Good Smile Company', 'Nendoroid, Figure', 'Chiyoda, Japan', 'partner@goodsmile.jp', '0800 200 300', 'Nhật Bản', '30/06/2026', 'Đang nhập'],
    ['Kotobukiya', 'Model Kit, Figure', 'Tachikawa, Japan', 'business@kotobukiya.co.jp', '0800 300 400', 'Nhật Bản', '31/03/2027', 'Đang nhập'],
    ['T-SPARK', 'Zoids, Hobby line', 'Japan', 'support@tspark.jp', '0800 400 500', 'Nhật Bản', '31/12/2025', 'Pre-order']
  ];

  const REVENUE_ROWS = [
    ['Tháng 01', 124000000, 76, 22],
    ['Tháng 02', 138500000, 82, 24],
    ['Tháng 03', 156200000, 91, 27],
    ['Tháng 04', 172800000, 104, 31],
    ['Tháng 05', 198400000, 126, 36]
  ];

  /* Bài viết do người dùng gửi từ trang Liên hệ, chờ admin duyệt trước khi lên blog */
  const PENDING_POST_ROWS = [
    ['Trải nghiệm build RG Nu Gundam Ver.Ka', 'guide', 'Hướng dẫn build', 'Huy Gunpla', '22/08/2026', 'Chờ duyệt', '../assets/images/products/gundam/blockcross-bcg-010-gundam-epyon/1.jpg',
      'Mình vừa hoàn thành bộ RG Nu Gundam Ver.Ka sau ba buổi tối, xin chia sẻ vài kinh nghiệm cho bạn nào đang định mua.',
      '<p>Mình vừa hoàn thành bộ RG Nu Gundam Ver.Ka sau ba buổi tối. Đây là bộ RG có số chi tiết thuộc hàng nhiều nhất mình từng ráp, nhưng thành phẩm rất xứng đáng.</p><h3>Khâu chuẩn bị</h3><p>Bộ này nhiều chi tiết nhỏ nên cần kìm cắt tốt và một chiếc nhíp. Mình khuyên nên trải khăn sáng màu để không làm rơi mất linh kiện.</p><h3>Điểm khó nhất</h3><p>Phần Fin Funnel và khớp vai khá mảnh, khi tháo gate phải cắt hai lần, tránh bẻ tay. Khung trong đã hoàn thiện sẵn nên gần như không cần sơn.</p><h3>Kết luận</h3><p>Nếu bạn đã quen với HG và muốn thử thách hơn, RG Nu Gundam là lựa chọn rất đáng tiền cho tủ trưng bày.</p>'],
    ['So sánh DX Driver các đời Kamen Rider', 'review', 'Review', 'Tuấn Toku', '21/08/2026', 'Chờ duyệt', '../assets/images/products/tokusatsu/kamen-rider-gavv-dx-frappeis-gochizo/1.jpg',
      'Sau khi sưu tầm gần mười chiếc DX Driver, mình tổng hợp lại điểm mạnh yếu của từng đời để bạn mới dễ chọn.',
      '<p>Sau khi sưu tầm gần mười chiếc DX Driver qua nhiều đời Kamen Rider, mình tổng hợp lại vài điểm để bạn mới dễ chọn chiếc đầu tiên.</p><h3>Chất lượng âm thanh</h3><p>Các đời gần đây có loa lớn và rõ hơn hẳn, hiệu ứng cũng nhiều lớp. Đời cũ tiếng nhỏ nhưng bù lại chắc chắn.</p><h3>Độ hoàn thiện nhựa</h3><p>Nhựa của các bản Special thường dày và ít ọp ẹp hơn bản thường. Đây là điểm nên cân nhắc nếu bạn hay thao tác henshin nhiều.</p><h3>Gợi ý cho người mới</h3><p>Nếu mới bắt đầu, nên chọn driver của series bạn thích nhất thay vì chạy theo cấu hình, vì giá trị sưu tầm nằm ở cảm xúc với nhân vật.</p>'],
    ['Cách trưng bày figure trong tủ kính nhỏ', 'care', 'Mẹo bảo quản', 'Lan Anh', '19/08/2026', 'Nháp', '../assets/images/products/figure/super-bdaman-guts-early-tspark/1.jpg',
      'Phòng nhỏ vẫn có thể trưng bày đẹp nếu biết cách bố trí tầng, ánh sáng và chống bụi.',
      '<p>Không phải ai cũng có phòng riêng cho bộ sưu tập. Với một chiếc tủ kính nhỏ, bạn vẫn có thể trưng bày rất gọn và đẹp.</p><h3>Chia tầng theo chiều cao</h3><p>Đặt figure cao ở tầng dưới, figure nhỏ lên tầng trên để không che nhau. Dùng bục nâng mini để tạo lớp.</p><h3>Ánh sáng</h3><p>Đèn LED trắng ấm dán viền tủ giúp nổi chi tiết mà không làm bạc màu sơn như ánh nắng trực tiếp.</p><h3>Chống bụi</h3><p>Gói hút ẩm đặt ở góc khuất và lau tủ định kỳ hai tuần một lần là đủ giữ bộ sưu tập luôn sạch.</p>']
  ];

  /* Yêu cầu ký gửi mới từ form "Bán đồ cũ", chờ shop định giá */
  const PENDING_USED_ROWS = [
    ['MG Sazabi Ver.Ka đã ráp', 'gundam', 'good', 'Tốt · còn box', 2400000, 0, 'Phạm Quốc Anh', '0912 345 678', '22/08/2026', 'Chờ định giá'],
    ['Nendoroid Anya Forger', 'figure', 'like-new', 'Như mới 99%', 950000, 0, 'Ngọc Mai', '0987 654 321', '21/08/2026', 'Chờ định giá'],
    ['DX Sengoku Driver thiếu lockseed', 'tokusatsu', 'missing', 'Thiếu phụ kiện', 1800000, 0, 'Đỗ Trung Kiên', '0903 111 222', '20/08/2026', 'Đã từ chối']
  ];

  /* Tin nhắn gửi từ form Liên hệ chung */
  const CONTACT_ROWS = [
    ['Nguyễn Minh Đức', 'collector_duc99@gmail.com', '0987 654 321', 'Kiểm tra đơn hàng', 'Đơn #ICHIE-284619 của mình đã đóng gói chưa ạ? Mình cần gấp trước cuối tuần.', '23/08/2026', 'Chưa đọc'],
    ['Trần Bảo Long', 'longtran@gmail.com', '0909 888 777', 'Pre-order / đặt cọc', 'Cho mình hỏi đợt pre-order RG quý 4 khi nào mở đặt cọc và cọc bao nhiêu phần trăm?', '23/08/2026', 'Chưa đọc'],
    ['Hoàng Thu Trang', 'trang.hoang@gmail.com', '0912 333 444', 'Bảo hành / đổi trả', 'Mình nhận kit bị thiếu 1 runner, shop hỗ trợ đổi phần thiếu được không?', '22/08/2026', 'Đang xử lý'],
    ['Studio Kai', 'contact@studiokai.vn', '0900 555 666', 'Hợp tác với ichiE', 'Bên mình nhận custom sơn mô hình, muốn hợp tác làm dịch vụ đi kèm cho shop.', '21/08/2026', 'Đã xử lý']
  ];

  const FALLBACK_PRODUCTS = [
    { brand: 'Bandai Namco', name: 'MG 1/100 Barbatos Lupus', category: 'Gundam', price: 1250000, stock: 12, status: 'Đang bán', img: '../assets/images/products/gundam/blockcross-bcg-009-wing-gundam-zero/1.jpg', description: 'Mẫu MG chủ lực cho collector thích khung xương chắc và pose mạnh.' },
    { brand: 'Bandai', name: 'RG Nu Gundam', category: 'Gundam', price: 1020000, stock: 8, status: 'Đang bán', img: '../assets/images/products/gundam/blockcross-bcg-010-gundam-epyon/1.jpg', description: 'Dòng RG tỉ lệ 1/144, nhiều chi tiết và phù hợp trưng bày.' },
    { brand: 'Good Smile', name: 'Nendoroid Anya Forger', category: 'Figure', price: 950000, stock: 16, status: 'Đang bán', img: '../assets/images/products/figure/pokemon-30th-anni-moncolle-singing-pikachu/1.jpg', description: 'Figure chibi chính hãng, phù hợp khách hàng sưu tầm anime.' },
    { brand: 'Kotobukiya', name: 'MSG Unit Plasma Arms', category: 'Phụ kiện', price: 320000, stock: 24, status: 'Đang bán', img: '../assets/images/products/accessory/msg-unit-62-plasma-arms-kotobukiya-mh62/1.jpg', description: 'Phụ kiện nâng cấp kit, dễ phối với nhiều dòng model kit.' }
  ];

  let adminState = null;

  // Hàm chống vỡ HTML
  // Công dụng: Escape nội dung người dùng trước khi render vào giao diện quản trị
  function escapeHtml(value) {
    return String(value ?? '')
      .replaceAll('&', '&amp;')
      .replaceAll('<', '&lt;')
      .replaceAll('>', '&gt;')
      .replaceAll('"', '&quot;')
      .replaceAll("'", '&#039;');
  }

  // Hàm chuyển chuỗi tiền về số
  // Công dụng: Cho phép nhập số hoặc chuỗi có dấu chấm tiền Việt trong form admin
  function toNumber(value) {
    if (typeof value === 'number') return value;
    return Number(String(value || '0').replace(/[^\d-]/g, '')) || 0;
  }

  // Hàm định dạng tiền Việt
  // Công dụng: Chuyển số thành chuỗi VND đồng bộ trong admin
  function vnd(value) {
    return new Intl.NumberFormat('vi-VN').format(toNumber(value)) + ' đ';
  }

  // Hàm chuẩn hóa sản phẩm từ storefront
  // Công dụng: Ưu tiên data thật của shop, nếu thiếu thì dùng dữ liệu mẫu an toàn
  function normalizeProducts() {
    const source = window.ICHIE?.products || [];
    if (!source.length) return FALLBACK_PRODUCTS.map((item) => ({ ...item }));
    return source.slice(0, 8).map((item) => ({
      brand: item.brand || 'ichiE',
      name: item.name || 'Sản phẩm ichiE',
      category: item.category || 'Model Kit',
      price: item.price || 0,
      stock: item.stock ?? 10,
      status: item.stock === 0 ? 'Tạm hết' : 'Đang bán',
      img: item.img ? '../' + item.img : FALLBACK_PRODUCTS[0].img,
      description: item.description || 'Sản phẩm chính hãng đang được quản lý trong catalog ichiE Shop.'
    }));
  }

  // Hàm chuẩn hóa bài viết blog cho admin
  // Công dụng: Gộp bài đã đăng ngoài trang Cộng đồng với bài người dùng gửi đang chờ duyệt
  function normalizePosts() {
    const published = (window.ICHIE?.blogPosts || []).map((item) => ({
      title: item.title || '',
      category: item.category || 'news',
      categoryLabel: item.categoryLabel || 'Tin tức',
      author: item.author || 'ichiE Team',
      date: item.date ? item.date.split('-').reverse().join('/') : '',
      status: 'Đã đăng',
      thumbnail: item.thumbnail ? '../' + item.thumbnail : '',
      views: Math.round(120 + (item.readMinutes || 3) * 47),
      excerpt: item.excerpt || '',
      body: item.body || '',
      source: 'ichiE Team'
    }));
    const pending = PENDING_POST_ROWS.map((row) => ({
      title: row[0], category: row[1], categoryLabel: row[2], author: row[3],
      date: row[4], status: row[5], thumbnail: row[6], views: 0,
      excerpt: row[7], body: row[8], source: 'Cộng đồng gửi'
    }));
    return pending.concat(published);
  }

  // Hàm chuẩn hóa hàng 2nd cho admin
  // Công dụng: Gộp tin đang bán ở chợ 2nd với yêu cầu ký gửi mới chờ định giá
  function normalizeUsedItems() {
    const listed = (window.ICHIE?.usedItems || []).map((item) => ({
      name: item.name || '',
      category: item.baseSlug ? (item.baseSlug.includes('gundam') ? 'gundam' : 'figure') : 'other',
      condition: item.condition || 'good',
      conditionLabel: item.conditionLabel || 'Tốt · còn box',
      originalPrice: item.originalPrice || 0,
      usedPrice: item.usedPrice || 0,
      seller: item.seller || 'ichiE Shop',
      phone: '0900 123 456',
      date: '18/08/2026',
      status: 'Đang bán',
      img: item.img ? '../' + item.img : '',
      note: item.note || ''
    }));
    const pending = PENDING_USED_ROWS.map((row) => ({
      name: row[0], category: row[1], condition: row[2], conditionLabel: row[3],
      originalPrice: row[4], usedPrice: row[5], seller: row[6], phone: row[7],
      date: row[8], status: row[9], img: '', note: 'Yêu cầu ký gửi từ form Bán đồ cũ, chờ shop định giá.'
    }));
    return pending.concat(listed);
  }

  // Hàm khởi tạo dữ liệu admin
  // Công dụng: Gom dữ liệu mẫu thành state có thể thêm, sửa, xóa ngay trên giao diện tĩnh
  function getState() {
    if (adminState) return adminState;
    adminState = {
      products: normalizeProducts(),
      orders: ORDER_ROWS.map((row) => ({
        code: row[0],
        customer: row[1],
        product: row[2],
        total: row[3],
        status: row[4],
        date: row[5],
        phone: '0900 123 456',
        address: '123 Đường Hobby, Quận 1, TP. Hồ Chí Minh',
        payment: 'COD',
        note: 'Giao trong giờ hành chính'
      })),
      users: USER_ROWS.map((row) => ({
        name: row[0],
        email: row[1],
        phone: row[2],
        role: row[3],
        status: row[4],
        avatar: '',
        permissions: row[3] === 'Admin' ? ['products', 'orders', 'users', 'coupons', 'categories', 'revenue', 'suppliers'] : ['products', 'orders']
      })),
      coupons: COUPON_ROWS.map((row) => ({
        code: row[0],
        description: row[1],
        type: row[2],
        value: row[3],
        used: row[4],
        min: row[5],
        limit: row[6],
        expire: row[7],
        status: row[8]
      })),
      categories: CATEGORY_ROWS.map((row) => ({
        name: row[0],
        slug: row[1],
        description: row[2],
        count: row[3],
        status: row[4],
        icon: 'fa-tags'
      })),
      suppliers: SUPPLIER_ROWS.map((row) => ({
        name: row[0],
        group: row[1],
        address: row[2],
        email: row[3],
        phone: row[4],
        country: row[5],
        contract: row[6],
        status: row[7],
        logo: ''
      })),
      revenue: REVENUE_ROWS.map((row) => ({
        month: row[0],
        revenue: row[1],
        orders: row[2],
        growth: row[3],
        note: 'Số liệu mô phỏng phục vụ giao diện admin'
      })),
      posts: normalizePosts(),
      usedItems: normalizeUsedItems(),
      contacts: CONTACT_ROWS.map((row) => ({
        name: row[0],
        email: row[1],
        phone: row[2],
        topic: row[3],
        message: row[4],
        date: row[5],
        status: row[6]
      })),
      profile: {
        name: 'Admin ichiE',
        email: 'admin@ichie.vn',
        phone: '0900 123 456',
        role: 'Quản trị viên hệ thống',
        avatar: '',
        note: 'Owner Access'
      }
    };
    return adminState;
  }

  // Hàm lấy dữ liệu sản phẩm admin
  // Công dụng: Trả về mảng sản phẩm đang được quản lý trong state
  function getAdminProducts() {
    return getState().products;
  }

  // Hàm tạo badge trạng thái
  // Công dụng: Map trạng thái quản trị sang màu badge đúng phong cách shop
  function badge(text) {
    const key = String(text).toLowerCase();
    let tone = 'gray';
    if (key.includes('hoạt') || key.includes('hoàn') || key.includes('chạy') || key.includes('chính') || key.includes('đã giao')) tone = 'green';
    if (key.includes('giao') || key.includes('đóng') || key.includes('nhập') || key.includes('bán')) tone = 'blue';
    if (key.includes('pre') || key.includes('gold') || key.includes('tạm') || key.includes('chờ')) tone = 'amber';
    if (key.includes('hủy') || key.includes('khóa') || key.includes('hết')) tone = 'red';
    // Trạng thái khu Cộng đồng (bài viết, ký gửi, liên hệ)
    if (key.includes('đã đăng') || key.includes('đã xử lý')) tone = 'green';
    if (key.includes('nháp') || key.includes('đang xử lý') || key.includes('chưa đọc')) tone = 'amber';
    if (key.includes('từ chối')) tone = 'red';
    return `<span class="admin-badge admin-badge--${tone}">${escapeHtml(text)}</span>`;
  }

  // Hàm tạo thuộc tính AOS
  // Công dụng: Gắn hiệu ứng xuất hiện đồng bộ cho các khối admin render bằng JavaScript
  function aos(animation = 'fade-up', delay = 0, duration = 650) {
    return `data-aos="${animation}" data-aos-delay="${delay}" data-aos-duration="${duration}"`;
  }

  // Hàm tạo nút thao tác dữ liệu
  // Công dụng: Dùng chung cho tất cả bảng admin để mở sửa hoặc xóa đúng loại dữ liệu
  function actionButtons(type, index, canDelete = true) {
    return `
      <div class="admin-table__actions">
        <button class="admin-icon-btn" type="button" data-entity-edit="${type}" data-index="${index}" title="Sửa"><i class="fa-solid fa-pen"></i></button>
        ${canDelete ? `<button class="admin-icon-btn admin-icon-btn--danger" type="button" data-entity-delete="${type}" data-index="${index}" title="Xóa"><i class="fa-solid fa-trash-can"></i></button>` : ''}
      </div>`;
  }

  // Hàm tạo nút kiểm duyệt nội dung cộng đồng
  // Công dụng: Cho phép admin duyệt hoặc từ chối bài viết / yêu cầu ký gửi ngay trên bảng
  function moderationButtons(type, index, status, canPreview = false) {
    const done = String(status || '').toLowerCase();
    const isPending = done.includes('chờ') || done.includes('nháp');
    return `
      <div class="admin-table__actions">
        ${canPreview ? `<button class="admin-icon-btn admin-icon-btn--view" type="button" data-preview-post="${index}" title="Xem nội dung"><i class="fa-regular fa-eye"></i></button>` : ''}
        ${isPending ? `
          <button class="admin-icon-btn admin-icon-btn--ok" type="button" data-moderate="approve" data-entity="${type}" data-index="${index}" title="Duyệt"><i class="fa-solid fa-check"></i></button>
          <button class="admin-icon-btn admin-icon-btn--danger" type="button" data-moderate="reject" data-entity="${type}" data-index="${index}" title="Từ chối"><i class="fa-solid fa-xmark"></i></button>` : ''}
        <button class="admin-icon-btn" type="button" data-entity-edit="${type}" data-index="${index}" title="Sửa"><i class="fa-solid fa-pen"></i></button>
        <button class="admin-icon-btn admin-icon-btn--danger" type="button" data-entity-delete="${type}" data-index="${index}" title="Xóa"><i class="fa-solid fa-trash-can"></i></button>
      </div>`;
  }

  // Hàm tạo sidebar admin
  // Công dụng: Dựng menu quản trị dùng chung và đánh dấu trang hiện tại
  function renderSidebar(page) {
    const nav = $('#adminNav');
    if (!nav) return;
    let currentGroup = '';
    nav.innerHTML = NAV_ITEMS.map((item) => {
      const label = item.group !== currentGroup ? `<p class="admin-sidebar__label">${item.group}</p>` : '';
      currentGroup = item.group;
      return `${label}<a class="admin-sidebar__link ${item.key === page ? 'is-active' : ''}" href="${item.href}"><i class="fa-solid ${item.icon}"></i>${item.label}</a>`;
    }).join('');
  }

  // Hàm render tiêu đề trang
  // Công dụng: Tạo heading, mô tả và nút thao tác chính cho từng trang admin
  function pageHead(title, sub, actionLabel, entityType) {
    return `
      <div class="admin-page-head" ${aos('fade-down', 0, 520)}>
        <div>
          <h1>${title}</h1>
          <p>${sub}</p>
        </div>
        <div class="admin-actions">
          <button class="admin-btn admin-btn--ghost" type="button"><i class="fa-solid fa-download"></i> Xuất file</button>
          ${actionLabel ? `<button class="admin-btn admin-btn--primary" type="button" data-entity-add="${entityType}"><i class="fa-solid fa-plus"></i>${actionLabel}</button>` : ''}
        </div>
      </div>`;
  }

  // Hàm tạo thẻ thống kê
  // Công dụng: Hiển thị KPI ngắn ở dashboard và các trang quản lý
  function statCard(label, value, icon, trend = '+12%') {
    return `
      <article class="admin-stat-card" ${aos('zoom-in-up', 80, 620)}>
        <div class="admin-stat-card__meta">
          <div class="admin-stat-card__label">${label}</div>
          <div class="admin-stat-card__value">${value}</div>
          <div class="admin-stat-card__trend"><i class="fa-solid fa-arrow-trend-up"></i>${trend}</div>
        </div>
        <div class="admin-stat-card__icon"><i class="fa-solid ${icon}"></i></div>
      </article>`;
  }

  // Hàm tạo panel bảng
  // Công dụng: Bọc bảng dữ liệu với header và vùng cuộn ngang
  function tablePanel(title, sub, table) {
    return `
      <section class="admin-panel" ${aos('fade-up', 120, 680)}>
        <div class="admin-panel__head">
          <div>
            <h2 class="admin-panel__title">${title}</h2>
            <p class="admin-panel__sub">${sub}</p>
          </div>
        </div>
        <div class="admin-table-wrap">${table}</div>
      </section>`;
  }

  // Hàm tạo bảng sản phẩm
  // Công dụng: Render danh sách sản phẩm kèm ảnh, tồn kho, giá và thao tác
  function productsTable(rows) {
    return `<table class="admin-table js-admin-table"><thead><tr><th>Sản phẩm</th><th>Danh mục</th><th>Giá</th><th>Tồn kho</th><th>Trạng thái</th><th></th></tr></thead><tbody>
      ${rows.map((item, index) => `<tr>
        <td><div class="admin-table__product"><img class="admin-table__thumb" src="${escapeHtml(item.img)}" alt="${escapeHtml(item.name)}"><div><div class="admin-table__name">${escapeHtml(item.name)}</div><div class="admin-table__muted">${escapeHtml(item.brand)}</div></div></div></td>
        <td>${escapeHtml(item.category)}</td><td class="admin-accent">${vnd(item.price)}</td><td>${escapeHtml(item.stock)}</td><td>${badge(item.status || (item.stock > 0 ? 'Đang bán' : 'Tạm hết'))}</td>
        <td>${actionButtons('products', index)}</td>
      </tr>`).join('')}
    </tbody></table>`;
  }

  // Hàm tạo bảng đơn hàng
  // Công dụng: Render đơn hàng với khách, tổng tiền, trạng thái và ngày đặt
  function ordersTable(rows) {
    return `<table class="admin-table js-admin-table"><thead><tr><th>Mã đơn</th><th>Khách hàng</th><th>Sản phẩm</th><th>Tổng tiền</th><th>Trạng thái</th><th>Ngày đặt</th><th></th></tr></thead><tbody>
      ${rows.map((item, index) => `<tr><td class="admin-accent">${escapeHtml(item.code)}</td><td>${escapeHtml(item.customer)}</td><td>${escapeHtml(item.product)}</td><td>${vnd(item.total)}</td><td>${badge(item.status)}</td><td>${escapeHtml(item.date)}</td><td>${actionButtons('orders', index)}</td></tr>`).join('')}
    </tbody></table>`;
  }

  // Hàm tạo bảng dạng đơn giản
  // Công dụng: Render các trang danh mục, mã giảm giá, tài khoản, nhà phân phối
  function simpleTable(headers, rows, mapper, entityType) {
    return `<table class="admin-table js-admin-table"><thead><tr>${headers.map((h) => `<th>${h}</th>`).join('')}<th></th></tr></thead><tbody>${rows.map((row, index) => `<tr>${mapper(row, index)}<td>${actionButtons(entityType, index)}</td></tr>`).join('')}</tbody></table>`;
  }

  // Hàm render dashboard
  // Công dụng: Tạo trang tổng quan doanh thu, đơn hàng và cảnh báo vận hành
  function renderDashboard() {
    const state = getState();
    return `
      ${pageHead('Dashboard', 'Tổng quan vận hành ichiE Shop hôm nay', '')}
      <section class="admin-grid admin-grid--4">
        ${statCard('Doanh thu tháng', '198,4tr', 'fa-chart-line')}
        ${statCard('Đơn hàng mới', String(state.orders.length), 'fa-receipt', '+18%')}
        ${statCard('Sản phẩm còn bán', String(state.products.length), 'fa-box', '+6 mẫu')}
        ${statCard('Khách hàng', '10.240', 'fa-users', '+9%')}
      </section>
      <section class="admin-grid admin-grid--2">
        <article class="admin-panel" ${aos('fade-right', 120, 680)}>
          <div class="admin-panel__head"><div><h2 class="admin-panel__title">Hiệu suất danh mục</h2><p class="admin-panel__sub">Tỉ trọng đơn theo nhóm sản phẩm</p></div></div>
          <div class="admin-panel__body admin-kpi-list">
            ${['Gundam|72','Figure|54','Tokusatsu|46','Phụ kiện|33'].map((row) => {
              const [label, value] = row.split('|');
              return `<div><div class="admin-kpi"><span>${label}</span><strong>${value}%</strong></div><div class="admin-progress"><i style="width:${value}%"></i></div></div>`;
            }).join('')}
          </div>
        </article>
        <article class="admin-panel" ${aos('fade-left', 180, 680)}>
          <div class="admin-panel__head"><div><h2 class="admin-panel__title">Đơn gần đây</h2><p class="admin-panel__sub">Các đơn cần xử lý nhanh</p></div></div>
          <div class="admin-table-wrap">${ordersTable(state.orders.slice(0, 3))}</div>
        </article>
      </section>`;
  }

  // Hàm render trang sản phẩm
  // Công dụng: Tạo dashboard nhỏ và bảng quản lý sản phẩm
  function renderProducts() {
    const products = getState().products;
    return `${pageHead('Quản lý sản phẩm', `${products.length} sản phẩm đang hiển thị`, 'Thêm sản phẩm', 'products')}
      <section class="admin-grid admin-grid--4">${statCard('Tổng sản phẩm', products.length, 'fa-box', '+4 mẫu')}${statCard('Còn hàng', products.filter((item) => item.stock > 0).length, 'fa-warehouse')}${statCard('Pre-order', products.filter((item) => String(item.status).includes('Pre')).length, 'fa-wand-magic-sparkles')}${statCard('Sắp hết', products.filter((item) => item.stock <= 5).length, 'fa-triangle-exclamation', '-2 mẫu')}</section>
      ${toolbar('Tìm sản phẩm, thương hiệu...')}
      ${tablePanel('Danh sách sản phẩm', 'Quản lý ảnh, giá, tồn kho và trạng thái hiển thị', productsTable(products))}`;
  }

  // Hàm render trang đơn hàng
  // Công dụng: Tạo bộ lọc và bảng xử lý đơn hàng
  function renderOrders() {
    const orders = getState().orders;
    return `${pageHead('Quản lý đơn hàng', 'Theo dõi trạng thái đóng gói, giao hàng và hoàn tất', 'Tạo đơn thủ công', 'orders')}
      <section class="admin-grid admin-grid--4">${statCard('Chờ xử lý', orders.filter((item) => item.status.includes('Chờ')).length, 'fa-clock')}${statCard('Đang giao', orders.filter((item) => item.status.includes('giao')).length, 'fa-truck')}${statCard('Hoàn tất', orders.filter((item) => item.status.includes('Hoàn')).length, 'fa-circle-check')}${statCard('Hoàn hủy', orders.filter((item) => item.status.includes('Hủy')).length, 'fa-rotate-left', '-3%')}</section>
      ${toolbar('Tìm mã đơn hoặc khách hàng...')}
      ${tablePanel('Danh sách đơn hàng', 'Cập nhật vận chuyển và thanh toán', ordersTable(orders))}`;
  }

  // Hàm render trang tài khoản
  // Công dụng: Quản lý khách hàng, nhân viên và quyền truy cập
  function renderUsers() {
    const users = getState().users;
    const table = simpleTable(['Người dùng', 'Email', 'Số điện thoại', 'Vai trò', 'Trạng thái'], users, (row) => `<td><div class="admin-table__product">${row.avatar ? `<img class="admin-table__thumb" src="${escapeHtml(row.avatar)}" alt="${escapeHtml(row.name)}">` : `<div class="admin-topbar__avatar">${escapeHtml(row.name.charAt(0))}</div>`}<div><div class="admin-table__name">${escapeHtml(row.name)}</div><div class="admin-table__muted">${escapeHtml(row.role)}</div></div></div></td><td>${escapeHtml(row.email)}</td><td>${escapeHtml(row.phone)}</td><td>${badge(row.role)}</td><td>${badge(row.status)}</td>`, 'users');
    return `${pageHead('Quản lý tài khoản', 'Khách hàng, nhân viên và phân quyền admin', 'Thêm tài khoản', 'users')}${toolbar('Tìm tên, email, số điện thoại...')}${tablePanel('Danh sách tài khoản', 'Kiểm soát avatar, trạng thái và vai trò người dùng', table)}`;
  }

  // Hàm render trang mã giảm giá
  // Công dụng: Quản lý voucher, lượt dùng và trạng thái chiến dịch
  function renderCoupons() {
    const coupons = getState().coupons;
    const table = simpleTable(['Mã', 'Mô tả', 'Giá trị', 'Điều kiện', 'Lượt dùng', 'Trạng thái'], coupons, (row) => `<td><code class="admin-accent">${escapeHtml(row.code)}</code></td><td>${escapeHtml(row.description)}</td><td>${escapeHtml(row.type === 'Phần trăm' ? row.value + '%' : vnd(row.value))}</td><td>Từ ${vnd(row.min)}</td><td>${escapeHtml(row.used)}/${escapeHtml(row.limit)}</td><td>${badge(row.status)}</td>`, 'coupons');
    return `${pageHead('Quản lý mã giảm giá', 'Tạo và theo dõi hiệu quả voucher', 'Thêm voucher', 'coupons')}${toolbar('Tìm mã giảm giá...')}${tablePanel('Danh sách voucher', 'Các chiến dịch ưu đãi đang sử dụng', table)}`;
  }

  // Hàm render trang danh mục
  // Công dụng: Quản lý nhóm sản phẩm và slug SEO
  function renderCategories() {
    const categories = getState().categories;
    const table = simpleTable(['Danh mục', 'Slug', 'Mô tả', 'Sản phẩm', 'Trạng thái'], categories, (row) => `<td><div class="admin-table__product"><div class="admin-icon-btn"><i class="fa-solid ${escapeHtml(row.icon)}"></i></div><div><div class="admin-table__name">${escapeHtml(row.name)}</div><div class="admin-table__muted">ichiE catalog</div></div></div></td><td><code>${escapeHtml(row.slug)}</code></td><td>${escapeHtml(row.description)}</td><td>${escapeHtml(row.count)}</td><td>${badge(row.status)}</td>`, 'categories');
    return `${pageHead('Quản lý danh mục', 'Tổ chức catalog Gunpla, Figure, Tokusatsu và phụ kiện', 'Thêm danh mục', 'categories')}${toolbar('Tìm danh mục hoặc slug...')}${tablePanel('Danh sách danh mục', 'Danh mục hiển thị ngoài trang sản phẩm', table)}`;
  }

  // Hàm render trang quản lý bài viết blog
  // Công dụng: Duyệt bài do cộng đồng gửi và quản lý bài đã đăng ở trang Cộng đồng
  function renderPosts() {
    const posts = getState().posts;
    const pending = posts.filter((p) => String(p.status).includes('Chờ')).length;
    const published = posts.filter((p) => String(p.status).includes('Đã đăng')).length;
    const views = posts.reduce((sum, p) => sum + toNumber(p.views), 0);
    const table = `<table class="admin-table js-admin-table"><thead><tr><th>Bài viết</th><th>Chủ đề</th><th>Tác giả</th><th>Ngày gửi</th><th>Lượt xem</th><th>Trạng thái</th><th></th></tr></thead><tbody>
      ${posts.map((row, index) => `<tr>
        <td><div class="admin-table__product">${row.thumbnail ? `<img class="admin-table__thumb" src="${escapeHtml(row.thumbnail)}" alt="${escapeHtml(row.title)}">` : `<div class="admin-icon-btn"><i class="fa-regular fa-newspaper"></i></div>`}<div><div class="admin-table__name">${escapeHtml(row.title)}</div><div class="admin-table__muted">${escapeHtml(row.excerpt).slice(0, 58)}…</div></div></div></td>
        <td>${escapeHtml(row.categoryLabel)}</td><td><div>${escapeHtml(row.author)}</div><div class="admin-table__muted">${escapeHtml(row.source || '')}</div></td><td>${escapeHtml(row.date)}</td><td>${escapeHtml(row.views)}</td><td>${badge(row.status)}</td>
        <td>${moderationButtons('posts', index, row.status, true)}</td>
      </tr>`).join('')}
    </tbody></table>`;
    return `${pageHead('Quản lý bài viết blog', 'Kiểm duyệt bài do cộng đồng gửi và quản lý nội dung đã đăng', 'Thêm bài viết', 'posts')}
      <section class="admin-grid admin-grid--4">
        ${statCard('Tổng bài viết', String(posts.length), 'fa-newspaper')}
        ${statCard('Đã đăng', String(published), 'fa-circle-check', 'Hiển thị')}
        ${statCard('Chờ duyệt', String(pending), 'fa-clock', 'Cần xử lý')}
        ${statCard('Tổng lượt xem', new Intl.NumberFormat('vi-VN').format(views), 'fa-eye', '+14%')}
      </section>
      ${toolbar('Tìm tiêu đề, tác giả, chủ đề...')}
      ${tablePanel('Danh sách bài viết', 'Bài gửi từ trang Liên hệ sẽ xuất hiện ở đầu danh sách để duyệt', table)}`;
  }

  // Hàm render trang hàng 2nd và ký gửi
  // Công dụng: Định giá yêu cầu ký gửi và quản lý tin đang bán ở chợ đồ cũ
  function renderUsedItems() {
    const items = getState().usedItems;
    const pending = items.filter((i) => String(i.status).includes('Chờ')).length;
    const selling = items.filter((i) => String(i.status).includes('Đang bán')).length;
    const stockValue = items.reduce((sum, i) => sum + toNumber(i.usedPrice), 0);
    const table = `<table class="admin-table js-admin-table"><thead><tr><th>Sản phẩm</th><th>Tình trạng</th><th>Giá gốc</th><th>Giá 2nd</th><th>Người bán</th><th>Ngày gửi</th><th>Trạng thái</th><th></th></tr></thead><tbody>
      ${items.map((row, index) => `<tr>
        <td><div class="admin-table__product">${row.img ? `<img class="admin-table__thumb" src="${escapeHtml(row.img)}" alt="${escapeHtml(row.name)}">` : `<div class="admin-icon-btn"><i class="fa-solid fa-box-open"></i></div>`}<div><div class="admin-table__name">${escapeHtml(row.name)}</div><div class="admin-table__muted">${escapeHtml(row.note).slice(0, 52)}…</div></div></div></td>
        <td>${badge(row.conditionLabel)}</td>
        <td class="admin-table__muted">${vnd(row.originalPrice)}</td>
        <td class="admin-accent">${toNumber(row.usedPrice) > 0 ? vnd(row.usedPrice) : '<em>Chưa định giá</em>'}</td>
        <td>${escapeHtml(row.seller)}<div class="admin-table__muted">${escapeHtml(row.phone)}</div></td>
        <td>${escapeHtml(row.date)}</td><td>${badge(row.status)}</td>
        <td>${moderationButtons('usedItems', index, row.status)}</td>
      </tr>`).join('')}
    </tbody></table>`;
    return `${pageHead('Hàng 2nd & ký gửi', 'Định giá yêu cầu ký gửi và quản lý tin đăng ở chợ đồ cũ', 'Thêm tin 2nd', 'usedItems')}
      <section class="admin-grid admin-grid--4">
        ${statCard('Tổng tin đăng', String(items.length), 'fa-tags')}
        ${statCard('Đang bán', String(selling), 'fa-store', 'Hiển thị')}
        ${statCard('Chờ định giá', String(pending), 'fa-hourglass-half', 'Cần xử lý')}
        ${statCard('Giá trị kho 2nd', vnd(stockValue), 'fa-hand-holding-dollar', '+8%')}
      </section>
      ${toolbar('Tìm sản phẩm, người bán...')}
      ${tablePanel('Danh sách hàng 2nd', 'Yêu cầu ký gửi mới nằm ở đầu danh sách, cần định giá trước khi đăng bán', table)}`;
  }

  // Hàm render trang hộp thư liên hệ
  // Công dụng: Theo dõi và xử lý tin nhắn gửi từ form Liên hệ của khách
  function renderContacts() {
    const contacts = getState().contacts;
    const unread = contacts.filter((c) => String(c.status).includes('Chưa đọc')).length;
    const processing = contacts.filter((c) => String(c.status).includes('Đang xử lý')).length;
    const done = contacts.filter((c) => String(c.status).includes('Đã xử lý')).length;
    const table = simpleTable(['Người gửi', 'Chủ đề', 'Nội dung', 'Ngày gửi', 'Trạng thái'], contacts, (row) => `
      <td><div class="admin-table__product"><div class="admin-topbar__avatar">${escapeHtml(row.name.charAt(0))}</div><div><div class="admin-table__name">${escapeHtml(row.name)}</div><div class="admin-table__muted">${escapeHtml(row.email)}</div></div></div></td>
      <td>${escapeHtml(row.topic)}</td>
      <td class="admin-table__muted">${escapeHtml(row.message).slice(0, 72)}…</td>
      <td>${escapeHtml(row.date)}</td><td>${badge(row.status)}</td>`, 'contacts');
    return `${pageHead('Hộp thư liên hệ', 'Tin nhắn khách gửi từ form Liên hệ trên website', '')}
      <section class="admin-grid admin-grid--3">
        ${statCard('Tổng liên hệ', String(contacts.length), 'fa-inbox')}
        ${statCard('Chưa đọc', String(unread), 'fa-envelope', 'Cần trả lời')}
        ${statCard('Đã xử lý', String(done + processing), 'fa-circle-check', 'Hoàn tất')}
      </section>
      ${toolbar('Tìm người gửi, chủ đề, nội dung...')}
      ${tablePanel('Danh sách liên hệ', 'Mở từng tin để xem nội dung đầy đủ và cập nhật trạng thái xử lý', table)}`;
  }

  // Hàm render trang doanh thu
  // Công dụng: Hiển thị báo cáo doanh thu theo tháng và hiệu suất đơn hàng
  function renderRevenue() {
    const revenue = getState().revenue;
    const totalRevenue = revenue.reduce((sum, item) => sum + toNumber(item.revenue), 0);
    const totalOrders = revenue.reduce((sum, item) => sum + toNumber(item.orders), 0);
    const table = simpleTable(['Tháng', 'Doanh thu', 'Đơn hàng', 'Tỉ lệ tăng', 'Ghi chú'], revenue, (row) => `<td>${escapeHtml(row.month)}</td><td class="admin-accent">${vnd(row.revenue)}</td><td>${escapeHtml(row.orders)}</td><td>${escapeHtml(row.growth)}%</td><td>${escapeHtml(row.note)}</td>`, 'revenue');
    return `${pageHead('Báo cáo doanh thu', 'Theo dõi tăng trưởng bán hàng của ichiE Shop', 'Thêm báo cáo', 'revenue')}
      <section class="admin-grid admin-grid--3">${statCard('Tổng doanh thu', vnd(totalRevenue), 'fa-chart-line')}${statCard('Tổng đơn hàng', totalOrders, 'fa-wallet')}${statCard('Tăng trưởng TB', '+28%', 'fa-arrow-trend-up')}</section>
      ${tablePanel('Doanh thu theo tháng', 'Số liệu mô phỏng phục vụ giao diện admin', table)}`;
  }

  // Hàm render trang nhà phân phối
  // Công dụng: Quản lý đối tác nhập hàng và trạng thái hợp tác
  function renderSuppliers() {
    const suppliers = getState().suppliers;
    const table = simpleTable(['Nhà phân phối', 'Nhóm hàng', 'Liên hệ', 'Hợp đồng', 'Trạng thái'], suppliers, (row) => `<td><div class="admin-table__product">${row.logo ? `<img class="admin-table__thumb" src="${escapeHtml(row.logo)}" alt="${escapeHtml(row.name)}">` : `<div class="admin-icon-btn"><i class="fa-solid fa-building"></i></div>`}<div><div class="admin-table__name">${escapeHtml(row.name)}</div><div class="admin-table__muted">${escapeHtml(row.country)}</div></div></div></td><td>${escapeHtml(row.group)}</td><td>${escapeHtml(row.email)}<div class="admin-table__muted">${escapeHtml(row.phone)}</div></td><td>${escapeHtml(row.contract)}</td><td>${badge(row.status)}</td>`, 'suppliers');
    return `${pageHead('Nhà phân phối', 'Theo dõi nguồn hàng chính hãng cho shop', 'Thêm đối tác', 'suppliers')}${toolbar('Tìm nhà phân phối...')}${tablePanel('Danh sách đối tác', 'Nguồn hàng, logo và trạng thái nhập hàng', table)}`;
  }

  // Hàm render hồ sơ admin
  // Công dụng: Hiển thị thông tin cá nhân, quyền truy cập và hoạt động gần đây của quản trị viên
  function renderProfile() {
    const profile = getState().profile;
    return `
      ${pageHead('Hồ sơ admin', 'Quản lý thông tin cá nhân và quyền vận hành của tài khoản quản trị', '')}
      <section class="admin-profile">
        <article class="admin-profile__hero" ${aos('fade-up', 80, 680)}>
          ${profile.avatar ? `<img class="admin-profile__avatar-img" src="${escapeHtml(profile.avatar)}" alt="${escapeHtml(profile.name)}">` : `<div class="admin-profile__avatar">${escapeHtml(profile.name.charAt(0))}</div>`}
          <div class="admin-profile__meta">
            <span class="admin-badge admin-badge--amber">${escapeHtml(profile.note)}</span>
            <h2>${escapeHtml(profile.name)}</h2>
            <p>${escapeHtml(profile.email)} · ${escapeHtml(profile.role)}</p>
          </div>
          <button class="admin-btn admin-btn--primary" type="button" data-entity-edit="profile" data-index="0"><i class="fa-solid fa-pen"></i> Chỉnh sửa hồ sơ</button>
        </article>
        <div class="admin-grid admin-grid--3">
          ${statCard('Phiên đăng nhập', '12', 'fa-shield-halved', 'Bảo mật')}
          ${statCard('Quyền quản lý', '8/8', 'fa-key', 'Toàn quyền')}
          ${statCard('Tác vụ hôm nay', '34', 'fa-bolt', '+6 tác vụ')}
        </div>
        <section class="admin-grid admin-grid--2">
          <article class="admin-panel" ${aos('fade-right', 120, 680)}>
            <div class="admin-panel__head"><div><h2 class="admin-panel__title">Thông tin cơ bản</h2><p class="admin-panel__sub">Dữ liệu tài khoản nội bộ</p></div></div>
            <div class="admin-panel__body admin-profile__form">
              <div class="admin-field"><label>Họ tên</label><input class="admin-input" value="${escapeHtml(profile.name)}" readonly></div>
              <div class="admin-field"><label>Email</label><input class="admin-input" value="${escapeHtml(profile.email)}" readonly></div>
              <div class="admin-field"><label>Số điện thoại</label><input class="admin-input" value="${escapeHtml(profile.phone)}" readonly></div>
              <div class="admin-field"><label>Vai trò</label><input class="admin-input" value="${escapeHtml(profile.role)}" readonly></div>
            </div>
          </article>
          <article class="admin-panel" ${aos('fade-left', 180, 680)}>
            <div class="admin-panel__head"><div><h2 class="admin-panel__title">Hoạt động gần đây</h2><p class="admin-panel__sub">Dấu vết thao tác quản trị</p></div></div>
            <div class="admin-panel__body admin-timeline">
              <div><span></span><p>Cập nhật tồn kho RG Nu Gundam</p><small>09:12 hôm nay</small></div>
              <div><span></span><p>Duyệt đơn #ICHIE-284619 sang đóng gói</p><small>08:45 hôm nay</small></div>
              <div><span></span><p>Tạo mã GUNDAM15 cho chiến dịch cuối tuần</p><small>Hôm qua</small></div>
            </div>
          </article>
        </section>
      </section>`;
  }

  // Hàm tạo thanh công cụ bảng
  // Công dụng: Cung cấp ô tìm kiếm và filter giả lập cho các trang quản trị
  function toolbar(placeholder) {
    return `<div class="admin-toolbar" ${aos('fade-up', 90, 600)}><input class="admin-input js-admin-search" type="search" placeholder="${placeholder}"><select class="admin-select"><option>Tất cả trạng thái</option><option>Đang bán</option><option>Đang xử lý</option><option>Hoàn tất</option></select><div class="admin-toolbar__spacer"></div><button class="admin-btn admin-btn--ghost" type="button"><i class="fa-solid fa-filter"></i>Lọc</button></div>`;
  }

  // Hàm tạo control ảnh upload
  // Công dụng: Dùng FileReader để xem trước ảnh sản phẩm, avatar, logo trước khi lưu
  function uploadField(name, image, label) {
    const src = image || '../assets/images/logo/logo-ichie.png';
    return `
      <div class="admin-field admin-field--wide">
        <span class="admin-field__label">${label}</span>
        <div class="admin-upload">
          <div class="admin-upload__preview"><img src="${escapeHtml(src)}" alt="${label}" data-image-preview></div>
          <div class="admin-upload__content">
            <strong>Chọn ảnh từ máy</strong>
            <span>Hỗ trợ PNG, JPG, WEBP. Ảnh sẽ được xem trước ngay trong form.</span>
            <div class="admin-upload__actions">
              <label class="admin-btn admin-btn--ghost" for="${name}File"><i class="fa-solid fa-image"></i> Tải ảnh</label>
              <button class="admin-btn admin-btn--danger" type="button" data-remove-upload><i class="fa-solid fa-trash-can"></i> Xóa ảnh</button>
            </div>
            <input id="${name}File" class="admin-upload__input" type="file" accept="image/*" data-image-input>
            <input type="hidden" name="${name}" value="${escapeHtml(image || '')}" data-image-value>
          </div>
        </div>
      </div>`;
  }

  // Hàm tạo input form admin
  // Công dụng: Sinh field chuẩn để modal các trang dùng chung style
  function inputField(label, name, value = '', type = 'text', extra = '') {
    return `<div class="admin-field"><label>${label}</label><input class="admin-input" name="${name}" type="${type}" value="${escapeHtml(value)}" ${extra}></div>`;
  }

  // Hàm tạo textarea form admin
  // Công dụng: Sinh vùng ghi chú hoặc mô tả dài trong modal quản trị
  function textareaField(label, name, value = '') {
    return `<div class="admin-field admin-field--wide"><label>${label}</label><textarea class="admin-textarea" name="${name}">${escapeHtml(value)}</textarea></div>`;
  }

  // Hàm tạo select form admin
  // Công dụng: Sinh danh sách lựa chọn và chọn sẵn giá trị hiện tại
  function selectField(label, name, value, options) {
    return `<div class="admin-field"><label>${label}</label><select class="admin-select" name="${name}">${options.map((option) => `<option value="${escapeHtml(option)}" ${option === value ? 'selected' : ''}>${escapeHtml(option)}</option>`).join('')}</select></div>`;
  }

  // Hàm lấy dữ liệu mặc định
  // Công dụng: Chuẩn bị object rỗng nhưng đủ field cho thao tác thêm mới
  function blankEntity(type) {
    const today = '13/06/2026';
    const samples = {
      products: { brand: 'Bandai Namco', name: '', category: 'Gundam', price: 0, stock: 1, status: 'Đang bán', img: '', description: '' },
      orders: { code: '#ICHIE-' + Math.floor(100000 + Math.random() * 899999), customer: '', product: '', total: 0, status: 'Chờ xác nhận', date: today, phone: '', address: '', payment: 'COD', note: '' },
      users: { name: '', email: '', phone: '', role: 'Khách hàng', status: 'Hoạt động', avatar: '', permissions: [] },
      coupons: { code: '', description: '', type: 'Số tiền', value: 0, used: 0, min: 0, limit: 100, expire: '31/12/2026', status: 'Đang chạy' },
      categories: { name: '', slug: '', description: '', count: 0, status: 'Hoạt động', icon: 'fa-tags' },
      revenue: { month: 'Tháng 06', revenue: 0, orders: 0, growth: 0, note: '' },
      suppliers: { name: '', group: '', address: '', email: '', phone: '', country: 'Nhật Bản', contract: '31/12/2026', status: 'Đang nhập', logo: '' },
      posts: { title: '', category: 'news', categoryLabel: 'Tin tức', author: 'ichiE Team', date: today, status: 'Nháp', thumbnail: '', views: 0, excerpt: '' },
      usedItems: { name: '', category: 'gundam', condition: 'good', conditionLabel: 'Tốt · còn box', originalPrice: 0, usedPrice: 0, seller: '', phone: '', date: today, status: 'Chờ định giá', img: '', note: '' },
      contacts: { name: '', email: '', phone: '', topic: 'Tư vấn sản phẩm', message: '', date: today, status: 'Chưa đọc' },
      profile: { ...getState().profile }
    };
    return samples[type] || {};
  }

  // Hàm tạo form theo loại dữ liệu
  // Công dụng: Mỗi trang admin có đầy đủ field riêng, bao gồm ảnh, voucher và phân quyền
  function entityFormTemplate(type, item) {
    if (type === 'products') {
      return `
        ${uploadField('img', item.img, 'Ảnh sản phẩm')}
        <div class="admin-modal__grid">
          ${inputField('Tên sản phẩm', 'name', item.name)}
          ${inputField('Thương hiệu', 'brand', item.brand)}
          ${selectField('Danh mục', 'category', item.category, ['Gundam', 'Figure', 'Tokusatsu', 'Phụ kiện', 'Model Kit'])}
          ${inputField('Giá bán', 'price', item.price, 'number', 'min="0"')}
          ${inputField('Tồn kho', 'stock', item.stock, 'number', 'min="0"')}
          ${selectField('Trạng thái', 'status', item.status, ['Đang bán', 'Pre-order', 'Tạm hết', 'Ẩn'])}
        </div>
        ${textareaField('Mô tả ngắn', 'description', item.description)}`;
    }

    if (type === 'orders') {
      return `
        <div class="admin-modal__grid">
          ${inputField('Mã đơn', 'code', item.code)}
          ${inputField('Khách hàng', 'customer', item.customer)}
          ${inputField('Số điện thoại', 'phone', item.phone)}
          ${inputField('Ngày đặt', 'date', item.date)}
          ${inputField('Sản phẩm chính', 'product', item.product)}
          ${inputField('Tổng tiền', 'total', item.total, 'number', 'min="0"')}
          ${selectField('Trạng thái', 'status', item.status, ['Chờ xác nhận', 'Đang đóng gói', 'Đang giao', 'Hoàn tất', 'Đã hủy', 'Pre-order'])}
          ${selectField('Thanh toán', 'payment', item.payment, ['COD', 'Chuyển khoản', 'MoMo', 'VNPay'])}
        </div>
        ${textareaField('Địa chỉ giao hàng', 'address', item.address)}
        ${textareaField('Ghi chú', 'note', item.note)}`;
    }

    if (type === 'users') {
      const permissions = ['products', 'orders', 'users', 'coupons', 'categories', 'revenue', 'suppliers'];
      return `
        ${uploadField('avatar', item.avatar, 'Ảnh đại diện')}
        <div class="admin-modal__grid">
          ${inputField('Họ tên', 'name', item.name)}
          ${inputField('Email', 'email', item.email, 'email')}
          ${inputField('Số điện thoại', 'phone', item.phone)}
          ${selectField('Vai trò', 'role', item.role, ['Admin', 'Staff', 'Kho', 'Khách hàng'])}
          ${selectField('Trạng thái', 'status', item.status, ['Hoạt động', 'Gold Member', 'Tạm khóa', 'Chờ xác minh'])}
        </div>
        <div class="admin-field admin-field--wide">
          <span class="admin-field__label">Quyền truy cập admin</span>
          <div class="admin-permission-grid">
            ${permissions.map((permission) => `<label><input type="checkbox" name="permissions" value="${permission}" ${item.permissions?.includes(permission) ? 'checked' : ''}> ${permission}</label>`).join('')}
          </div>
        </div>`;
    }

    if (type === 'coupons') {
      return `
        <div class="admin-modal__grid">
          ${inputField('Mã voucher', 'code', item.code)}
          ${inputField('Mô tả', 'description', item.description)}
          ${selectField('Loại giảm', 'type', item.type, ['Số tiền', 'Phần trăm'])}
          ${inputField('Giá trị', 'value', item.value, 'number', 'min="0"')}
          ${inputField('Đơn tối thiểu', 'min', item.min, 'number', 'min="0"')}
          ${inputField('Giới hạn lượt dùng', 'limit', item.limit, 'number', 'min="0"')}
          ${inputField('Đã dùng', 'used', item.used, 'number', 'min="0"')}
          ${inputField('Hết hạn', 'expire', item.expire)}
          ${selectField('Trạng thái', 'status', item.status, ['Đang chạy', 'Tạm dừng', 'Hết hạn'])}
        </div>`;
    }

    if (type === 'categories') {
      return `
        <div class="admin-modal__grid">
          ${inputField('Tên danh mục', 'name', item.name)}
          ${inputField('Slug', 'slug', item.slug)}
          ${inputField('Icon FontAwesome', 'icon', item.icon)}
          ${inputField('Số sản phẩm', 'count', item.count, 'number', 'min="0"')}
          ${selectField('Trạng thái', 'status', item.status, ['Hoạt động', 'Tạm ẩn'])}
        </div>
        ${textareaField('Mô tả', 'description', item.description)}`;
    }

    if (type === 'revenue') {
      return `
        <div class="admin-modal__grid">
          ${inputField('Tháng', 'month', item.month)}
          ${inputField('Doanh thu', 'revenue', item.revenue, 'number', 'min="0"')}
          ${inputField('Đơn hàng', 'orders', item.orders, 'number', 'min="0"')}
          ${inputField('Tỉ lệ tăng (%)', 'growth', item.growth, 'number')}
        </div>
        ${textareaField('Ghi chú báo cáo', 'note', item.note)}`;
    }

    if (type === 'posts') {
      return `
        ${uploadField('thumbnail', item.thumbnail, 'Ảnh đại diện bài viết')}
        <div class="admin-modal__grid">
          ${inputField('Tiêu đề bài viết', 'title', item.title)}
          ${inputField('Tác giả / bút danh', 'author', item.author)}
          ${selectField('Chủ đề', 'categoryLabel', item.categoryLabel, ['Tin tức', 'Review', 'Hướng dẫn build', 'Sự kiện', 'Mẹo bảo quản'])}
          ${inputField('Ngày gửi', 'date', item.date)}
          ${inputField('Lượt xem', 'views', item.views, 'number', 'min="0"')}
          ${selectField('Trạng thái', 'status', item.status, ['Đã đăng', 'Chờ duyệt', 'Nháp', 'Từ chối'])}
        </div>
        ${textareaField('Tóm tắt hiển thị ngoài danh sách', 'excerpt', item.excerpt)}
        <div class="admin-field admin-field--wide">
          <label>Nội dung bài viết (HTML: dùng &lt;p&gt; cho đoạn, &lt;h3&gt; cho tiểu mục)</label>
          <textarea class="admin-textarea admin-textarea--body" name="body">${escapeHtml(item.body)}</textarea>
        </div>`;
    }

    if (type === 'usedItems') {
      return `
        ${uploadField('img', item.img, 'Ảnh sản phẩm 2nd')}
        <div class="admin-modal__grid">
          ${inputField('Tên sản phẩm', 'name', item.name)}
          ${selectField('Danh mục', 'category', item.category, ['gundam', 'tokusatsu', 'figure', 'model-kit', 'other'])}
          ${selectField('Tình trạng', 'conditionLabel', item.conditionLabel, ['Như mới 99%', 'Tốt · còn box', 'Đã sơn/custom', 'Thiếu phụ kiện'])}
          ${inputField('Giá gốc', 'originalPrice', item.originalPrice, 'number', 'min="0"')}
          ${inputField('Giá bán 2nd', 'usedPrice', item.usedPrice, 'number', 'min="0"')}
          ${inputField('Người bán', 'seller', item.seller)}
          ${inputField('Số điện thoại', 'phone', item.phone)}
          ${inputField('Ngày gửi', 'date', item.date)}
          ${selectField('Trạng thái', 'status', item.status, ['Đang bán', 'Chờ định giá', 'Đã bán', 'Đã từ chối'])}
        </div>
        ${textareaField('Ghi chú tình trạng', 'note', item.note)}`;
    }

    if (type === 'contacts') {
      return `
        <div class="admin-modal__grid">
          ${inputField('Người gửi', 'name', item.name)}
          ${inputField('Email', 'email', item.email, 'email')}
          ${inputField('Số điện thoại', 'phone', item.phone)}
          ${selectField('Chủ đề', 'topic', item.topic, ['Tư vấn sản phẩm', 'Pre-order / đặt cọc', 'Kiểm tra đơn hàng', 'Bảo hành / đổi trả', 'Hợp tác với ichiE'])}
          ${inputField('Ngày gửi', 'date', item.date)}
          ${selectField('Trạng thái', 'status', item.status, ['Chưa đọc', 'Đang xử lý', 'Đã xử lý'])}
        </div>
        ${textareaField('Nội dung liên hệ', 'message', item.message)}`;
    }

    if (type === 'suppliers') {
      return `
        ${uploadField('logo', item.logo, 'Logo hoặc ảnh đối tác')}
        <div class="admin-modal__grid">
          ${inputField('Nhà phân phối', 'name', item.name)}
          ${inputField('Nhóm hàng', 'group', item.group)}
          ${inputField('Email', 'email', item.email, 'email')}
          ${inputField('Số điện thoại', 'phone', item.phone)}
          ${inputField('Quốc gia', 'country', item.country)}
          ${inputField('Hạn hợp đồng', 'contract', item.contract)}
          ${selectField('Trạng thái', 'status', item.status, ['Đối tác chính', 'Đang nhập', 'Pre-order', 'Tạm dừng'])}
        </div>
        ${textareaField('Địa chỉ', 'address', item.address)}`;
    }

    return `
      ${uploadField('avatar', item.avatar, 'Ảnh hồ sơ admin')}
      <div class="admin-modal__grid">
        ${inputField('Họ tên', 'name', item.name)}
        ${inputField('Email', 'email', item.email, 'email')}
        ${inputField('Số điện thoại', 'phone', item.phone)}
        ${inputField('Vai trò', 'role', item.role)}
        ${inputField('Nhãn quyền', 'note', item.note)}
      </div>`;
  }

  // Hàm lấy tiêu đề modal theo loại dữ liệu
  // Công dụng: Hiển thị đúng ngữ cảnh thêm hoặc sửa trên từng trang admin
  function entityTitle(type, mode) {
    const names = {
      products: 'sản phẩm',
      orders: 'đơn hàng',
      users: 'tài khoản',
      coupons: 'voucher',
      categories: 'danh mục',
      revenue: 'báo cáo doanh thu',
      suppliers: 'nhà phân phối',
      posts: 'bài viết blog',
      usedItems: 'tin hàng 2nd',
      contacts: 'liên hệ',
      profile: 'hồ sơ admin'
    };
    return `${mode === 'add' ? 'Thêm' : 'Sửa'} ${names[type] || 'dữ liệu'}`;
  }

  // Hàm mở modal theo dữ liệu
  // Công dụng: Đổ dữ liệu hiện tại vào form thêm hoặc sửa cho đúng trang admin
  function openEntityModal(type, mode, index) {
    const modal = $('#adminModal');
    if (!modal) return;
    const state = getState();
    const source = type === 'profile' ? state.profile : state[type]?.[index];
    const item = mode === 'add' ? blankEntity(type) : { ...blankEntity(type), ...(source || {}) };
    $('#adminModalTitle').textContent = entityTitle(type, mode);
    $('#adminModalBody').innerHTML = `
      <form id="adminEntityForm" class="admin-entity-form" data-type="${type}" data-mode="${mode}" data-index="${index ?? ''}">
        ${entityFormTemplate(type, item)}
      </form>`;
    const foot = $('.admin-modal__foot', modal);
    if (foot) {
      foot.innerHTML = `
        <button class="admin-btn admin-btn--ghost" type="button" data-close-modal>Hủy</button>
        <button class="admin-btn admin-btn--primary" type="button" data-save-entity><i class="fa-solid fa-floppy-disk"></i> Lưu thay đổi</button>`;
    }
    modal.classList.add('is-open');
  }

  // Hàm mở modal đọc toàn văn bài viết
  // Công dụng: Cho admin đọc đầy đủ nội dung người dùng gửi, rồi sửa hoặc duyệt đăng ngay trong modal
  function openPostPreview(index) {
    const modal = $('#adminModal');
    const post = getState().posts?.[index];
    if (!modal || !post) return;
    const pending = /chờ|nháp/i.test(String(post.status));

    $('#adminModalTitle').textContent = 'Nội dung bài viết';
    $('#adminModalBody').innerHTML = `
      <article class="admin-post-preview">
        <div class="admin-post-preview__meta">
          ${badge(post.status)}
          <span><i class="fa-solid fa-tag"></i> ${escapeHtml(post.categoryLabel)}</span>
          <span><i class="fa-regular fa-user"></i> ${escapeHtml(post.author)}</span>
          <span><i class="fa-regular fa-calendar"></i> ${escapeHtml(post.date)}</span>
          <span><i class="fa-solid fa-inbox"></i> ${escapeHtml(post.source || 'ichiE Team')}</span>
        </div>
        <h3 class="admin-post-preview__title">${escapeHtml(post.title)}</h3>
        ${post.thumbnail ? `<img class="admin-post-preview__cover" src="${escapeHtml(post.thumbnail)}" alt="${escapeHtml(post.title)}">` : ''}
        ${post.excerpt ? `<p class="admin-post-preview__excerpt">${escapeHtml(post.excerpt)}</p>` : ''}
        <div class="admin-post-preview__body">${post.body || '<p><em>Bài viết chưa có nội dung chi tiết.</em></p>'}</div>
      </article>`;

    const foot = $('.admin-modal__foot', modal);
    if (foot) {
      foot.innerHTML = `
        <button class="admin-btn admin-btn--ghost" type="button" data-close-modal>Đóng</button>
        <button class="admin-btn admin-btn--ghost" type="button" data-entity-edit="posts" data-index="${index}"><i class="fa-solid fa-pen"></i> Chỉnh sửa</button>
        ${pending ? `
          <button class="admin-btn admin-btn--ghost" type="button" data-moderate="reject" data-entity="posts" data-index="${index}"><i class="fa-solid fa-xmark"></i> Từ chối</button>
          <button class="admin-btn admin-btn--primary" type="button" data-moderate="approve" data-entity="posts" data-index="${index}"><i class="fa-solid fa-check"></i> Duyệt &amp; đăng</button>`
        : `<button class="admin-btn admin-btn--primary" type="button" data-close-modal><i class="fa-solid fa-check"></i> Đã xem</button>`}`;
    }
    modal.classList.add('is-open');
  }

  // Hàm mở modal admin
  // Công dụng: Hiển thị form mẫu dùng cho các thao tác phụ như cài đặt nhanh
  function openModal(title) {
    const modal = $('#adminModal');
    if (!modal) return;
    $('#adminModalTitle').textContent = title || 'Thông tin';
    $('#adminModalBody').innerHTML = `
      <div class="admin-modal__grid">
        <div class="admin-field"><label>Tên hiển thị</label><input class="admin-input" placeholder="Nhập tên hoặc mã"></div>
        <div class="admin-field"><label>Trạng thái</label><select class="admin-select"><option>Hoạt động</option><option>Tạm dừng</option><option>Ẩn</option></select></div>
      </div>
      <div class="admin-field"><label>Ghi chú</label><textarea class="admin-textarea" placeholder="Ghi chú nội bộ cho admin..."></textarea></div>`;
    const foot = $('.admin-modal__foot', modal);
    if (foot) {
      foot.innerHTML = `<button class="admin-btn admin-btn--ghost" type="button" data-close-modal>Đóng</button><button class="admin-btn admin-btn--primary" type="button" data-close-modal>Đã hiểu</button>`;
    }
    modal.classList.add('is-open');
  }

  // Hàm đóng modal admin
  // Công dụng: Ẩn modal và giữ giao diện không cần reload trang
  function closeModal() {
    $('#adminModal')?.classList.remove('is-open');
  }

  // Hàm đọc dữ liệu form
  // Công dụng: Chuyển FormData thành object đúng kiểu dữ liệu trước khi lưu vào state
  function readEntityForm(form) {
    const data = Object.fromEntries(new FormData(form).entries());
    data.permissions = new FormData(form).getAll('permissions');
    ['price', 'stock', 'total', 'value', 'used', 'min', 'limit', 'count', 'revenue', 'orders', 'growth', 'originalPrice', 'usedPrice', 'views'].forEach((key) => {
      if (key in data) data[key] = toNumber(data[key]);
    });
    return data;
  }

  // Hàm lưu dữ liệu entity
  // Công dụng: Thêm mới hoặc cập nhật dòng đang chọn rồi render lại trang hiện tại
  function saveEntity() {
    const form = $('#adminEntityForm');
    if (!form) return;
    const type = form.dataset.type;
    const mode = form.dataset.mode;
    const index = Number(form.dataset.index);
    const state = getState();
    const data = readEntityForm(form);

    if (type === 'profile') {
      state.profile = { ...state.profile, ...data };
    } else if (mode === 'add') {
      state[type].unshift(data);
    } else {
      state[type][index] = { ...state[type][index], ...data };
    }

    closeModal();
    renderCurrentPage();
    showToast(mode === 'add' ? 'Đã thêm dữ liệu mới.' : 'Đã lưu thay đổi.');
  }

  // Hàm xóa dữ liệu entity
  // Công dụng: Xóa dòng được chọn khỏi state và cập nhật bảng ngay lập tức
  function deleteEntity(type, index) {
    const state = getState();
    if (!state[type]?.[index]) return;
    const ok = window.confirm('Bạn chắc muốn xóa mục này khỏi trang admin?');
    if (!ok) return;
    state[type].splice(index, 1);
    renderCurrentPage();
    showToast('Đã xóa dữ liệu khỏi danh sách.', 'danger');
  }

  // Hàm kiểm duyệt nội dung cộng đồng
  // Công dụng: Duyệt hoặc từ chối bài viết / yêu cầu ký gửi do người dùng gửi lên
  function moderateEntity(type, index, action) {
    const state = getState();
    const item = state[type]?.[index];
    if (!item) return;

    if (action === 'approve') {
      if (type === 'posts') {
        // Chỉ cho đăng khi bài đã có nội dung — admin phải xem/chỉnh sửa trước
        if (!String(item.body || '').trim()) {
          showToast('Bài viết chưa có nội dung. Hãy chỉnh sửa và bổ sung trước khi đăng.', 'danger');
          openEntityModal('posts', 'edit', index);
          return;
        }
        item.status = 'Đã đăng';
        showToast('Đã duyệt bài viết, nội dung sẽ hiển thị ở trang Cộng đồng.');
      } else {
        if (toNumber(item.usedPrice) <= 0) {
          showToast('Cần nhập giá bán 2nd trước khi duyệt tin này.', 'danger');
          openEntityModal(type, 'edit', index);
          return;
        }
        item.status = 'Đang bán';
        showToast('Đã duyệt tin ký gửi, sản phẩm được đăng lên chợ 2nd.');
      }
    } else {
      item.status = type === 'posts' ? 'Từ chối' : 'Đã từ chối';
      showToast('Đã từ chối yêu cầu này.', 'danger');
    }
    closeModal(); // đóng modal xem nội dung nếu thao tác được gọi từ trong đó
    renderCurrentPage();
  }

  // Hàm xem trước ảnh upload
  // Công dụng: Đọc ảnh từ máy và lưu data URL vào input ẩn của form
  function previewUpload(input) {
    const file = input.files?.[0];
    const upload = input.closest('.admin-upload');
    if (!file || !upload) return;
    const reader = new FileReader();
    reader.addEventListener('load', () => {
      $('[data-image-preview]', upload).src = reader.result;
      $('[data-image-value]', upload).value = reader.result;
    });
    reader.readAsDataURL(file);
  }

  // Hàm xóa ảnh upload
  // Công dụng: Trả preview về logo mặc định và bỏ giá trị ảnh trong form
  function removeUpload(button) {
    const upload = button.closest('.admin-upload');
    if (!upload) return;
    $('[data-image-preview]', upload).src = '../assets/images/logo/logo-ichie.png';
    $('[data-image-value]', upload).value = '';
    const input = $('[data-image-input]', upload);
    if (input) input.value = '';
  }

  // Hàm hiện thông báo nhanh
  // Công dụng: Phản hồi sau khi thêm, sửa hoặc xóa dữ liệu admin
  function showToast(message, tone = 'success') {
    let toast = $('#adminToast');
    if (!toast) {
      toast = document.createElement('div');
      toast.id = 'adminToast';
      toast.className = 'admin-toast';
      document.body.appendChild(toast);
    }
    toast.className = `admin-toast admin-toast--${tone} is-show`;
    toast.textContent = message;
    window.clearTimeout(showToast.timer);
    showToast.timer = window.setTimeout(() => toast.classList.remove('is-show'), 2200);
  }

  // Hàm gắn motion cho phần HTML tĩnh
  // Công dụng: Bổ sung AOS cho sidebar, topbar và trang đăng nhập không render qua template
  function enhanceStaticMotion() {
    [
      ['.admin-sidebar', 'fade-right', 0],
      ['.admin-topbar', 'fade-down', 60],
      ['.admin-login', 'zoom-in-up', 0],
      ['.admin-login__visual', 'fade-right', 80],
      ['.admin-login__form', 'fade-left', 140]
    ].forEach(([selector, animation, delay]) => {
      $$(selector).forEach((element) => {
        if (element.hasAttribute('data-aos')) return;
        element.setAttribute('data-aos', animation);
        element.setAttribute('data-aos-delay', delay);
        element.setAttribute('data-aos-duration', '700');
      });
    });
  }

  // Hàm tạo AOS dự phòng
  // Công dụng: Giữ hiệu ứng data-aos hoạt động ngay cả khi CDN AOS không tải được
  function ensureAosFallback() {
    if (window.AOS) return;
    let observer = null;
    const prepare = () => {
      $$('[data-aos]').forEach((element) => {
        element.classList.add('aos-init');
        element.style.transitionDuration = (element.dataset.aosDuration || 650) + 'ms';
        element.style.transitionDelay = (element.dataset.aosDelay || 0) + 'ms';
      });
    };
    const reveal = () => {
      $$('[data-aos]').forEach((element) => {
        const rect = element.getBoundingClientRect();
        if (rect.top < window.innerHeight - 40 && rect.bottom > 0) {
          element.classList.add('aos-animate');
        }
      });
    };
    const observe = () => {
      if (observer) observer.disconnect();
      if (!('IntersectionObserver' in window)) {
        reveal();
        return;
      }
      observer = new IntersectionObserver((entries) => {
        entries.forEach((entry) => {
          if (entry.isIntersecting) {
            entry.target.classList.add('aos-animate');
            observer.unobserve(entry.target);
          }
        });
      }, { threshold: 0.12, rootMargin: '0px 0px -40px 0px' });
      $$('[data-aos]').forEach((element) => observer.observe(element));
    };

    window.AOS = {
      init() {
        prepare();
        observe();
        reveal();
      },
      refresh() {
        prepare();
        reveal();
      },
      refreshHard() {
        prepare();
        observe();
        reveal();
      }
    };
  }

  // Hàm khởi tạo AOS admin
  // Công dụng: Bật hiệu ứng cuộn nếu thư viện AOS đã được tải, vẫn an toàn khi CDN lỗi
  function initAdminMotion() {
    enhanceStaticMotion();
    ensureAosFallback();
    if (!window.AOS) return;
    window.AOS.init({
      duration: 650,
      easing: 'ease-out-cubic',
      once: true,
      offset: 70,
      delay: 40,
      mirror: false,
      anchorPlacement: 'top-bottom'
    });
  }

  // Hàm làm mới AOS
  // Công dụng: Cập nhật lại hiệu ứng sau khi render bảng hoặc CRUD thay đổi DOM
  function refreshAdminMotion() {
    enhanceStaticMotion();
    if (window.AOS) window.AOS.refreshHard();
  }

  // Hàm render nội dung trang hiện tại
  // Công dụng: Chọn renderer theo data-admin-page trên body
  function renderCurrentPage() {
    const page = document.body.dataset.adminPage;
    const content = $('#adminContent');
    if (!content) return;
    const renderers = { dashboard: renderDashboard, products: renderProducts, orders: renderOrders, users: renderUsers, coupons: renderCoupons, categories: renderCategories, revenue: renderRevenue, suppliers: renderSuppliers, profile: renderProfile, posts: renderPosts, 'used-items': renderUsedItems, contacts: renderContacts };
    content.classList.remove('is-rendered');
    content.innerHTML = (renderers[page] || renderDashboard)();
    window.requestAnimationFrame(() => {
      content.classList.add('is-rendered');
      refreshAdminMotion();
    });
    renderSidebar(page);
  }

  // Hàm lọc bảng admin
  // Công dụng: Tìm kiếm nhanh trên các dòng bảng đang hiển thị
  function bindSearch() {
    document.addEventListener('input', (event) => {
      const input = event.target.closest('.js-admin-search');
      if (!input) return;
      const keyword = input.value.trim().toLowerCase();
      $$('.js-admin-table tbody tr').forEach((row) => {
        row.style.display = row.textContent.toLowerCase().includes(keyword) ? '' : 'none';
      });
    });
  }

  // Hàm khởi tạo dropdown hồ sơ admin
  // Công dụng: Biến cụm avatar trên topbar thành menu nhanh đến hồ sơ, cài đặt và đăng xuất
  function initAdminProfileDropdown() {
    const user = $('.admin-topbar__user');
    if (!user || user.dataset.dropdownReady === 'true') return;
    user.dataset.dropdownReady = 'true';
    user.setAttribute('tabindex', '0');
    user.setAttribute('role', 'button');
    user.setAttribute('aria-haspopup', 'menu');
    user.setAttribute('aria-expanded', 'false');
    user.insertAdjacentHTML('beforeend', `
      <i class="fa-solid fa-chevron-down admin-topbar__chevron" aria-hidden="true"></i>
      <div class="admin-profile-menu" role="menu">
        <div class="admin-profile-menu__head">
          <div class="admin-topbar__avatar">A</div>
          <div><strong>Admin ichiE</strong><span>admin@ichie.vn</span></div>
        </div>
        <a href="profile.html" role="menuitem"><i class="fa-regular fa-user"></i> Hồ sơ admin</a>
        <button type="button" data-open-modal="Cài đặt nhanh" role="menuitem"><i class="fa-solid fa-sliders"></i> Cài đặt nhanh</button>
        <a href="../index.html" role="menuitem"><i class="fa-solid fa-store"></i> Về cửa hàng</a>
        <a class="is-danger" href="login.html" role="menuitem"><i class="fa-solid fa-right-from-bracket"></i> Đăng xuất</a>
      </div>`);

    user.addEventListener('click', (event) => {
      const modalTarget = event.target.closest('[data-open-modal]');
      if (modalTarget) {
        openModal(modalTarget.dataset.openModal);
        user.classList.remove('is-open');
        user.setAttribute('aria-expanded', 'false');
        event.stopPropagation();
        return;
      }
      const opened = user.classList.toggle('is-open');
      user.setAttribute('aria-expanded', String(opened));
      event.stopPropagation();
    });
    document.addEventListener('click', () => {
      user.classList.remove('is-open');
      user.setAttribute('aria-expanded', 'false');
    });
    user.addEventListener('keydown', (event) => {
      if (event.key === 'Escape') {
        user.classList.remove('is-open');
        user.setAttribute('aria-expanded', 'false');
      }
    });
  }

  // Hàm khởi tạo layout admin
  // Công dụng: Gắn sidebar, modal, CRUD, upload ảnh và hành vi chung của các trang admin
  function initAdminShell() {
    renderCurrentPage();
    initAdminProfileDropdown();
    initAdminMotion();
    bindSearch();
    $('#sidebarToggle')?.addEventListener('click', () => {
      $('#adminSidebar')?.classList.toggle('is-open');
      $('#adminBackdrop')?.classList.toggle('is-open');
    });
    $('#adminBackdrop')?.addEventListener('click', () => {
      $('#adminSidebar')?.classList.remove('is-open');
      $('#adminBackdrop')?.classList.remove('is-open');
    });
    document.addEventListener('click', (event) => {
      const add = event.target.closest('[data-entity-add]');
      const edit = event.target.closest('[data-entity-edit]');
      const remove = event.target.closest('[data-entity-delete]');
      const open = event.target.closest('[data-open-modal]');
      const moderate = event.target.closest('[data-moderate]');
      const preview = event.target.closest('[data-preview-post]');

      if (preview) openPostPreview(Number(preview.dataset.previewPost));
      if (moderate) moderateEntity(moderate.dataset.entity, Number(moderate.dataset.index), moderate.dataset.moderate);
      if (add) openEntityModal(add.dataset.entityAdd, 'add');
      if (edit) openEntityModal(edit.dataset.entityEdit, 'edit', Number(edit.dataset.index));
      if (remove) deleteEntity(remove.dataset.entityDelete, Number(remove.dataset.index));
      if (event.target.closest('[data-save-entity]')) saveEntity();
      if (event.target.closest('[data-remove-upload]')) removeUpload(event.target.closest('[data-remove-upload]'));
      if (open && !event.target.closest('.admin-profile-menu')) openModal(open.dataset.openModal);
      if (event.target.closest('[data-close-modal]')) closeModal();
    });
    document.addEventListener('change', (event) => {
      const input = event.target.closest('[data-image-input]');
      if (input) previewUpload(input);
    });
  }

  // Hàm khởi tạo đăng nhập admin
  // Công dụng: Demo đăng nhập và chuyển vào dashboard trong môi trường tĩnh
  function initAdminLogin() {
    const form = $('#adminLoginForm');
    if (!form) return;
    form.addEventListener('submit', (event) => {
      event.preventDefault();
      localStorage.setItem('ichie-admin-demo', 'ok');
      const message = $('#adminLoginMessage');
      message.textContent = 'Đăng nhập demo thành công. Đang mở Dashboard...';
      message.classList.add('is-show');
      window.setTimeout(() => { window.location.href = 'dashboard.html'; }, 500);
    });
  }

  document.addEventListener('DOMContentLoaded', () => {
    initAdminShell();
    initAdminLogin();
  });
})();
