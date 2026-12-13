# Kịch bản & biên bản kiểm thử thủ công — ichiE Shop

> Bổ sung cho 398 test tự động (`dotnet test`): các ca dưới đây kiểm **qua giao diện thật** (trình duyệt → Web MVC :5200
> → API Gateway :5100 → Identity :5111 / Catalog :5112 / Inventory :5113 / Core :5110 → SQL Server), đối chiếu kết quả
> bằng màn hình và truy vấn CSDL. Chạy cả cụm bằng Docker: `kien-truc-microservice.md` §8 (kết quả đo ở §8.1).
>
> **Môi trường**: Windows 11, .NET 10, SQL Server 2019 (`IchiEShopDb_Code`, dữ liệu seed), Chromium (khung trình duyệt
> của Claude desktop), kích thước 1024–1280px và giả lập 375/768px.
> **Tài khoản**: `admin / Admin@123` (Admin), `khach / Khach@123` (Customer) — xem README §7.
> **Quy ước kết quả**: ✅ Đạt · ❌ Không đạt (ghi lỗi + cách xử lý). Cột "Lần chạy" ghi ngày và đợt kiểm
> (**HQ** = vòng hồi quy cuối 15/10/2026 sau PR #31; **PR #n** = kiểm lúc làm PR đó).
> Mọi dữ liệu thử (đơn, ảnh, bài, món ký gửi…) đã được xóa sau khi kiểm, kho/lượt voucher trả về như cũ.

---

## 1. Kết quả tổng hợp

| Nhóm | Số ca | Đạt | Không đạt lúc chạy → đã sửa |
|---|:---:|:---:|:---:|
| Tài khoản & phân quyền | 8 | 8 | 0 |
| Duyệt, tìm kiếm, lọc | 6 | 6 | 0 |
| Giỏ hàng & thanh toán | 10 | 10 | 1 (TC-GH-07) |
| Đơn hàng của khách | 4 | 4 | 0 |
| Cộng đồng & liên hệ | 4 | 4 | 0 |
| Quản trị | 14 | 14 | 0 |
| Phi chức năng | 6 | 6 | 0 |
| **Tổng** | **52** | **52** | **1** |

Lỗi phát hiện trong vòng hồi quy cuối và đã sửa ngay: **TC-GH-07** — áp mã giảm giá ở trang Thanh toán làm tải lại trang,
mất phương thức vận chuyển và tỉnh/phường khách vừa chọn. Sửa: áp mã bằng AJAX, cập nhật giảm giá/tổng tại chỗ
(`Views/Checkout/Index.cshtml`), chạy lại → Đạt.

---

## 2. Tài khoản & phân quyền (ĐATN FR-01 · CNPM FR-04, FR-05, FR-13, NFR-01)

| Mã | Mục đích | Các bước | Kết quả mong đợi | Kết quả | Lần chạy |
|---|---|---|---|:---:|---|
| TC-TK-01 | Đăng nhập sai mật khẩu | `/Auth/Login`, nhập `khach` + mật khẩu sai | Thông báo "Sai tên đăng nhập hoặc mật khẩu.", không đăng nhập | ✅ | HQ |
| TC-TK-02 | Đăng nhập đúng | Nhập `khach / Khach@123` | Về trang chủ, menu có "Tài khoản"; bộ đếm sai mật khẩu về 0 | ✅ | HQ |
| TC-TK-03 | Khách không vào được Admin | Đang là `khach`, mở `/Admin/Orders` | Chuyển `/Admin/Login?denied=1` | ✅ | HQ |
| TC-TK-04 | Đăng ký tài khoản mới | Tab Đăng ký, nhập họ tên/email/mật khẩu | Tạo tài khoản role Customer, tự đăng nhập; mật khẩu yếu báo lỗi tiếng Việt | ✅ | PR #8 |
| TC-TK-05 | Quên / đặt lại mật khẩu | Tab Quên mật khẩu → mở thư trong `mail-outbox/` → đặt mật khẩu mới | Đăng nhập được bằng mật khẩu mới; dùng lại liên kết lần 2 bị từ chối | ✅ | PR #8 |
| TC-TK-06 | Sổ địa chỉ theo 34 tỉnh | Hồ sơ → Sổ địa chỉ → thêm địa chỉ Vĩnh Long / Phường Phước Hậu, đặt mặc định | Danh sách phường đổi theo tỉnh; ở Thanh toán tự điền đúng địa chỉ mặc định | ✅ | PR #20 |
| TC-TK-07 | Khóa tài khoản thu hồi phiên ngay | Admin khóa `khach` khi `khach` đang đăng nhập ở trình duyệt khác → `khach` mở trang Tài khoản | `khach` bị đưa về đăng nhập (`?expired=1`), đăng nhập lại bị từ chối | ✅ | PR #27 |
| TC-TK-08 | Staff không xem Doanh thu / Tài khoản | Đổi một tài khoản sang Staff, đăng nhập Admin | Menu không có Doanh thu/Tài khoản; gõ thẳng URL bị từ chối | ✅ | PR #27 |

## 3. Duyệt, tìm kiếm, lọc (ĐATN FR-02, FR-03 · CNPM FR-01, FR-02)

| Mã | Mục đích | Các bước | Kết quả mong đợi | Kết quả | Lần chạy |
|---|---|---|---|:---:|---|
| TC-SP-01 | Trang chủ | Mở `/` | Slider đọc banner đang bật, Sale trong ngày có đồng hồ, tab Hàng mới/Pre-order lọc đúng | ✅ | PR #18, #22 |
| TC-SP-02 | Lọc nhiều tiêu chí | `/Products` chọn thương hiệu + series + khoảng giá, sắp giá tăng | Kết quả và tổng số khớp truy vấn API; phân trang không trùng | ✅ | PR #9, #14 |
| TC-SP-03 | Tìm kiếm | Lớp phủ tìm kiếm, gõ "Nendoroid" | Gợi ý đúng sản phẩm, Enter ra trang kết quả | ✅ | PR #12 |
| TC-SP-04 | Chi tiết có biến thể | Mở sản phẩm có Màu × Phiên bản | Đổi lựa chọn → giá, tồn, ảnh đổi theo; hết hàng thì nút thêm giỏ khóa | ✅ | PR #25 |
| TC-SP-05 | Hàng cũ (Chợ 2nd) | Sản phẩm có món ký gửi đã định giá → chọn Tình trạng "Cũ" | Hiện giá 2nd, số lượng cố định 1 | ✅ | PR #25 |
| TC-SP-06 | Trang 404 | Mở `/khong-ton-tai` | Trang 404 theo thiết kế, có nút về trang chủ | ✅ | PR #18, HQ |

## 4. Giỏ hàng & thanh toán (ĐATN FR-04, FR-05 · CNPM FR-03, FR-06, NFR-04)

| Mã | Mục đích | Các bước | Kết quả mong đợi | Kết quả | Lần chạy |
|---|---|---|---|:---:|---|
| TC-GH-01 | Thêm giỏ số lượng 2 | Chi tiết SP #9, bấm + rồi "Thêm vào giỏ" | Giỏ có 1 dòng × 2, tạm tính 3.760.000đ; ngăn giỏ **không** tự mở | ✅ | HQ |
| TC-GH-02 | Giỏ trước khi đăng nhập | Đăng xuất, thêm hàng | Giỏ giữ được, không bắt đăng nhập | ✅ | PR #16 |
| TC-GH-03 | Sửa/xóa trong giỏ | `/Cart`: +1, −1, xóa, xóa tất cả | Tổng cập nhật ngay; mất mạng thì báo lỗi, không im lặng | ✅ | PR #18 |
| TC-GH-04 | Chọn phường theo tỉnh | Thanh toán: chọn TP. Hồ Chí Minh | Ô Phường/Xã nạp đúng danh sách của tỉnh (168 phường/xã) | ✅ | HQ |
| TC-GH-05 | Hỏa tốc luôn tính phí | Đơn 3.760.000đ, chọn Hỏa tốc | Phí 55.000đ (không miễn phí dù ≥ 500k) | ✅ | HQ |
| TC-GH-06 | Tiêu chuẩn miễn phí ≥ 500k | Đơn 1.850.000đ, Tiêu chuẩn | Phí "Miễn phí"; đơn lưu `ShippingFee = 0` | ✅ | HQ |
| TC-GH-07 | Áp mã ở Thanh toán giữ nguyên lựa chọn | Đã chọn Hỏa tốc + tỉnh/phường, nhập `GUNDAM15` → Áp dụng | Giảm 15% = 564.000đ, tổng 3.251.000đ; **vẫn giữ** Hỏa tốc và tỉnh/phường | ❌ → ✅ | HQ (lần 1 lỗi: trang tải lại mất lựa chọn — đã sửa, chạy lại đạt) |
| TC-GH-08 | Mã không tồn tại | Nhập `KHONGCO` → Áp dụng | Báo đỏ "Mã giảm giá không tồn tại.", bỏ giảm giá, tổng trở về | ✅ | HQ |
| TC-GH-09 | Đặt hàng thành công | Bấm "Đặt hàng ngay" | Trang thành công, tổng 3.251.000đ; CSDL: đơn `Pending/Unpaid`, kho SP #9 28 → 26, đã bán +2, `GUNDAM15` +1 lượt, lịch sử "Khách hàng" | ✅ | HQ |
| TC-GH-10 | Hết hàng giữa chừng | Đặt số lượng lớn hơn tồn | Báo "không đủ tồn kho", không tạo đơn, kho không đổi | ✅ | PR #25 (+ test tự động) |

## 5. Đơn hàng của khách (ĐATN FR-06 · CNPM FR-07)

| Mã | Mục đích | Các bước | Kết quả mong đợi | Kết quả | Lần chạy |
|---|---|---|---|:---:|---|
| TC-DH-01 | Xem chi tiết đơn | `/Account/OrderDetail?code=…` | Đủ dòng hàng, phí, giảm giá, dòng thời gian (giờ Việt Nam) | ✅ | HQ |
| TC-DH-02 | Khách hủy đơn | Nút "Hủy đơn hàng" → xác nhận | Đơn `Cancelled`; kho SP #9 về 28, đã bán về 0; `GUNDAM15` trả lượt; lịch sử "Khách hàng" | ✅ | HQ |
| TC-DH-03 | Không xem được đơn người khác | Đăng nhập tài khoản khác, mở mã đơn của `khach` | 404 "Không tìm thấy đơn" | ✅ | PR #7 (+ test tích hợp) |
| TC-DH-04 | Hết nút hủy khi đã xác nhận | Đơn đã `Confirmed` | Không còn nút hủy; gọi API hủy bị từ chối | ✅ | PR #6 |

## 6. Cộng đồng & liên hệ (CNPM FR-08, FR-12)

| Mã | Mục đích | Các bước | Kết quả mong đợi | Kết quả | Lần chạy |
|---|---|---|---|:---:|---|
| TC-CD-01 | Ký gửi kèm ảnh | `/Home/Contact` tab Ký gửi, chọn 2 ảnh PNG, gửi | Món `PendingPricing` + 2 ảnh trong `uploads/consignments/{id}`; admin thấy lưới ảnh | ✅ | PR #29 |
| TC-CD-02 | Gửi bài viết kèm ảnh | Tab Gửi bài viết, 1 ảnh | Bài `Pending`, ảnh đầu làm ảnh bìa, admin xem được | ✅ | PR #29 |
| TC-CD-03 | Chặn ảnh sai | Chọn file > 5MB hoặc 7 ảnh | Trình duyệt báo ngay; gửi thẳng API cũng bị 400, không lưu gì | ✅ | PR #29 (+ test) |
| TC-CD-04 | Gửi liên hệ | Tab Liên hệ chung | Sinh mã `LH-xxxxxx`, admin thấy ở Hộp thư | ✅ | PR #2 |

## 7. Quản trị (ĐATN FR-07 · CNPM FR-09…FR-13)

| Mã | Mục đích | Các bước | Kết quả mong đợi | Kết quả | Lần chạy |
|---|---|---|---|:---:|---|
| TC-QT-01 | Xử lý đơn đủ vòng | Admin mở đơn #2 → Confirmed → Delivering → Completed | Mỗi bước có dòng lịch sử ghi "Admin ichiE (Admin)" + ghi chú | ✅ | HQ |
| TC-QT-02 | Xác nhận thanh toán | Đơn đã giao, bấm "Xác nhận đã nhận …" | `PaymentStatus = Paid`, lịch sử "Đã xác nhận thanh toán" | ✅ | HQ |
| TC-QT-03 | Ảnh sản phẩm | Tải ảnh, đặt ảnh chính, xóa ảnh chính | Ảnh còn lại tự lên làm chính; đổi ảnh chính sang ảnh Id nhỏ hơn không lỗi 500 | ✅ | PR #11, #18 |
| TC-QT-04 | Biến thể | Thêm biến thể Màu × Phiên bản, giá riêng, tồn riêng | Tồn sản phẩm = tổng biến thể; trùng nhãn bị chặn | ✅ | PR #25 |
| TC-QT-05 | Thương hiệu / Series | Thêm, sửa, xóa; xóa thương hiệu còn sản phẩm | Xóa bị chặn kèm thông báo | ✅ | PR #26 |
| TC-QT-06 | Nhập kho | Phiếu nhập 5 chiếc, chọn NCC, giá nhập | Tồn +5, lịch sử ghi trước/sau, người nhập | ✅ | PR #28 |
| TC-QT-07 | Điều chỉnh kiểm kê | Đặt tồn thực tế 7, bỏ trống lý do | Bắt buộc lý do; có lý do thì ghi chênh lệch âm | ✅ | PR #28 |
| TC-QT-08 | Banner | Thêm banner tải ảnh, tắt một banner | Trang chủ chỉ hiện banner đang bật, đúng thứ tự | ✅ | PR #22 |
| TC-QT-09 | Voucher | Thêm mã %, mã > 100% | Mã > 100% bị chặn; mã đã có đơn không xóa được | ✅ | PR #2 (+ `CouponServiceTests`) |
| TC-QT-10 | Kiểm duyệt đánh giá | Ẩn một đánh giá 1 sao | Biến mất ở trang sản phẩm; điểm trung bình tính lại | ✅ | PR #27 |
| TC-QT-11 | Định giá ký gửi | Món có ảnh → định giá, gắn sản phẩm gốc | Món `Selling`, hiện ở mục "Hàng cũ" của sản phẩm gốc | ✅ | PR #25, #29 |
| TC-QT-12 | Doanh thu | `/Admin/Revenue` | Doanh thu tháng, top bán chạy, danh sách tồn ≤ 5 | ✅ | PR #24 |
| TC-QT-13 | Đổi vai trò | Đổi `khach` sang Staff khi đang đăng nhập | Token cũ hết hiệu lực, đăng nhập lại mới có quyền mới | ✅ | PR #27 |
| TC-QT-14 | Xuất CSV | Xuất đơn hàng | File UTF-8 mở được bằng Excel, giờ theo giờ Việt Nam | ✅ | PR #29 |
| TC-QT-15 | Bình luận sản phẩm | Khách đăng nhập hỏi ở tab Bình luận; admin trả lời rồi ẩn ở `/Admin/Comments` | Câu hỏi hiện ngay, trả lời mang tên ichiE Shop; ẩn thì cả cuộc trò chuyện biến mất ở trang sản phẩm; chuông báo giảm 1 | ✅ | §4.58 |
| TC-QT-16 | Email báo trả lời bình luận | Khách hỏi ở tab Bình luận; admin trả lời ở `/Admin/Comments`; khách mở thư, bấm "Xem và trả lời shop" | Admin thấy "Khách sẽ nhận được email báo."; khách nhận đúng một thư có câu hỏi, câu trả lời và ảnh sản phẩm; nút trong thư mở đúng cuộc trò chuyện | ✅ | §4.59 |

## 8. Phi chức năng (CNPM NFR-01…08)

| Mã | Mục đích | Các bước | Kết quả mong đợi | Kết quả | Lần chạy |
|---|---|---|---|:---:|---|
| TC-NF-01 | Responsive | Script đo 27 trang ở 375/768/1280px: tràn ngang, phần tử bị cắt mép, vùng cuộn ngoài ý muốn; xem ảnh chụp | Không tràn; 5 chỗ vỡ bố cục trên điện thoại đã sửa | ✅ | PR #30 |
| TC-NF-02 | Sao lưu & khôi phục | `backup-db.ps1` → `restore-db.ps1 -Database IchiEShopDb_RestoreTest` | Số sản phẩm/đơn/tài khoản khớp gốc; ảnh khôi phục từ `.zip` | ✅ | PR #31 |
| TC-NF-03 | Tiếng Việt | Tên/địa chỉ có dấu qua đặt hàng → CSDL → CSV | Không lỗi dấu ở mọi khâu; tiền dạng `1.234.567đ` | ✅ | HQ |
| TC-NF-04 | CSRF | Gọi `POST /Cart/Add` không kèm token chống giả mạo | 400, giỏ không đổi | ✅ | HQ |
| TC-NF-05 | Khóa JWT | Xóa `Jwt:Key` khỏi user-secrets, chạy API | API từ chối khởi động, báo rõ lỗi | ✅ | PR #7 (+ test tự động) |
| TC-NF-06 | XSS nội dung cộng đồng | Gửi bài có `<script>`, admin duyệt, mở trang bài công khai | Hiện nguyên văn dạng chữ ở trang admin **và** trang công khai (chỉ bài nguồn Team mới render HTML) | ✅ | PR #2 (rà lại code HQ) |

---

## 9. Vòng rà soát toàn dự án (16/10/2026)

Rà bằng: quét phân quyền từng endpoint API, CSRF của 61 action POST, `Html.Raw`/`innerHTML`, bò link tự động 149 trang + 157 tài nguyên (khách + admin), lỗi JS từng trang trong tab sạch, log Serilog, gọi thẳng API bằng dữ liệu xấu. Các ca dưới đây **lần chạy đầu không đạt** (lỗi thật), đã sửa trên nhánh `fix/audit-2026-10-16` và chạy lại đạt.

| Mã | Mục đích | Các bước | Kết quả mong đợi | Lần đầu | Sau sửa |
|---|---|---|---|:---:|:---:|
| TC-AU-01 | Chuyển hướng sau đăng nhập an toàn | Mở `/Auth/Login?returnUrl=https://example.com/phish`, đăng nhập | Về `/` của shop, không sang trang ngoài | ❌ sang trang ngoài | ✅ |
| TC-AU-02 | Đơn hàng: phương thức thanh toán lạ | `POST api/orders` với `paymentMethod: "XYZ"`, SĐT `"1"` | 400, không tạo đơn | ❌ tạo đơn (201) | ✅ |
| TC-AU-03 | Chuỗi quá dài ở form công khai | Gửi tiêu đề/tên/email 600 ký tự vào `blog/submit`, `consignment/submit`, `contact`, `auth/register` | 400 + thông báo "không quá … ký tự" | ❌ 500 | ✅ |
| TC-AU-04 | Giỏ hàng số lượng cực lớn | Thêm 2.147.483.647 rồi thêm 5 | Dòng giỏ dừng ở 99 | ❌ −2.147.483.644 chiếc, tạm tính âm | ✅ 99 |
| TC-AU-05 | Hai người mua món cuối cùng | 6 đơn song song cho sản phẩm tồn 1 | 1 đơn thành công, còn lại 400/409, không 500 | ❌ có thể 500 | ✅ (test tích hợp) |
| TC-AU-06 | Ảnh giả | Tải file HTML khai `image/png` | 400 "File không phải ảnh…", không lưu | ❌ lưu được | ✅ |
| TC-AU-07 | Thẻ Chợ 2nd / thẻ gợi ý ở Giỏ | Bấm vùng trống của thẻ | Mở trang sản phẩm | ❌ `/detail.html` (404 trắng) | ✅ |
| TC-AU-08 | Ảnh thẻ Chợ 2nd | Món ký gửi có ảnh khách gửi | Thẻ hiện ảnh thật | ❌ luôn ảnh trống | ✅ |
| TC-AU-09 | Chatbot — link | Bấm biểu tượng Liên hệ / Pre-order | `/Home/Contact`, `/Products?status=PreOrder` | ❌ `contact.html`, `products.html` (404) | ✅ |
| TC-AU-10 | Chatbot — tra đơn | Khách vãng lai nhập mã + SĐT đúng / sai | Đúng: trạng thái thật; sai: "Không tìm thấy" | ❌ luôn "Đơn demo đang đóng gói" | ✅ |
| TC-AU-11 | Chatbot — nhắn tin | Nhập email + tin nhắn | Tạo yêu cầu liên hệ `LH-…`, admin thấy | ❌ "Đây là chat demo", không lưu | ✅ |
| TC-AU-11b | Khung chat — hai hướng (13/12/2026, thay TC-AU-09 và TC-AU-11) | Mở khung chat: bấm Zalo, Messenger; hỏi AI "Gundam dưới 500k"; bấm một món gợi ý rồi mở lại khung | Zalo / Messenger mở tab mới đúng địa chỉ shop; AI trả lời kèm thẻ sản phẩm giá thật, đếm "Còn 9/10 câu hôm nay"; mở lại vẫn còn cuộc trò chuyện | — | ✅ máy chủ Claude giả |
| TC-AU-11c | Khung chat — hết lượt, lỗi, chưa có khóa | Hỏi đủ 10 câu; làm AI lỗi 529; tắt mạng; để trống khóa API | Hết lượt: ô nhập khóa lại, hiện Zalo / Messenger; lỗi: không trừ lượt, câu hỏi còn trong ô; chưa có khóa: ẩn phần AI | — | ✅ máy chủ Claude giả |
| TC-AU-11e | Khung chat — Cloudflare Workers AI | Đặt mô hình `@cf/…`, hỏi giá, phí giao, xin giảm giá; làm mô hình đầu lỗi; hết phần miễn phí trong ngày; bỏ trống Account ID | Không hỏi tuổi; trả lời đúng món và giá; mô hình lỗi thì thử cái sau; hết phần miễn phí thì mời nhắn shop và không trừ lượt; thiếu Account ID thì ẩn phần AI | — | ✅ máy chủ giả; hỏi thật 8 câu từ máy chủ Azure ✅ |
| TC-AU-11d | Khung chat — Gemini miễn phí, xác nhận tuổi | Mở Hỏi AI lần đầu; chọn chưa đủ 18; mở tab mới chọn đủ 18 rồi hỏi; làm mô hình đầu hết lượt, rồi cả hai hết lượt; gõ kèm số điện thoại | Chưa xác nhận thì ô nhập bị khóa; chưa đủ 18 thì hiện Zalo / Messenger; đủ 18 thì hỏi được; hết lượt thì đổi mô hình, hết cả hai thì mời nhắn shop và không trừ lượt; số điện thoại gửi đi thành "[đã ẩn]" | — | ✅ máy chủ Gemini giả; hỏi đáp thật 18 câu ✅ |
| TC-AU-12 | Đăng ký nhận tin (footer) | Nhập email, Gửi | Lưu vào hộp thư hỗ trợ, báo thành công | ❌ báo thành công nhưng không lưu | ✅ |
| TC-AU-13 | Form Liên hệ lỗi | Gửi SĐT sai | Chỉ hiện lỗi đỏ | ❌ kèm toast "Đã gửi thông tin thành công" | ✅ |
| TC-AU-14 | Giới hạn tần suất | Gửi 9 lần/phút vào tra đơn / form công khai | Lần 9: 429 + "Bạn thao tác quá nhanh…" | ❌ không giới hạn | ✅ |
| TC-AU-15 | Header bảo mật | Xem header phản hồi | `X-Content-Type-Options: nosniff`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy` | ❌ không có | ✅ |
| TC-AU-16 | "Ghi nhớ tôi" | Bỏ chọn khi đăng nhập | Phiên hết khi đóng trình duyệt | ❌ ô không có tác dụng | ✅ |

### Trang tĩnh (CNPM FR-12, PR #35 — 16/10/2026)

| Mã | Mục đích | Các bước | Kết quả mong đợi | Kết quả |
|---|---|---|---|:---:|
| TC-TT-01 | 5 trang mẫu tự tạo | Khởi động API trên DB đã có dữ liệu | 5 trang chính sách/hướng dẫn, hiện ở cột "Chính sách" chân trang | ✅ |
| TC-TT-02 | Xem trang | Mở `/Page/chinh-sach-doi-tra` | Tiêu đề, tóm tắt, 3 mục có mục lục, "Trang khác"; không tràn ở 375px | ✅ |
| TC-TT-03 | Chống chèn mã | Admin thêm dòng `<script>alert("xss")</script> **đậm**` | Hiện dạng chữ, chỉ phần `**đậm**` in đậm; ghi "Admin ichiE (Admin)" ở cột cập nhật | ✅ |
| TC-TT-04 | Ẩn trang | Bỏ chọn "Khách xem được" | Trang trả 404, link chân trang biến mất ngay (không chờ cache); bật lại thì hiện lại | ✅ |
| TC-TT-05 | Trang không tồn tại | Mở `/Page/khong-co-trang-nay` | Trang 404 của thiết kế | ✅ |
| TC-TT-06 | Phân quyền | Gọi `POST api/pages` không token / bằng tài khoản khách | 401 / 403 (test tích hợp) | ✅ |

### Chạy sau Cloudflare (PR #36 — 16/10/2026, giả lập trên máy dev)

| Mã | Mục đích | Các bước | Kết quả mong đợi | Kết quả |
|---|---|---|---|:---:|
| TC-CF-01 | Giới hạn tính theo từng khách | MVC chạy `--ReverseProxy:Mode=Cloudflare`; từ localhost (như Tunnel) gửi 9 lần tra đơn với `CF-Connecting-IP: 203.0.113.10`, rồi 1 lần với `203.0.113.20` | Khách A: 8 × 200 rồi 429; khách B: 200 | ✅ |
| TC-CF-02 | Nhận HTTPS từ Cloudflare | Gửi kèm `X-Forwarded-Proto: https` | Cookie có cờ `Secure` | ✅ |
| TC-CF-03 | Không lách được bằng header giả | Chế độ thường, 9 lần mỗi lần tự đổi `CF-Connecting-IP` | Vẫn bị 429 ở lần 9 | ✅ |
| TC-CF-04 | Dải IP tin cậy | `ReverseProxyTests` (Cloudflare, localhost: tin; 8.8.8.8, mạng LAN: không) + đối chiếu 22 dải với cloudflare.com/ips | Khớp | ✅ |

### Giỏ hàng lưu cookie (R28, PR #37 — 19/10/2026)

| Mã | Mục đích | Các bước | Kết quả mong đợi | Kết quả |
|---|---|---|---|:---:|
| TC-GC-01 | Giỏ còn sau khi khởi động lại server | Thêm 2 × SP #9, áp `GUNDAM15` → tắt hẳn MVC → bật lại → mở `/Cart` | Vẫn 2 × SP #9 (3.760.000đ) và mã GUNDAM15 | ✅ |
| TC-GC-02 | JavaScript không đọc được giỏ | `document.cookie` trên trang | Không có `ichie_cart` (HttpOnly) | ✅ |
| TC-GC-03 | Cookie bị sửa | Gửi `ichie_cart=CfDJ8-gia-mao-123` | Trang 200, giỏ trống, server xóa cookie hỏng | ✅ |
| TC-GC-04 | Dữ liệu cookie xấu | `CartCookieFormatTests`: số lượng âm/khổng lồ, món 2nd nhiều chiếc, dòng trùng, > 50 dòng | Kẹp 1–99, 2nd = 1, bỏ dòng sai, tối đa 50 dòng | ✅ |

## 10. Kiểm thử tự động (tham chiếu)

```bash
cd ichiE_Shop_API
dotnet test IchiEShop.slnx
```

Kết quả 19/10/2026: **320/320 đạt** (≈ 16 giây; 15/10: 272/272). Integration test cần SQL Server ở `localhost`.
Danh sách nhóm test tiêu biểu: README §10.
