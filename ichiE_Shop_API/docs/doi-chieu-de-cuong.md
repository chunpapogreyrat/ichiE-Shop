# Bảng Đối Chiếu Chức Năng Hiện Thực ↔ Yêu Cầu Đề Cương

> **Đồ án tốt nghiệp**: Website Thương mại Điện tử Mô hình & Đồ chơi Sở thích (ichiE Shop)  
> **Nền tảng công nghệ**: ASP.NET Core (.NET 10), Clean Architecture, EF Core 10, SQL Server, ASP.NET Core Identity + JWT, ASP.NET Core MVC (Razor Views), Serilog, xUnit.  
> **Ngày cập nhật**: 19/09/2026
>
> *Ghi chú: Cột "Hiện thực" ghi ĐÚNG route thật trong mã nguồn (đã kiểm chứng). API prefix `http://localhost:5100`, MVC `http://localhost:5200`.*

---

## 1. Phân hệ Khách vãng lai & Khách hàng (Public & Customer)

| # | Yêu cầu chức năng | Actor | Hiện thực (API endpoint / Màn hình MVC) | Trạng thái | Ghi chú kỹ thuật |
|---|---|---|---|:---:|---|
| 1 | **Trang chủ cửa hàng**<br>- Banner<br>- Sản phẩm nổi bật / mới về<br>- Blog nổi bật | Khách vãng lai / Khách hàng | **MVC**: `GET /`<br>**API**: `GET /api/products` (lấy SP mới)<br>`GET /api/categories`<br>`GET /api/blog` | ✅ Hoàn thành | MemoryCache cho danh mục; truy vấn EF Core `AsNoTracking`. |
| 2 | **Xem & lọc danh mục sản phẩm**<br>- Danh sách sản phẩm<br>- Lọc theo danh mục<br>- Tìm kiếm từ khóa (tên/SKU)<br>- Sắp xếp (giá tăng/giảm, mới nhất)<br>- Phân trang | Khách vãng lai / Khách hàng | **MVC**: `GET /Products`<br>**API**: `GET /api/products`<br>Params: `page`, `pageSize`, `categoryId`, `search`, `sort` (`price_asc`/`price_desc`/`newest`) | ✅ Hoàn thành | Trả `PagedResult<ProductDto>`; Collation `Vietnamese_CI_AS`. |
| 3 | **Xem chi tiết sản phẩm**<br>- Thông tin, tồn kho<br>- Gallery ảnh<br>- Thông số kỹ thuật<br>- Mô tả<br>- Đánh giá & điểm sao | Khách vãng lai / Khách hàng | **MVC**: `GET /Products/Detail?id={id}`<br>**API**: `GET /api/products/{id}` | ✅ Hoàn thành | Trả `ProductDetailDto`, nạp kèm `Images`. 404 nếu không có. |
| 4 | **Đánh giá & Nhận xét sản phẩm**<br>- Xem danh sách đánh giá<br>- Gửi đánh giá (sao 1-5 + nội dung) | Khách vãng lai / Khách hàng | **MVC**: Form tại `Products/Detail`<br>**API**: `GET /api/products/{id}/reviews`<br>`POST /api/products/{id}/reviews` | ✅ Hoàn thành | Check Constraint `CK_Reviews_Rating` (1≤Rating≤5); trạng thái mặc định `Approved`. |
| 5 | **Giỏ hàng trực tuyến**<br>- Thêm / sửa số lượng / xóa món | Khách vãng lai / Khách hàng | **MVC**: `GET /Cart`, `POST /Cart/Add`, `POST /Cart/Update`, `POST /Cart/Remove` | ✅ Hoàn thành | Giỏ hàng lưu qua Session; không bắt buộc đăng nhập. |
| 6 | **Đặt hàng & Thanh toán (Checkout)**<br>- Thông tin người nhận<br>- Snapshot giá lúc mua<br>- Phí ship (≥500k miễn phí, ngược lại 30k)<br>- Trừ kho tự động | Khách vãng lai / Khách hàng | **MVC**: `GET /Checkout`, `POST /Checkout/Place`<br>**API**: `POST /api/orders` | ✅ Hoàn thành | Bọc Transaction DB; tính tiền server-side; snapshot giá/tên/SKU; trừ kho + tăng SoldCount. |
| 7 | **Áp dụng Mã giảm giá (Coupon)**<br>- Nhập mã khi đặt<br>- Kiểm hạn/lượt/đơn tối thiểu<br>- Tính chiết khấu (% hoặc tiền) | Khách vãng lai / Khách hàng | **MVC**: Form áp mã tại Checkout<br>**API**: `POST /api/coupons/validate` | ✅ Hoàn thành | Trả `CouponValidationResult` (mức giảm, hợp lệ, thông báo). |
| 8 | **Tra cứu đơn hàng công khai**<br>- Tra trạng thái đơn qua mã (`OrderCode`) không cần đăng nhập | Khách vãng lai | **API**: `GET /api/orders/{orderCode}` (công khai) | ✅ Hoàn thành | Trả `OrderDto` kèm Items + lịch sử trạng thái. |
| 9 | **Cộng đồng — Chợ đồ 2nd (Ký gửi)**<br>- Xem hàng ký gửi đã duyệt<br>- Gửi yêu cầu ký gửi | Khách vãng lai / Khách hàng | **MVC**: `GET /Community` (khu 2nd)<br>**API**: `GET /api/consignment` (Selling)<br>`POST /api/consignment/submit` | ✅ Hoàn thành | Yêu cầu mới mặc định `PendingPricing` chờ admin định giá. |
| 10 | **Cộng đồng — Blog bài viết**<br>- Xem danh mục & danh sách bài<br>- Đọc chi tiết<br>- Gửi bài đóng góp | Khách vãng lai / Khách hàng | **MVC**: `GET /Community`, `GET /Community/Post/{slug}`<br>**API**: `GET /api/blog/categories`, `GET /api/blog`, `GET /api/blog/{slug}`, `POST /api/blog/submit` | ✅ Hoàn thành | Bài gửi tự gán nguồn `Community` + trạng thái `Pending` chờ kiểm duyệt. |
| 11 | **Liên hệ & Phản hồi**<br>- Gửi biểu mẫu tư vấn/hỗ trợ | Khách vãng lai / Khách hàng | **MVC**: `GET /Home/Contact`, `POST /Home/Contact`<br>**API**: `POST /api/contact` | ✅ Hoàn thành | Lưu `ContactRequests` trạng thái `New` + sinh mã `LH-xxxxxx`. |

---

## 2. Phân hệ Tài khoản Người dùng (Customer Authentication)

| # | Yêu cầu chức năng | Actor | Hiện thực (API endpoint / Màn hình MVC) | Trạng thái | Ghi chú kỹ thuật |
|---|---|---|---|:---:|---|
| 12 | **Đăng ký tài khoản**<br>- Tạo tài khoản mới | Khách vãng lai | **MVC**: `GET/POST /Auth/Register`<br>**API**: `POST /api/auth/register` | ✅ Hoàn thành | ASP.NET Core Identity `UserManager`, băm mật khẩu, gán vai trò mặc định `Customer`. |
| 13 | **Đăng nhập & Quản lý phiên**<br>- Đăng nhập, cấp JWT | Khách hàng | **MVC**: `GET/POST /Auth/Login`, `POST /Auth/Logout`<br>**API**: `POST /api/auth/login` | ✅ Hoàn thành | API trả JWT có hạn + Roles; WebMvc lưu Cookie Authentication đồng bộ (claim `access_token`). |
| 14 | **Hồ sơ cá nhân**<br>- Xem thông tin tài khoản | Khách hàng | **MVC**: `GET /Account/Profile`<br>**API**: `GET /api/auth/me` `[Authorize]` | ✅ Hoàn thành | Đọc từ `ClaimsPrincipal`. |
| 15 | **Lịch sử đơn hàng cá nhân**<br>- Xem đơn của chính mình + chi tiết | Khách hàng | **MVC**: `GET /Account/MyOrders`, `GET /Account/OrderDetail?code={code}`<br>**API**: `GET /api/orders/mine` `[Authorize]` | ✅ Hoàn thành | **Object-level Authorization**: chỉ trả đơn có `UserId` khớp token (chống IDOR). |

---

## 3. Phân hệ Quản trị Hệ thống (Admin & Staff Management)

*Toàn bộ Area Admin yêu cầu `[Authorize(Roles="Admin,Staff")]`; mọi form POST có Anti-Forgery Token.*

| # | Yêu cầu chức năng | Actor | Hiện thực (API endpoint / Màn hình MVC) | Trạng thái | Ghi chú kỹ thuật |
|---|---|---|---|:---:|---|
| 16 | **Bảng điều khiển tổng quan (Dashboard)**<br>- Số sản phẩm, đơn hàng<br>- Blog chờ duyệt<br>- Hàng 2nd chờ định giá<br>- Liên hệ mới | Admin / Staff | **MVC**: `GET /Admin/Dashboard`<br>*(Không có API riêng — tổng hợp `TotalItems` từ `GET /api/products`, `GET /api/orders`, `GET /api/blog/admin?status=Pending`, `GET /api/consignment/admin?status=PendingPricing`, `GET /api/contact/admin?status=New`)* | ✅ Hoàn thành | 5 thẻ số liệu realtime lấy trực tiếp từ API qua `ApiClient`. |
| 17 | **Quản lý Sản phẩm (CRUD)**<br>- Danh sách phân trang, tìm kiếm<br>- Thêm / sửa / cập nhật kho, giá<br>- Xóa mềm (Soft Delete) | Admin / Staff | **MVC**: `/Admin/Products`, `/Admin/Products/Create`, `/Admin/Products/Edit/{id}`, `POST /Admin/Products/Delete/{id}`<br>**API**: `GET/POST/PUT/DELETE /api/products` | ✅ Hoàn thành | `IsDeleted` (Soft Delete) + Global Query Filter; kiểm trùng Slug/SKU. |
| 18 | **Quản lý Đơn hàng toàn diện**<br>- Danh sách + lọc trạng thái<br>- Chi tiết đơn<br>- Đổi trạng thái (`Pending`→`Confirmed`→`Delivering`→`Completed`/`Cancelled`)<br>- Ghi vết lịch sử | Admin / Staff | **MVC**: `GET /Admin/Orders`, `GET /Admin/Orders/Detail?code={code}`, `POST /Admin/Orders/UpdateStatus`<br>**API**: `GET /api/orders`, `PUT /api/orders/{orderCode}/status` | ✅ Hoàn thành | Mỗi lần đổi trạng thái sinh bản ghi `OrderStatusHistory`. |
| 19 | **Quản lý & Duyệt Blog cộng đồng**<br>- Lọc theo nguồn/trạng thái<br>- Xem nội dung<br>- Duyệt (`Published`) / từ chối (`Rejected`) | Admin / Staff | **MVC**: `GET /Admin/Blog`, `GET /Admin/Blog/Detail/{id}`, `POST /Admin/Blog/UpdateStatus`<br>**API**: `GET /api/blog/admin`, `GET /api/blog/admin/{id}`, `PUT /api/blog/{id}/status` | ✅ Hoàn thành | Bài duyệt mới xuất hiện public; nội dung render dạng text (chống XSS). |
| 20 | **Định giá & Duyệt hàng ký gửi 2nd**<br>- Xem yêu cầu ký gửi<br>- **Định giá & duyệt bán**<br>- Từ chối / đánh dấu đã bán | Admin / Staff | **MVC**: `GET /Admin/Consignment`, `GET /Admin/Consignment/Detail/{id}`, `POST /Admin/Consignment/SetPricing`, `POST /Admin/Consignment/UpdateStatus`<br>**API**: `GET /api/consignment/admin`, `GET /api/consignment/admin/{id}`, `PUT /api/consignment/{id}/pricing`, `PUT /api/consignment/{id}/status` | ✅ Hoàn thành | Chặn chuyển `Selling` khi chưa có `UsedPrice`. |
| 21 | **Xử lý Yêu cầu Liên hệ**<br>- Lọc theo trạng thái<br>- Xem nội dung<br>- Cập nhật tiến độ (`New`→`Processing`→`Resolved`) | Admin / Staff | **MVC**: `GET /Admin/Contact`, `GET /Admin/Contact/Detail/{id}`, `POST /Admin/Contact/UpdateStatus`<br>**API**: `GET /api/contact/admin`, `GET /api/contact/admin/{id}`, `PUT /api/contact/{id}/status` | ✅ Hoàn thành | Tự set `ResolvedAt` khi `Resolved`, xóa khi rời trạng thái đó. |
| 22 | **Quản lý Mã giảm giá (Coupon CRUD)**<br>- Danh sách<br>- Thêm (% hoặc tiền, đơn tối thiểu, giới hạn lượt, hạn dùng)<br>- Sửa / xóa | Admin / Staff | **MVC**: `/Admin/Coupons`, `/Admin/Coupons/Create`, `/Admin/Coupons/Edit/{id}`, `POST /Admin/Coupons/Delete/{id}`<br>**API**: `GET/POST/PUT/DELETE /api/coupons`, `GET /api/coupons/{id}` | ✅ Hoàn thành | Chặn xóa coupon đã phát sinh đơn (ràng buộc FK); validate `Percent`≤100, kiểm trùng Code. |

---

## 4. Yêu cầu Phi chức năng & Tiêu chuẩn Kỹ thuật

| # | Hạng mục tiêu chuẩn | Hiện thực kỹ thuật | Trạng thái |
|---|---|---|:---:|
| 23 | **Kiến trúc Clean Architecture** | 8 project độc lập: Entity, Application, Infrastructure, Caching, Services, WebApi, WebMvc, Test. Phụ thuộc 1 chiều; WebMvc chỉ gọi API qua `ApiClient` (không ref DbContext/Service). | ✅ Hoàn thành |
| 24 | **Bảo mật xác thực & phân quyền** | JWT HMAC-SHA256 (API) + Cookie Auth (MVC); Role `Admin`/`Staff`/`Customer`; Object-level (đơn của chính user); Account Lockout. | ✅ Hoàn thành |
| 25 | **Toàn vẹn dữ liệu & Concurrency** | Check Constraints; Optimistic Concurrency `RowVersion` trên `Product`/`Order`/`Coupon`; computed column `LineTotal`. | ✅ Hoàn thành |
| 26 | **Xử lý lỗi tập trung & Chuẩn hóa API** | `GlobalExceptionMiddleware` + `ApiResponseWrapperFilter` bọc envelope `{ success, data, message, errors }`. | ✅ Hoàn thành |
| 27 | **Bộ nhớ đệm (Caching)** | MemoryCache cho dữ liệu ít đổi (Product theo id, danh mục). | ✅ Hoàn thành |
| 28 | **Ghi log (Logging)** | Serilog ra Console + File cuộn theo ngày (`logs/ichie-YYYYMMDD.log`) + `UseSerilogRequestLogging`. | ✅ Hoàn thành |
| 29 | **Tài liệu hóa API (Swagger)** | Swagger OpenAPI + nút **Authorize Bearer JWT** để test endpoint có phân quyền. | ✅ Hoàn thành |
| 30 | **Kiểm thử tự động** | 36 test: 26 Unit (xUnit + EF InMemory) + 10 Integration (WebApplicationFactory + DB test riêng `IchiEShopDb_IntegrationTest`), 100% PASS. | ✅ Hoàn thành |

---

## 5. Ghi chú phạm vi triển khai

> [!NOTE]
> **Ngoài phạm vi đồ án học thuật (mô phỏng):**
> - **Cổng thanh toán online thật** (VNPAY/MoMo/Stripe...): đồ án dùng **COD** + mô phỏng trạng thái thanh toán theo phạm vi đề cương.
> - **SMS OTP / Email SMTP thật**: đặt `EmailConfirmed = true` khi đăng ký để thuận tiện kiểm thử & chấm đồ án.
> - **Quản lý ảnh sản phẩm ở Admin**: form thêm/sửa sản phẩm hiện quản lý dữ liệu chữ; ảnh dùng bộ ảnh seed sẵn (upload ảnh để mở rộng sau).
> - **Bộ lọc nâng cao** (theo thương hiệu/grade/khoảng giá): hiện lọc theo danh mục + tìm kiếm + sắp xếp; các bộ lọc còn lại là hướng mở rộng.
