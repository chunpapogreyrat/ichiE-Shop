# Bảng đối chiếu yêu cầu đề cương ↔ chức năng đã hiện thực

> **Đồ án**: Website thương mại điện tử mô hình & đồ chơi sở thích — ichiE Shop
> **Ngày cập nhật**: 15/10/2026 (sau PR #31 — Sprint A, B, C, D3, D4 và biến thể sản phẩm đã merge vào `main`)
>
> **Hai văn bản được đối chiếu**
> - **ĐATN** — Đề cương đồ án tốt nghiệp (`docs/de-cuong/De_Cuong_Do_An_Tot_Nghiep_ichiE_Shop.docx`): FR-01…FR-07, **bắt buộc**.
> - **CNPM** — Báo cáo đồ án Công nghệ phần mềm (`docs/de-cuong/DoAnMonHoc_ichiE_Shop.docx`): FR-01…FR-13, NFR-01…NFR-08.
>
> Cột "Hiện thực" ghi **route thật** trong mã nguồn (đã kiểm). API (qua Gateway) ở `http://localhost:5100`, MVC ở `http://localhost:5200`.
> Ký hiệu: ✅ đủ · 🔶 một phần (ghi rõ phần thiếu) · ➖ ngoài phạm vi (đưa vào "hướng phát triển").

---

## 1. Tóm tắt

| Văn bản | Đủ | Một phần | Ngoài phạm vi |
|---|:---:|:---:|:---:|
| ĐATN FR-01…07 | **7/7** | 0 | 0 |
| CNPM FR-01…13 | **13/13** (FR-12: góc trưng bày bỏ theo quyết định chủ shop) | 0 | — |
| CNPM NFR-01…08 | 8 | 0 | — |

Kiểm thử tự động: **320 test** (xUnit — unit trên EF InMemory + integration qua `WebApplicationFactory` trên SQL Server thật), 100% đạt.
Build 0 lỗi, 0 cảnh báo. Kiểm thử thủ công: xem `docs/kiem-thu-thu-cong.md`.

---

## 2. Đề cương ĐATN (bắt buộc)

| Mã | Yêu cầu (nguyên văn rút gọn) | Hiện thực | Trạng thái |
|---|---|---|:---:|
| FR-01 | **Quản lý tài khoản** — đăng ký, đăng nhập, quên mật khẩu, cập nhật hồ sơ và địa chỉ nhận hàng | MVC `/Auth/Login` (3 tab đăng nhập/đăng ký/quên mật khẩu), `/Auth/ResetPassword`, `/Account/Profile` (hồ sơ, đổi mật khẩu, sổ địa chỉ). API `api/auth/register`, `login`, `me` (GET/PUT), `change-password`, `forgot-password`, `reset-password`; `api/addresses` (CRUD + `{id}/default`). Địa chỉ theo **34 tỉnh/thành mới** + phường/xã chọn theo tỉnh | ✅ |
| FR-02 | **Quản lý sản phẩm (hiển thị)** — danh sách, chi tiết, ảnh, giá, tồn kho, sale, pre-order | MVC `/`, `/Products`, `/Products/Detail?id=`. API `api/products`, `api/products/{id}` (kèm ảnh, biến thể, hàng 2nd cùng mẫu). Nhãn Sale/Pre-order/Hết hàng; giá theo biến thể | ✅ |
| FR-03 | **Tìm kiếm & lọc** — tên, thương hiệu, series, category, khoảng giá, trạng thái | API `api/products?search=&categoryId=&brandId=&seriesId=&status=&grade=&scale=&minPrice=&maxPrice=&sort=&page=&pageSize=` — lọc/sắp/phân trang **phía server**; `api/products/facets`. MVC: bộ lọc kiểu Shopee + lớp phủ tìm kiếm | ✅ |
| FR-04 | **Giỏ hàng** — thêm, đổi số lượng, xóa, tạm tính, phí vận chuyển | MVC `/Cart`, `POST /Cart/Add|Update|Remove|ApplyCoupon`, `GET /Cart/Summary` (ngăn giỏ). Giỏ theo dòng sản phẩm + biến thể + món 2nd; ngưỡng freeship lấy từ server | ✅ |
| FR-05 | **Thanh toán** — thông tin nhận hàng, chọn vận chuyển, chọn phương thức thanh toán, đặt hàng | MVC `/Checkout`, `POST /Checkout/Place`, `/Checkout/Success`. API `POST api/orders` (transaction: giữ giá, trừ kho theo biến thể, áp voucher, phí ship theo phương thức tính server). Thanh toán COD/chuyển khoản/MoMo/VNPay **mô phỏng** — admin xác nhận đã thu tiền | ✅ |
| FR-06 | **Theo dõi đơn hàng** — lịch sử, chi tiết, trạng thái | MVC `/Account/MyOrders`, `/Account/OrderDetail?code=`. API `api/orders/mine`, `api/orders/{orderCode}` (chỉ chủ đơn / Admin-Staff / đúng SĐT người nhận), `PUT api/orders/{orderCode}/cancel` | ✅ |
| FR-07 | **Quản trị hệ thống** — sản phẩm, ảnh, voucher, banner, đơn hàng, khách hàng, báo cáo | Area `/Admin`: Products (+ ảnh, biến thể), Coupons, Banners, Orders (+ xác nhận thanh toán), Users, Revenue (doanh thu, bán chạy, tồn thấp), Dashboard. Chi tiết ở §3 FR-09…FR-13 | ✅ |

---

## 3. Báo cáo ĐA CNPM — yêu cầu chức năng

| Mã | Tác nhân | Yêu cầu | Hiện thực | Trạng thái |
|---|---|---|---|:---:|
| FR-01 | Khách vãng lai | Duyệt sản phẩm: trang chủ, danh mục, mới, sale, pre-order, chi tiết | Trang chủ: slider banner (từ `api/banners`), Sale trong ngày, Hàng mới & Pre-order (tab lọc), series, thương hiệu. `/Products`, `/Products/Detail` | ✅ |
| FR-02 | Khách vãng lai | Tìm kiếm – lọc: từ khóa, danh mục, thương hiệu, series, grade, tỷ lệ, khoảng giá | Như ĐATN FR-03 | ✅ |
| FR-03 | Khách vãng lai | Giỏ hàng tạm trước khi đăng nhập | Giỏ lưu Session, **không bắt buộc đăng nhập** | ✅ |
| FR-04 | Khách vãng lai | Tài khoản: đăng ký, đăng nhập, đặt lại mật khẩu | Như ĐATN FR-01. Email đặt lại mật khẩu **mô phỏng** (ghi file `mail-outbox/`), token dùng 1 lần, hạn 60 phút | ✅ |
| FR-05 | Khách hàng | Hồ sơ – nhiều địa chỉ – địa chỉ mặc định | `/Account/Profile` tab Sổ địa chỉ: thêm/sửa/xóa, đặt mặc định (`Address.IsDefault`); Thanh toán chọn nhanh từ sổ | ✅ |
| FR-06 | Khách hàng | Đặt hàng: voucher, vận chuyển/thanh toán, xác nhận, tạo đơn | Như ĐATN FR-05. Voucher: `POST api/coupons/validate`, `GET api/coupons/available` | ✅ |
| FR-07 | Khách hàng | Theo dõi đơn: lịch sử, chi tiết, trạng thái, **hủy khi đủ điều kiện** | Như ĐATN FR-06; khách hủy được khi đơn còn `Pending` → hoàn kho (cả biến thể, món 2nd) | ✅ |
| FR-08 | Khách hàng | Wishlist, đánh giá sản phẩm **đã mua**, gửi yêu cầu hỗ trợ | `api/wishlist` (+ tim ở thẻ sản phẩm, tab Yêu thích). Đánh giá: `POST api/products/{id}/reviews` — bắt buộc đăng nhập, chỉ khi có đơn `Completed` chứa sản phẩm, 1 đánh giá/sản phẩm; `.../reviews/eligibility`. Hỗ trợ: `/Home/Contact` → `POST api/contact` | ✅ |
| FR-09 | Quản trị viên | Danh mục, thương hiệu, series, sản phẩm, **biến thể**, ảnh, thông số (xóa mềm) | `/Admin/Categories`, `/Admin/Brands`, `/Admin/Series`, `/Admin/Products` (modal: thông tin, thông số, ảnh — tải lên/xóa/đặt ảnh chính, biến thể Màu × Phiên bản). API `api/categories|brands|series|products` CRUD, `api/products/{id}/images`, `api/products/{id}/variants`. Sản phẩm xóa mềm (`IsDeleted` + global filter) | ✅ |
| FR-10 | Quản trị viên | Kho – nhà phân phối: theo dõi tồn, nhập/xuất/điều chỉnh, nhà phân phối | `/Admin/Inventory`: phiếu nhập (NCC, giá nhập), điều chỉnh theo kiểm kê (bắt buộc lý do), lịch sử `StockMovement` (lọc theo loại/sản phẩm). Xuất kho = bán hàng/hủy đơn tự trừ/hoàn. `/Admin/Suppliers` CRUD. API `api/inventory/movements|import|adjust`, `api/suppliers` | ✅ |
| FR-11 | Quản trị viên | Đơn hàng: chi tiết, xác nhận, đóng gói, giao, hủy, lịch sử trạng thái | `/Admin/Orders` (lọc, xuất CSV), chi tiết đơn: đổi trạng thái `Pending → Confirmed (xác nhận & đóng gói) → Delivering → Completed / Cancelled`, mỗi lần ghi `OrderStatusHistory` **kèm người thao tác**; xác nhận thanh toán `PUT api/orders/{code}/payment` | ✅ |
| FR-12 | Quản trị viên | Banner, **trang tĩnh, góc trưng bày**, voucher, liên hệ | `/Admin/Banners` (bật/tắt, thứ tự, ảnh, liên kết); **`/Admin/StaticPages`** — trang tĩnh do admin soạn (chính sách bảo mật, điều khoản, đổi trả, vận chuyển, hướng dẫn mua hàng; bật/tắt, thứ tự, hiện ở chân trang), khách xem ở `/Page/{slug}`, API `api/pages`; `/Admin/Coupons`; `/Admin/Contact` (New → Processing → Resolved); thêm: kiểm duyệt bài cộng đồng, hàng ký gửi, đánh giá. **Góc trưng bày**: chủ shop quyết định không làm (16/10/2026) | ✅ |
| FR-13 | Quản trị viên | Phân quyền nhân viên; thống kê doanh thu, đơn, tồn kho, bán chạy | `/Admin/Users` (chỉ Admin): đổi vai trò Admin/Staff/Customer, khóa tài khoản — **token cũ hết hiệu lực ngay** (security stamp). `/Admin/Revenue` (chỉ Admin): doanh thu theo tháng, đơn hoàn tất, **top bán chạy**, **tồn thấp** (≤ 5). Dashboard: số liệu nhanh + chuông thông báo | ✅ |

---

## 4. Báo cáo ĐA CNPM — yêu cầu phi chức năng

| Mã | Yêu cầu | Hiện thực | Trạng thái |
|---|---|---|:---:|
| NFR-01 | Bảo mật: Identity, phân quyền Admin/Staff/Customer, kiểm dữ liệu server, chống CSRF | Kiểm dữ liệu đầu vào ở cả API (DTO) và MVC (độ dài, SĐT, phương thức thanh toán, số lượng); chặn open redirect; kiểm chữ ký file ảnh; giới hạn tần suất form công khai; header bảo mật (rà soát 16/10/2026). Identity + JWT (khóa trong user-secrets/biến môi trường, API từ chối chạy nếu khóa yếu); security stamp trong token → khóa/đổi mật khẩu/đổi vai trò làm token cũ hết hiệu lực; cookie MVC hết hạn cùng token; `[ValidateAntiForgeryToken]` mọi POST; xem đơn chỉ chủ đơn (chống IDOR, có test); `UserId` của đơn lấy từ token; ảnh tải lên kiểm loại + dung lượng; nội dung người dùng không `Html.Raw` | ✅ |
| NFR-02 | Hiệu năng | Lọc/phân trang phía server, `AsNoTracking`, chỉ mục cho cột lọc, MemoryCache cho dữ liệu ít đổi, ảnh `loading="lazy"` | ✅ |
| NFR-03 | Responsive desktop/tablet/điện thoại | Rà 27 trang (khách + admin) ở 375/768/1280px bằng script đo: không tràn ngang; đã sửa 5 chỗ vỡ bố cục trên điện thoại (PR #30) | ✅ |
| NFR-04 | Toàn vẹn dữ liệu | Khóa ngoại, CHECK (`Rating 1–5`, giá ≥ 0…), index lọc duy nhất (1 ảnh chính/sản phẩm), `RowVersion` cho Product/Order/Coupon, transaction khi đặt/hủy đơn, nhập/điều chỉnh kho | ✅ |
| NFR-05 | Dễ bảo trì | Clean Architecture 8 project; Controller → Service → Repository/UnitOfWork; partial view làm component; quy tắc dùng chung ở `Application/Common` (phí ship, định dạng tiền, tỉnh/thành, ngưỡng tồn thấp…) | ✅ |
| NFR-06 | Dễ mở rộng | Gửi mail qua `IMailSender`, lưu ảnh qua `IFileStorage`, thanh toán tách trạng thái `PaymentStatus` — thay bản cài đặt (SMTP, cloud storage, cổng thanh toán) không đổi phần còn lại | ✅ |
| NFR-07 | Sao lưu & khôi phục | `scripts/backup-db.ps1` / `restore-db.ps1` (CSDL + ảnh tải lên, kiểm `VERIFYONLY`, khôi phục sang tên mới để thử) + lịch chạy hằng đêm — xem `docs/trien-khai.md` §7. Đã chạy thử khôi phục thật | ✅ |
| NFR-08 | Tiếng Việt Unicode | NVARCHAR, collation `Vietnamese_CI_AS`, JSON không escape dấu, lỗi Identity Việt hóa, định dạng tiền `1.234.567đ` (vi-VN), giờ hiển thị theo giờ Việt Nam | ✅ |

---

## 5. Ngoài phạm vi — hướng phát triển

Đề cương cho phép để sau; hệ thống đã chừa chỗ mở rộng (NFR-06):

- **Cổng thanh toán thật** (VNPay/MoMo IPN) — hiện mô phỏng, admin xác nhận thu tiền tay.
- **Gửi email thật qua SMTP** — hiện ghi file `mail-outbox/`; chỉ cần bản cài đặt `IMailSender` mới.
- **Góc trưng bày (showcase)** của CNPM FR-12 — chủ shop quyết định không làm (16/10/2026); bản thiết kế `showcase.html` còn trong lịch sử git nếu cần làm sau.
- **Đồng bộ đơn vị vận chuyển**, bảo hành/đổi trả, gợi ý sản phẩm.
- **Chạy nhiều máy chủ** (ảnh trên đĩa API, khóa Data Protection dùng chung cho cookie đăng nhập/giỏ hàng) — xem `docs/trien-khai.md` §8.

---

## 6. Tài liệu liên quan

| Tài liệu | Nội dung |
|---|---|
| `README.md` | Giới thiệu, kiến trúc, cách chạy dev, tài khoản demo, tính năng |
| `docs/trien-khai.md` | Triển khai IIS + SQL Server, cấu hình, sao lưu/khôi phục |
| `docs/so-do.md` | Sơ đồ use case, activity, sequence, ERD (Mermaid) |
| `docs/kiem-thu-thu-cong.md` | Kịch bản kiểm thử thủ công ↔ FR, kết quả |
| `../docs/ban-giao-ui-mvc.md` | Văn bản bàn giao: nhật ký PR, rủi ro R1–R27, bẫy đã gặp |
