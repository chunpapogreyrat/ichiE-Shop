# BÀN GIAO — ichiE Shop (Web API .NET 10 + MVC)

> Cập nhật: **2026-12-13** · **Đã chạy công khai trên Azure: https://ichie-shop.eastasia.cloudapp.azure.com** (PR #69, §4.50) · ZaloPay sandbox vẫn lỗi khi đăng ký (§4.48) · `main` = sau khi merge **PR #67** (chuyển khoản tự xác nhận qua SePay, §4.49) · PR #65 ví ZaloPay thay MoMo (§4.48) · PR #64 hạn chế VNPay (§4.47) · PR #63 (VNPay địa chỉ sandbox mới + khóa thật, hạn chế môi trường thử §4.47) · PR #62 Facebook thiếu email (§4.46) · PR #60 đăng nhập bằng Facebook · **Đợt 09–10/12/2026: PR #53–#60 — tóm tắt ở đầu §0, chi tiết §4.40–§4.46** (OTP quên mật khẩu, Gmail thật trong Docker, chặn đoán OTP, thiết kế lại thư, thư quảng cáo hàng loạt, đăng nhập Google, đăng nhập Facebook) · PR #52 VNPay sandbox (§4.39, 07/12) · Test: **579/579** (Core 329 + Identity 122 + Catalog 73 + Gateway 29 + Inventory 26) · Trước đó: `main` = sau khi merge **PR #45** (microservice G6 — tài liệu bảo vệ; PR #44 G5 — Docker Compose, đã chạy thật 30/10; PR #43 G4 — Catalog service + bản sao danh mục ở Core; PR #42 G3 — Inventory service + saga đặt hàng; PR #41 G2 — Identity service; PR #40 G1 — API Gateway YARP; PR #39 chạy thử công khai qua Cloudflare Quick Tunnel + sửa chuyển hướng HTTPS; PR #38 quyết định R42; PR #37 giỏ hàng lưu cookie — R28; PR #36 sẵn sàng Cloudflare; PR #35 trang tĩnh; PR #34 rà soát toàn dự án) · **Không còn việc dở** — Sprint A, B, C, D (D1–D6) và biến thể sản phẩm đều đã merge · Build: 0 lỗi, 0 cảnh báo · Người bàn giao: 01 (Claude)
> Đọc kèm: `docs/hien-phap-code.md` (Mục 6/7/8/9) · Đề cương ĐATN `docs/de-cuong/De_Cuong_Do_An_Tot_Nghiep_ichiE_Shop.docx` · Báo cáo ĐA CNPM `docs/de-cuong/DoAnMonHoc_ichiE_Shop.docx` · `ichiE_Shop_API/README.md` · `ichiE_Shop_API/docs/doi-chieu-de-cuong.md`

---

## 0. Tóm tắt cho người nhận (đọc trước)

- **Đợt 09–10/12/2026 (PR #53–#60, mới nhất):** chủ dự án yêu cầu từng việc trong ngày, chủ yếu về thư gửi khách và đăng nhập. Test **446 → 517** (+71), build 0 lỗi.
  - **Quên mật khẩu bằng mã OTP 6 số qua email** (PR #53, §4.40), thay cho liên kết đặt lại. **Chặn đoán mã theo từng tài khoản** (PR #55, §4.42): tối đa 5 mã/giờ; sai dồn 10 lần trong 24 giờ thì khóa chức năng quên mật khẩu của tài khoản đó 24 giờ.
  - **Docker gửi thư Gmail thật** (PR #54, §4.41): chủ dự án chạy `scripts/docker/set-gmail-smtp.ps1` để ghi `SMTP_*` vào `.env` (mật khẩu ứng dụng không qua chat/git). Không khai báo thì vẫn dùng Mailpit. Gmail của shop đã cấu hình và đã nhận thư thật.
  - **Thiết kế lại thư gửi khách** (PR #56, §4.43): khung chung có logo, ảnh sản phẩm gắn trong thư, thanh tiến trình đơn, bản chữ thường. Thư OTP dùng cùng khung.
  - **Gửi thư quảng cáo hàng loạt theo Nghị định 91/2020** (PR #57, §4.44): đăng ký nhận tin 2 bước ở chân trang, tiêu đề có `[QC]`, hủy nhận tin một chạm, ≤3 thư/người/24 giờ. Admin → **Thư quảng cáo**: soạn, xem trước, gửi thử, gửi hàng loạt chạy nền. Đã gửi thử chiến dịch #1 vào Gmail của chủ dự án — **chủ dự án đã duyệt mẫu thư**.
  - **Đăng nhập bằng Google** (PR #58, §4.45): nút Google ở cả ô Đăng nhập và ô Đăng ký. Email mới tự tạo tài khoản Khách hàng. Email đã có tài khoản mật khẩu phải nhập mật khẩu một lần để liên kết (chống chiếm tài khoản trước). Nhân viên/quản trị bị từ chối. Tài khoản Google tự đặt mật khẩu ở trang Tài khoản.
  - **Đăng nhập bằng Facebook** (PR #60, §4.46, 10/12): nút "Tiếp tục với Facebook" dưới nút Google, dùng chung luồng tài khoản (đổi `GoogleSignInService` → `ExternalSignInService`). Identity hỏi Graph API để chắc token thuộc đúng App ID của shop. Facebook không trả email thì mời bấm lại và cho quyền email. Một tài khoản liên kết được cả Google lẫn Facebook.
  - **Chờ chủ dự án:**
    1. ~~Tạo Google Client ID~~ — **xong 10/12**, đã đăng nhập thật bằng Gmail (§4.45); còn bấm **Publish app** khi muốn mở cho mọi khách. Tạo ứng dụng Facebook và ghi `FACEBOOK_APP_ID` theo §4.1g. Ứng dụng Facebook ở chế độ phát triển chỉ cho tài khoản có vai trò đăng nhập; muốn mở cho mọi khách cần tên miền https.
    2. ~~Khóa VNPay sandbox~~ — **xong 11/12** (mã website `JW4EVKD9`, PR #63 địa chỉ sandbox mới). **Hạn chế ghi vào báo cáo:** VNPay không có app test, QR sandbox không trả được bằng app ngân hàng thật, chỉ có thẻ test NCB, không có IPN trên localhost, không lên Live được (§4.47).
    3. Khóa ZaloPay sandbox (AppId/Key1/Key2) cho ví ZaloPay thay MoMo (PR #65, §4.48) — **trang đăng ký sandbox của ZaloPay lỗi máy chủ (11/12 và 12/12)**; thử lại sau hoặc email `hotro@zalopay.vn`. Hạn chế đã ghi ở §4.48 để đưa vào báo cáo.
    4. Có tên miền thì đặt `SHOP_PUBLIC_URL`. Hiện liên kết trong thư trỏ `http://localhost:5200`.
  - **Còn mở từ review PR #53 (chưa sửa):**
    - Gửi thư đồng bộ làm lộ email có tài khoản qua thời gian phản hồi.
    - Gửi thư lỗi vẫn báo "đã gửi".
    - Mã OTP và bộ đếm mất khi khởi động lại Identity.
    - Admin bấm quên mật khẩu bị đưa về trang khách.
- **Trạng thái 21/10/2026: giai đoạn 2 (hoàn thiện theo đề cương) đã xong, đã rà soát bảo mật toàn dự án.** 42 PR đã merge vào `main` (bảng §3.1b, nhật ký từng PR §3.5). Web API 21 controller, Web MVC 16 trang khách + 19 trang admin, **383/383 test** (unit + integration trên SQL Server thật), build 0 lỗi 0 cảnh báo, không còn gói có lỗ hổng đã công bố.
- **Đề cương:** ĐATN **7/7 FR**, báo cáo CNPM **13/13 FR** (FR-12: trang tĩnh làm ở PR #35, góc trưng bày bỏ theo quyết định chủ shop), **8/8 NFR**. Bảng đối chiếu từng mã: `ichiE_Shop_API/docs/doi-chieu-de-cuong.md`; tóm tắt §6.
- **Đợt 15/10/2026 (PR #19–#32)** — theo yêu cầu "làm hết những việc còn lại":
  - **Địa chỉ mới của Việt Nam** (PR #19–#21): 34 tỉnh/thành, bỏ cấp quận/huyện, ô Phường/Xã chọn theo tỉnh (3.321 phường/xã, file JSON trong dự án). §4.14.
  - **Sprint B5–B7** (PR #22–#24): quản trị Banner + slider trang chủ đọc DB; xác nhận thanh toán + ghi người thao tác trong lịch sử đơn (R7, R8); báo cáo bán chạy + tồn thấp. §4.12, §4.15, §4.16.
  - **Biến thể sản phẩm** (PR #25, chủ shop quyết): hàng mới chọn Màu × Phiên bản (Standard/Limited) với giá/tồn/ảnh riêng; **hàng cũ = món Chợ 2nd** gắn với sản phẩm gốc. Giỏ, đơn, kho, hủy đơn đều theo biến thể. Migration `AddProductVariants`. §4.17.
  - **Sprint C1–C4** (PR #26–#28): CRUD Thương hiệu/Series; kiểm duyệt đánh giá; **khóa tài khoản / đổi mật khẩu / đổi vai trò làm token cũ hết hiệu lực ngay** (R6, R13 — security stamp); Kho hàng (nhập, điều chỉnh có lịch sử, migration `AddStockMovements`). §4.18–§4.20.
  - **Hoàn thiện** (PR #29–#32): giờ Việt Nam ở mọi trang + CSV; **R15** ảnh kèm form Gửi bài/Ký gửi; **D3** responsive 375/768/1280 (sửa 5 chỗ vỡ); **D4** hướng dẫn triển khai IIS + script sao lưu/khôi phục; **D1** README + đối chiếu đề cương viết lại; **D5** sơ đồ use case/activity/sequence/ERD; **D2** biên bản 52 ca kiểm thử thủ công; sửa lỗi áp mã ở Thanh toán làm mất lựa chọn (R27). §4.21–§4.24.
- **Rà soát toàn dự án 16/10/2026 (PR #34):** tìm và sửa 9 lỗi thật — open redirect sau đăng nhập, API nhận phương thức thanh toán/SĐT bất kỳ, chuỗi dài gây lỗi 500, giỏ tràn số âm, mua đồng thời ra lỗi 500, ảnh giả qua được, thẻ Chợ 2nd dẫn tới `detail.html`, chatbot/đăng ký nhận tin/toast "thành công" toàn dữ liệu giả — cùng 7 điểm chưa chuẩn (rate limit, header bảo mật, "Ghi nhớ tôi", nút Google/Facebook chết, nhãn trùng lặp, split query, gói chậm bản vá). Chi tiết §4.25, R32–R42.
- **Trang tĩnh (PR #35, 16/10/2026):** Admin → Trang tĩnh soạn chính sách bảo mật, điều khoản, đổi trả, vận chuyển, hướng dẫn mua hàng; khách xem ở `/Page/{slug}`; cột "Chính sách" ở chân trang đọc các trang này (sửa R41). **Góc trưng bày: chủ shop quyết định không làm.** → báo cáo CNPM đủ **13/13** FR. Nội dung 5 trang mẫu chỉ dựa trên thông tin shop đang công bố — **chủ shop cần đọc lại và sửa cho đúng thực tế**. §4.26.
- **Sẵn sàng chạy sau Cloudflare (PR #36):** chủ shop định dùng Cloudflare (lưu ý: "1.1.1.1" là DNS cho người dùng, không bảo vệ website). Code: lấy IP khách thật từ `CF-Connecting-IP` (chỉ tin dải Cloudflare/localhost), cookie `Secure` ở bản chạy thật. Hướng dẫn bấm từng bước (Tunnel, SSL Full strict, WAF, rate limit, Cloudflare Access cho /Admin, cache) ở `ichiE_Shop_API/docs/trien-khai.md` §11 — **chủ shop tự làm trên tài khoản Cloudflare**. §4.27.
- **Giỏ hàng lưu cookie (PR #37, 19/10/2026, R28):** giỏ + mã giảm giá nằm trong cookie `ichie_cart` mã hóa bằng Data Protection, giữ 30 ngày, còn nguyên khi khởi động lại server; MVC vẫn không đụng CSDL. §4.28.
- **⚠️ ĐANG CHUYỂN SANG MICROSERVICE (từ 26/10/2026).** Tên đề tài đã đăng ký là **"Xây dựng hệ thống bán hàng Toku Figure nhằm tối ưu mở rộng ứng dụng microservice"** (không đổi được; file đề cương trong `docs/de-cuong` còn ghi tên cũ). Chủ dự án duyệt **hướng B**: giữ Core, tách Identity / Catalog / Inventory, API Gateway YARP, RabbitMQ (saga đặt hàng), Docker Compose + demo nhân bản Catalog — 7 giai đoạn, ước 3–4 tuần. **G1 (Gateway) xong ở PR #40**: Gateway giữ cổng 5100, Core API chuyển sang **5110**. **G2 (Identity service) xong ở PR #41**: tài khoản/đăng nhập/phát JWT (RS256) tách sang Identity :5111 với CSDL riêng `IchiE_Identity`; Core giữ bản sao `UserDirectory` cập nhật bằng sự kiện RabbitMQ. **G3 (Inventory service + saga đặt hàng) xong ở PR #42**: tồn kho, phiếu kho, nhà cung cấp tách sang Inventory :5113 (CSDL `IchiE_Inventory`); đặt hàng = saga qua sự kiện (Core phát OrderPlaced → Inventory giữ hàng hoặc báo thiếu → Core ghi lịch sử hoặc tự hủy đơn); Core giữ bản sao tồn. **G4 (Catalog service) xong ở PR #43**: sản phẩm, ảnh, biến thể, danh mục, thương hiệu, series tách sang Catalog :5112 (CSDL `IchiE_Catalog`); Core giữ bản sao danh mục (`CatalogProducts/Variants/Categories`) cập nhật bằng sự kiện, tự quản lượt bán / điểm đánh giá rồi báo lại Catalog; bỏ cache trong tiến trình. Chạy 6 tiến trình theo thứ tự Identity → Catalog → Inventory → Core → Gateway → MVC. **G5 (Docker Compose) xong ở PR #44 (30/10/2026)**: Dockerfile chung, `docker-compose.yml` (SQL Server, RabbitMQ, 4 service, Gateway, MVC), `--scale catalog=3` (Gateway tìm các bản qua DNS, chia RoundRobin), script `scripts/docker/` (init-env, demo-scale, demo-fault). **Đã chạy thật trên Docker Desktop**: 8 container khỏe, 3 bản Catalog chia tải đều 20/20/20, tắt kho vẫn đặt được đơn rồi xử lý bù khi bật lại (§4.34, `kien-truc-microservice.md` §8.1). **G6 (tài liệu bảo vệ) xong ở PR #45 (30/10/2026)** — hoàn tất cả 7 giai đoạn của lộ trình microservice. Việc còn lại chờ chủ dự án quyết: **có cập nhật file .docx đề cương/báo cáo theo tên đề tài microservice không** (nội dung chương 2–3 đã có sẵn trong `kien-truc-microservice.md` và `so-do.md`), và quyết định R42 (giới hạn tần suất ở Gateway). **Máy dev chưa có Docker/RabbitMQ** (27/10/2026) — hệ thống vẫn chạy, sự kiện chờ trong outbox. Lộ trình + trạng thái: `ichiE_Shop_API/docs/kien-truc-microservice.md`; §4.30.
- **Chạy thử công khai (PR #39, 21/10/2026):** link tạm `*.trycloudflare.com` tới MVC (API không mở ra ngoài); sửa lỗi `http://` ra 500 sau Cloudflare → giờ chuyển sang `https://`. `khach` đã khóa, mật khẩu admin chủ shop đã tự đổi (DB dev). §4.29.
- **Lưu ý vận hành sau đợt này:** (1) sau khi triển khai bản có C3, **mọi người phải đăng nhập lại một lần** (token cũ không có dấu bảo mật — R29); (2) DB đã có 2 migration mới (`AddProductVariants`, `AddStockMovements`) — API tự áp khi khởi động; (3) triển khai thật đọc `ichiE_Shop_API/docs/trien-khai.md` (đổi mật khẩu admin, khóa `khach`, đặt lịch sao lưu).
- **Còn mở (không chặn nghiệm thu):** R42 (chặn gọi thẳng API) chờ chủ shop cấu hình Cloudflare theo `trien-khai.md` §11; email/thanh toán thật là "hướng phát triển" (§5, §8). R28 (mất giỏ khi khởi động lại server) đã sửa ở PR #37; R13/R30 (giới hạn tần suất) đã sửa ở PR #34.
- **Cần chủ dự án quyết:** còn 4 điểm ở §8 (lưu bản thiết kế vào git, SMTP thật, vai trò `Warehouse`, 4 đề xuất giao diện).

---

## 1. Nhiệm vụ & tiêu chí nghiệm thu

1. **Giai đoạn 1 — Port giao diện (ĐÃ XONG):** chuyển thiết kế tĩnh `E:\ichiE_Shop\ichiE_Shop_Design\*.html` + `admin\*.html` sang Razor/MVC ở `ichiE_Shop_API\src\IchiEShop.WebMvc` — **bê nguyên markup + class BEM + token CSS + hiệu ứng**, chỉ thay dữ liệu giả bằng **dữ liệu thật từ DB qua API**. Không bịa giao diện, không inline style.
2. **Giai đoạn 2 — Hoàn thiện theo đề cương (ĐÃ XONG 15/10/2026):** tiêu chí nghiệm thu từ nay là **các mã FR/NFR** trong đề cương ĐATN (FR-01…FR-07) và báo cáo ĐA CNPM (FR-01…FR-13, NFR-01…NFR-08), không còn là "đủ trang". Mọi việc mới phải gắn với một mã yêu cầu (xem §6, §7).

---

## 2. Tiến độ tổng quan (đo thật 2026-10-15)

| Hạng mục | Trạng thái |
|---|---|
| Chrome dùng chung (`_Layout`, `_AdminLayout`) | ✅ 2/2 |
| Trang khách (public + tài khoản) | ✅ 15/15 (index, products, detail, cart, checkout, order-success, auth, community, post, 404, about, contact, profile, order-history, order-detail) |
| Trang admin | ✅ 13/13 trang của thiết kế + 5 trang ghép từ component có sẵn: **Banner** (B5), **Thương hiệu**, **Series** (C1), **Đánh giá** (C2), **Kho hàng** (C4) |
| Web API | 20 controller (104 endpoint): thêm `Banners`, `ReviewsAdmin`, `Inventory` và các endpoint `orders/{code}/payment`, `products/{id}/variants`, `blog/submit-form`, `consignment/submit-form` |
| Migration mới | `AddProductVariants` (bảng `ProductVariants`, `OrderItems.VariantId/ConsignmentItemId/VariantName`), `AddStockMovements` |
| Component giao diện | ✅ `_Layout` = 5 partial; `_AdminLayout` = 3 partial + `admin-layout.js`; partial mới `Shared/_ProvinceOptions` |
| Yêu cầu riêng của chủ shop | ✅ PR #12–#16 (giao diện) + PR #19–#21 (địa chỉ mới) + PR #25 (biến thể, hàng mới/cũ) |
| Test | ✅ **398/398** (27/10/2026 G5: +1 Gateway chia tải 3 bản, +2 Catalog X-Instance / nạp mẫu đồng thời) · **395/395** (27/10/2026 G4: Catalog 71 — test sản phẩm/danh mục/ảnh/biến thể chuyển từ Core + sự kiện; Core 238) · **383/383** (27/10/2026 G3: Inventory 26 — test kho/nhà cung cấp chuyển từ Core; Core 297) · **360/360** (27/10/2026: Identity 33 — 7 test tài khoản chuyển từ Core; Core 300) · **348/348** (26/10/2026: +27 Gateway, +1 health Core) · **320/320** (19/10/2026: +23 rà soát, +6 trang tĩnh, +12 Cloudflare, +7 giỏ cookie) · trước đó **272/272** (24 file unit trong `Services/` + integration). Tăng theo PR: 197 → 218 (B5) → 229 (B6) → 233 (B7) → 251 (biến thể) → 255 (C1) → 262 (C2+C3) → 267 (C4) → 272 (R15) |
| Build & phụ thuộc | ✅ 0 lỗi, 0 cảnh báo; không gói có lỗ hổng |
| Đề cương ĐATN (FR-01…07) | ✅ 7/7 |
| Báo cáo ĐA CNPM (FR-01…13) | ✅ 13/13 (FR-12: trang tĩnh làm ở PR #35; góc trưng bày bỏ theo quyết định chủ shop) |
| NFR-01…08 | ✅ 8/8 (NFR-03 rà ở PR #30, NFR-07 script ở PR #31) |
| Tài liệu bảo vệ | ✅ `README.md`, `docs/doi-chieu-de-cuong.md`, `docs/trien-khai.md`, `docs/so-do.md`, `docs/kiem-thu-thu-cong.md` (trong `ichiE_Shop_API/`) — cập nhật 15/10/2026 |

Ranh giới "đụng backend": đợt Account (Profile), Danh mục/NCC/Tài khoản, Doanh thu, Tài khoản khách **có thêm API/Service** (chỉ Application/Services/WebApi, không đụng Entity/Migration). Đợt Dashboard/Products/Orders/Coupon/Blog/2nd/Liên hệ/Đăng nhập & Hồ sơ admin **chỉ đổi UI** (backend có sẵn).

---

## 3. Đã làm

### 3.1 Commit theo đợt

| Commit | PR | Nội dung |
|---|---|---|
| `b6ceab0` | #1 | Web API .NET 10 (Clean Architecture) + MVC client ban đầu + test |
| `eccc72a` | #2 | Chrome + Home + Products + Cart-drawer + Cart/Index |
| `0dc60fb` | #2 | Checkout/Index + Checkout/Success |
| `b4afbe2` | #2 | Auth/Login (double-slider gộp 1 trang) |
| `037d91b` | #2 | Community/Index + Community/Post |
| `0afda03` | #2 | Home/About + Home/Contact (3 tab, 3 API submit thật) |
| `7fae2a4` | #2 | Account/Profile + MyOrders + OrderDetail (+ API cập nhật hồ sơ, đổi mật khẩu) |
| `fe2008d` | #2 | Admin/Dashboard + Products (modal CRUD) + Orders |
| `a237166` | #2 | Admin/Coupons (modal CRUD) + Blog + Consignment + Contact; JS modal vào `_AdminLayout`, `_AdminPagination` dùng chung |
| `1c75081` | #3 | Admin/Categories + Suppliers + Users (kèm API ghi mới, `api/users`), sửa lỗi `UnitOfWork.Dispose` |
| `d009b9d` | #4 | Admin/Revenue + `api/revenue` |
| `558c50c` | #5 | Admin/Login (`/Admin/Login`) + Admin/Profile + dropdown topbar; tách `CookieSignInService` |
| `2ea8cea` | #6 | Khách tự hủy đơn `PUT api/orders/{code}/cancel` + hoàn kho |
| `2e80774` | #6 | API sổ địa chỉ, yêu thích, voucher khả dụng + test |
| `1e55787` | #6 | UI sổ địa chỉ/yêu thích/voucher ở Profile, Checkout, tim trên card |
| `736e044`, `5675a4e`, `bae3390`, `5d2d8f2` | #6 | Tài liệu: rà khoảng trống theo đề cương + lộ trình Sprint A–D; làm rõ `E:\ichiE_Shop` là bản thiết kế chỉ đọc |
| `732182b` | #6 | `api/dashboard` + `api/dashboard/notifications` (số liệu Dashboard, chuông thông báo) + test |
| `6120d5a` | #6 | Dashboard bám thiết kế gốc, chuông thông báo ở topbar, nút "Xuất file" (CSV) cho 10 trang quản lý |
| `148a27d` | #7 | **Sprint A1** — tra đơn theo mã cần chủ đơn/Staff/đúng SĐT; `userId` khi đặt hàng lấy từ token; mã đơn 6 số ngẫu nhiên |
| `809b3ab` | #7 | **Sprint A2** — đánh giá cần đăng nhập + đã mua & nhận hàng + 1 lần/sản phẩm |
| `0f7e1cf` | #7 | **Sprint A3–A5** — khóa JWT ra khỏi repo (user-secrets), phiên MVC hết hạn cùng token + tự đăng xuất khi API trả 401, CSRF cho đăng xuất, xóa file rác |
| `cdb805c` | #8 | **Sprint B1 + D6** — quên/đặt lại mật khẩu (API + email giả lập + trang đặt lại), Việt hóa lỗi Identity, test tích hợp chạy tuần tự để hết lỗi Serilog chập chờn |
| `4e4089c` | #9 | **Sprint B2** — lọc thương hiệu/series/trạng thái + `api/products/facets`; lọc/sort/phân trang trang Sản phẩm chuyển hẳn sang server (partial `_ProductGrid` + AJAX, không còn tải 100 SP về lọc bằng JS) |
| `0cb8b41` | #10 | **Sprint B3** — `Application/Common/ShippingMethods` (nguồn chân lý duy nhất, dùng cả ở `OrderService` lẫn `CheckoutController`); phí vận chuyển tính theo phương thức đã chọn thay vì luôn theo tiêu chuẩn; trang Thanh toán xem trước cập nhật tức thì khi đổi phương thức |
| `071ea5b` | #11 | **Sprint B4** — `IFileStorage`/`LocalFileStorage` (lưu vào `WebApi/wwwroot/uploads/`, phục vụ qua `UseStaticFiles`), `api/products/{id}/images` (tải lên/xóa/đặt ảnh chính), gallery ảnh thật trong modal Sửa sản phẩm; helper `ImageUrl.Resolve` dùng chung ở 12 view để URL ảnh tuyệt đối (API, khác origin) và tương đối (ảnh seed, cùng origin) không bị lẫn |
| `a400aa4` | #12 | **Chủ shop** — thêm giỏ không tự mở ngăn giỏ; tìm kiếm lớp phủ kiểu SKT; logo to + hiệu ứng; ẩn icon người khi đã đăng nhập; Best Seller 3 SP; trang chủ: banner → Sale → sản phẩm → thương hiệu; `asp-append-version` cho CSS; sửa test coupon phụ thuộc ngày |
| `ccf944b` | #13 | **Refactor** — tách `_Layout` (244→47 dòng, 5 partial) và `_AdminLayout` (411→66 dòng, 3 partial + `admin-layout.js`); sửa menu trái sáng sai mục ở "Về chúng tôi"/"Liên hệ" |
| `8602b5a` | #14 | **Chủ shop** — bộ lọc trang Sản phẩm kiểu Shopee (cột lọc + thanh sắp xếp + thẻ "Đang lọc"); API thêm `MinRating`, `sort=bestseller`; 12 SP/trang |
| `47dd0a1` | #15 | **Chủ shop** — cột lọc sang phải, lưới 3 cột; khối cam kết/lối tắt/series về cuối trang chủ (`Shared/_ShopHighlights`) |
| `9727ce3` | #16 | **Sửa lỗi** — thêm giỏ chỉ báo "Đã thêm" khi server xác nhận, lỗi thì báo lỗi; tự lấy lại token CSRF (`GET /Cart/Token`) khi token trên trang đã cũ |
| `fed402c` | #17 | **Tài liệu** — tổng hợp chi tiết toàn bộ công việc PR #1–#16 vào văn bản này (nhật ký từng PR, luồng mua hàng, hướng dẫn làm tiếp B5, rủi ro R16–R20) |
| `9f88ea8` | #18 | **R20** — ghim `System.Security.Cryptography.Pkcs` 10.0.13 (vá lỗ hổng gói gián tiếp) |
| `6bccbcd` | #18 | **R16 + R17** — ngưỡng freeship ở giỏ lấy từ server; ảnh/tên trong ngăn giỏ dùng URL chuẩn hóa + escape |
| `048cc1c` | #18 | **R21** — trang Giỏ và ngăn giỏ báo lỗi khi thao tác thất bại + tự xin lại token CSRF |
| `9a597cd`, `7d6c55c` | #18 | **R14** — số tiền luôn định dạng vi-VN (`Application/Common/Money.Vi`) ở 65 chỗ trong view + thông báo coupon của API |
| `1283eb9` | #18 | **R18** — gia hạn coupon seed đến 31/12/2027 |
| `abee52f` | #18 | **R22** — tab Hàng mới / Pre-order ở trang chủ lọc thật |
| `fc63659` | #18 | **R19** — gỡ code demo của bản tĩnh: `main.js` 2.687 → 1.086 dòng, xóa `admin/admin.js` + `data/products.js`, CSS bộ lọc cũ |
| `be942c6` | #18 | **R23** — ảnh nền carousel Cộng đồng, ảnh "sản phẩm tương tự", ảnh đại diện dùng `ImageUrl.Resolve` |
| `3fa5225` | #18 | **R24** — port trang 404 của thiết kế + trang lỗi 500 cùng giao diện |
| `3503bf0` | #18 | **R25** — đổi ảnh chính sang ảnh có Id nhỏ hơn không còn lỗi 500 (+ test tích hợp) |
| `3c27911` | #19 | **Địa chỉ** — 34 tỉnh/thành mới (`Application/Common/VietnamProvinces`, partial `_ProvinceOptions`), bỏ ô Quận/Huyện, thêm Phường/Xã ở Thanh toán |
| `e302381` | #20 | **Địa chỉ** — ô Phường/Xã chọn theo tỉnh (`wwwroot/assets/data/vn-wards.json`, `initWardSelects`) |
| `2b8e6ad` | #21 | Tài liệu — sửa ngày tải dữ liệu phường/xã |
| `29b17d7` | #22 | **Sprint B5** — quản trị Banner (API + modal CRUD + tải ảnh) + slider trang chủ đọc banner đang bật; `BannerLinks` chặn link nguy hiểm |
| `bcfe3af` | #23 | **Sprint B6** — xác nhận thanh toán (R8) + ghi người thao tác vào lịch sử đơn (R7) |
| `f27be8e` | #24 | **Sprint B7** — top sản phẩm bán chạy + tồn kho thấp trong Doanh thu |
| `46d0d33` | #25 | **Biến thể sản phẩm** — Phiên bản × Màu (hàng mới) + Hàng cũ = món Chợ 2nd; migration `AddProductVariants` |
| `92682df` | #26 | **Sprint C1** — CRUD Thương hiệu + Series |
| `475902a` | #27 | **Sprint C2** — kiểm duyệt đánh giá ở admin |
| `ad08b2d` | #27 | **Sprint C3** — khóa tài khoản / đổi mật khẩu / đổi vai trò làm token cũ hết hiệu lực ngay (R6, R13) |
| `ef4c35b` | #28 | **Sprint C4** — Kho hàng: nhập kho, điều chỉnh tồn có lịch sử; migration `AddStockMovements` |
| `534899a` | #29 | Giờ Việt Nam ở mọi trang + file CSV (`VnTime`) |
| `0b4572d` | #29 | **R15** — ảnh kèm form Gửi bài viết / Ký gửi đồ cũ được tải lên thật |
| `63ac431` | #30 | **Sprint D3** — rà responsive 375/768/1280, sửa 5 chỗ vỡ bố cục |
| `d199b4b` | #31 | **Sprint D4** — `docs/trien-khai.md` + `scripts/backup-db.ps1`, `restore-db.ps1` |
| `aab4927` | #32 | **R27** — áp mã ở Thanh toán không tải lại trang (giữ phương thức vận chuyển, tỉnh/phường) |
| `6ed810b` | #32 | **Sprint D1 + D2 + D5** — README, đối chiếu đề cương, sơ đồ, biên bản kiểm thử |

### 3.1b Các PR đã merge (merge commit trên `main`, quy mô tính trên diff của PR)

| PR | Ngày merge | Merge commit | Nhánh | Quy mô | Tóm tắt |
|---|---|---|---|---|---|
| #1 | 2026-09-21 | `ed4b435` | `feature/backend-api` | 544 file, +112.886/−913 | Dựng toàn bộ backend (Clean Architecture 6 project + test) + MVC client ban đầu |
| #2 | 2026-09-24 | `96580be` | `feature/backend-api` | 72 file, +7.493/−2.637 | Port 15 trang khách + Admin Dashboard/Products/Orders/Coupons/Blog/2nd/Liên hệ sang MVC dữ liệu thật |
| #3 | 2026-09-24 | `46b4632` | `feature/admin-catalog-users` | 37 file, +1.794/−9 | Admin Danh mục, Nhà phân phối, Tài khoản (API ghi + modal CRUD), sửa `UnitOfWork.Dispose` |
| #4 | 2026-09-24 | `80a2397` | `feature/admin-revenue` | 11 file, +419/−7 | `api/revenue` + trang Admin/Revenue |
| #5 | 2026-09-24 | `93fd761` | `feature/admin-profile-login` | 13 file, +514/−54 | `/Admin/Login` riêng, Admin/Profile, dropdown topbar |
| #6 | 2026-09-28 | `51c67d0` | `feature/admin-dashboard-design` | 70 file, +2.710/−245 | Tài khoản khách (hủy đơn, sổ địa chỉ, yêu thích, voucher) + Dashboard thật + chuông + Xuất CSV + rà đề cương |
| #7 | 2026-09-28 | `43ec9b6` | `feature/security-sprint-a` | 34 file, +729/−82 | Sprint A (R1, R2, R3, R4, R9, R11, R12) |
| #8 | 2026-09-28 | `2f8c18e` | `feature/sprint-b-forgot-password` | 24 file, +939/−32 | B1 quên mật khẩu + D6 Việt hóa lỗi Identity |
| #9 | 2026-09-28 | `8b822b6` | `feature/sprint-b2-product-filters` | 15 file, +776/−264 | B2 lọc phía server (R10) |
| #10 | 2026-09-29 | `b036cc3` | `feature/sprint-b3-shipping-fee` | 9 file, +292/−37 | B3 phí vận chuyển theo phương thức (R5) |
| #11 | 2026-09-29 | `183b2ab` | `feature/sprint-b4-product-images` | 37 file, +876/−50 | B4 upload/quản lý ảnh sản phẩm |
| #12 | 2026-10-12 | `f27be8e` | `feature/ui-home-header-refresh` | 11 file, +252/−95 | Chỉnh giao diện theo chủ shop (giỏ, tìm kiếm, logo, trang chủ) |
| #13 | 2026-10-12 | `54868c9` | `feature/layout-components` | 12 file, +592/−557 | Tách layout thành component + sửa menu đang chọn |
| #14 | 2026-10-12 | `255e74d` | `feature/shopee-style-filter` | 9 file, +482/−148 | Bộ lọc kiểu Shopee |
| #15 | 2026-10-12 | `bc3bb7c` | `feature/filter-right-highlights-home` | 7 file, +21/−20 | Cột lọc phải, lưới 3 cột, khối cam kết về trang chủ |
| #16 | 2026-10-13 | `d88226e` | `fix/cart-add-feedback` | 4 file, +39/−11 | Thêm giỏ báo đúng kết quả + làm mới token CSRF |
| #17 | 2026-10-14 | `8fa2eaf` | `docs/ban-giao-tong-hop-2026-10-14` | 1 file, +215/−45 | Tổng hợp chi tiết công việc vào văn bản bàn giao |
| #18 | 2026-10-14 | *(merge commit ngay sau `8fa2eaf`)* | `fix/known-issues-2026-10-14` | 41 file code, +281/−3.937 (+ văn bản này) | Sửa 11 lỗi phát hiện khi rà (R14, R16–R25) — §4.13 |
| #19 | 2026-10-15 | `37a4d84` | `fix/vn-address-2-cap` | 7 file, +47/−40 | Địa chỉ theo 34 tỉnh/thành, bỏ quận/huyện — §4.14 |
| #20 | 2026-10-15 | `91ee3fa` | `feature/vn-ward-select` | 5 file, +41/−5 | Ô Phường/Xã chọn theo tỉnh — §4.14 |
| #21 | 2026-10-15 | `713229f` | `docs/fix-ward-date` | 1 file, +1/−1 | Sửa ngày tải dữ liệu phường/xã |
| #22 | 2026-10-15 | `69b2731` | `feature/sprint-b5-banners` | 25 file, +899/−20 | Sprint B5 Banner — §4.12 |
| #23 | 2026-10-15 | `73db7e1` | `feature/sprint-b6-payment-changedby` | 10 file, +317/−8 | Sprint B6 — §4.15 |
| #24 | 2026-10-15 | `8b38547` | `feature/sprint-b7-top-lowstock` | 6 file, +260/−1 | Sprint B7 — §4.16 |
| #25 | 2026-10-15 | `13b98ce` | `feature/product-variants` | 43 file, +3.264/−129 | Biến thể sản phẩm + Hàng cũ — §4.17 |
| #26 | 2026-10-15 | `bd35f5f` | `feature/sprint-c1-brands-series` | 26 file, +899/−5 | Sprint C1 — §4.18 |
| #27 | 2026-10-15 | `a791c73` | `feature/sprint-c2-c3` | 17 file, +555/−7 | Sprint C2 + C3 — §4.19 |
| #28 | 2026-10-15 | `15387fb` | `feature/sprint-c4-inventory` | 14 file, +2.681/−0 | Sprint C4 Kho hàng — §4.20 |
| #29 | 2026-10-15 | `1e5b4b0` | `fix/vn-time-and-community-uploads` | 37 file, +358/−68 | Giờ Việt Nam + R15 — §4.21 |
| #30 | 2026-10-15 | `f62af66` | `fix/responsive-d3` | 2 file, +11/−5 | Sprint D3 — §4.22 |
| #31 | 2026-10-15 | `552d4be` | `docs/d4-deploy-backup` | 4 file, +370/−0 | Sprint D4 — §4.23 |
| #32 | 2026-10-15 | `c8b6b43` | `docs/d1-d2-d5-and-checkout-coupon` | 6 file, +764/−92 | Sprint D1/D2/D5 + R27 — §4.24 |

Mọi nhánh đã xóa cả local lẫn remote sau khi merge. Từ 2026-09-28 quy trình git chạy tự động trọn vòng (nhánh → commit → push → PR → merge → kéo `main` → xóa nhánh) theo yêu cầu chủ dự án; chỉ dừng lại hỏi khi **xong hẳn một giai đoạn/sprint**.

### 3.2 Chrome dùng chung — `_Layout.cshtml`
- Khôi phục đủ chrome của các trang tĩnh: `scroll-progress`, `announce-bar` (ô `search-suggest` cũ đã thay bằng lớp phủ tìm kiếm `#searchOverlay` ở PR #12).
- **BEST SELLER** ở nav-rail: `NavDataService` (cache 10', **top 3** theo `SoldCount` thật — trước PR #12 là top 5).
- Nút giỏ `#openCart` + `#cartBadge` mở cart-drawer khi **bấm vào icon giỏ** (thay link thẳng `/Cart`); bấm "Thêm giỏ" trên card **không** tự mở ngăn (PR #12).
- Từ PR #13 `_Layout` chỉ còn khung, nội dung nằm trong 5 partial (§4.9).
- `ViewData["MainClass"]` gắn class trang vào `<main>` (pattern `.main.<page>-page`).
- `asp-append-version` cho `main.js`/`enhance.js` (cache-bust — xem §9 bẫy #3).
- Token CSRF ẩn dùng chung `#cartAntiForgeryForm`; `<body data-auth="1|0">` cho JS biết trạng thái đăng nhập.

### 3.3 Trang đã port (khách + admin)

| Trang tĩnh | View MVC | Data thật / điểm đáng chú ý |
|---|---|---|
| `index.html` | Home/Index | thứ tự (chủ shop quyết, PR #12/#15): hero banner → Sale trong ngày (`ProductStatus=="Sale"`) → Hàng mới & Pre-order → thương hiệu → cam kết/lối tắt/Mua theo series (`Shared/_ShopHighlights`); **hero banner vẫn là 7 ảnh tĩnh** — B5 đang chuyển sang đọc `api/banners` (§4.12); tab Tất cả / Hàng mới / Pre-order lọc thật từ PR #18 (trước đó chỉ đổi màu nút) |
| `products.html` | Products/Index | lọc/sort/phân trang **phía server** (B2) + bố cục bộ lọc kiểu Shopee, cột lọc bên phải, lưới 3 cột, 12 SP/trang (PR #14/#15, §4.10); đủ lọc danh mục/thương hiệu/series/giá Từ–Đến/đánh giá/tình trạng/grade/tỉ lệ |
| `detail.html` | Products/Detail | gallery/tabs/review + sản phẩm tương tự |
| (drawer) | Shared/_CartDrawer + main.js | giỏ đồng bộ session server qua AJAX, fly-to-cart, "Mua ngay"→Checkout; chỉ báo "Đã thêm" khi server xác nhận, tự làm mới token CSRF (PR #16) |
| `cart.html` | Cart/Index | coupon thật (`api/coupons/validate`), gợi ý SP bán chạy thật; ⚠️ thanh "còn X để freeship" dùng ngưỡng 1.000.000đ trong khi server miễn phí từ 500.000đ (R16) |
| `checkout.html` | Checkout/Index | đặt hàng thật; điền sẵn địa chỉ mặc định + chọn nhanh từ sổ địa chỉ; phí vận chuyển theo phương thức đã chọn, tính ở server, xem trước tức thì (B3, §4.6) |
| `order-success.html` | Checkout/Success | đơn thật, tracker theo `OrderStatus` thật |
| `auth.html` | Auth/Login (Layout=null) | login/register AJAX thật, `UserName = Email`; "Quên mật khẩu" chạy thật: form gửi yêu cầu, liên kết trong email mở `/Auth/ResetPassword` (dùng lại chính ô "Quên mật khẩu" — không thêm giao diện) |
| `community.html` | Community/Index | hero/blog/chợ 2nd, lọc client-side |
| `post.html` | Community/Post | mục lục tự sinh, latest/topics/related thật |
| `404.html` | Shared/NotFound (+ component `_ErrorPage`, dùng chung cho trang lỗi 500 `Shared/Error`) | **port thật ở PR #18** — trước đó `Shared/Error` vẫn là template mặc định của ASP.NET (tiếng Anh) và đường dẫn sai trả 404 trắng. Mọi 404 của trang thường đi qua `UseStatusCodePagesWithReExecute` → `HomeController.StatusCodePage` |
| `about.html` | Home/About | stats Sản phẩm/Danh mục thật từ `api/products` + `api/categories` |
| `contact.html` | Home/Contact | 3 tab AJAX thật: `api/contact`, `api/blog/submit`, `api/consignment/submit` |
| `profile.html` | Account/Profile | hồ sơ + đổi mật khẩu + **sổ địa chỉ, yêu thích, voucher khả dụng thật**; đã bỏ khối điểm thưởng/hạng (không có bảng loyalty) |
| `order-history.html` | Account/MyOrders | đơn thật `api/orders/mine`, lọc theo trạng thái; bỏ "Sắp xếp"/phân trang giả |
| `order-detail.html` | Account/OrderDetail | `.detail-tracker` 4 mốc theo `OrderStatus`; nút "Hủy đơn hàng" hủy thật khi `Pending` (hoàn kho) |
| `admin/dashboard.html` | Admin/Dashboard | **bám thiết kế gốc**: 4 thẻ (Doanh thu tháng — chỉ Admin, Đơn hàng mới, Sản phẩm còn bán, Khách hàng) + "Hiệu suất danh mục" + "Đơn gần đây"; toàn bộ số liệu thật từ `api/dashboard` (xem §4.3) |
| `admin/products.html` | Admin/Products | modal CRUD AJAX thật; gallery ảnh thật trong modal Sửa: tải lên/xóa/đặt ảnh chính (B4, §4.7) |
| `admin/orders.html` | Admin/Orders | danh sách/chi tiết/đổi trạng thái + timeline lịch sử; **chưa xác nhận thanh toán, chưa ghi người thao tác** (§5–§6) |
| `admin/coupons.html` | Admin/Coupons | modal CRUD thật |
| `admin/posts.html` | Admin/Blog | lọc trạng thái/nguồn/tìm kiếm; Duyệt & đăng / Từ chối; `@Model.Content` Razor-encode (chống XSS) |
| `admin/used-items.html` | Admin/Consignment | định giá & mở bán, từ chối, đánh dấu đã bán |
| `admin/contacts.html` | Admin/Contact | Bắt đầu xử lý / Đã xử lý / Mở lại; `Code` null ở seed → hiện `#Id` |
| `admin/categories.html` | Admin/Categories | modal CRUD; cột "Sản phẩm" là số thật; chặn xóa khi còn sản phẩm |
| `admin/suppliers.html` | Admin/Suppliers | modal CRUD; bỏ upload logo (không có cột logo) |
| `admin/users.html` | Admin/Users | chỉ Admin; lọc, tạo, đổi vai trò, khóa/mở khóa |
| `admin/revenue.html` | Admin/Revenue | doanh thu theo tháng từ đơn thật; chỉ Admin |
| `admin/login.html` | Admin/Login | chỉ Admin/Staff được tạo phiên; `returnUrl` chỉ nhận `/Admin/...` |
| `admin/profile.html` | Admin/Profile | hồ sơ + đổi mật khẩu qua modal; bỏ số liệu giả và "Hoạt động gần đây" |

### 3.4 Vá bảo mật đã làm
- `[ValidateAntiForgeryToken]` cho POST của Cart, Checkout, Auth Login/Register, Account, Wishlist, Admin (kể cả `POST /Auth/Logout`, `ForgotPassword`, `ResetPassword`).
- **Chặn stored XSS:** Community/Post chỉ `Html.Raw(Content)` khi `Source=="Team"`, bài cộng đồng luôn Razor-encode (đã test inject `<script>`); Admin/Blog/Detail luôn Razor-encode.
- Object-level ở `api/orders/mine`, `api/orders/{code}/cancel`, `api/addresses`, `api/wishlist` (luôn lọc theo `UserId` trong token).
- Chống open-redirect ở `/Admin/Login`; không cho tài khoản đang đăng nhập tự hạ quyền/tự khóa.
- **Quên mật khẩu (B1):** phản hồi luôn giống nhau dù email có hay không (chống dò tài khoản), tài khoản `Locked` không nhận thư, mỗi tài khoản chỉ được gửi lại sau 60 giây, token dùng 1 lần và chỉ hợp lệ với đúng tài khoản, địa chỉ website trong liên kết lấy từ cấu hình `App:PublicUrl` (không tin dữ liệu client), lỗi gửi thư không làm lộ tài khoản.
- **Upload ảnh (B4):** chỉ nhận `image/jpeg|png|webp` ≤ 5MB (kiểm ở Service), tên file trên đĩa do server sinh (không dùng tên client gửi), `LocalFileStorage.Delete` chặn path traversal và không bao giờ xóa file ngoài `uploads/`.
- **Token CSRF làm mới (PR #16):** `GET /Cart/Token` trả token mới kèm `Cache-Control: no-store`; chỉ dùng khi POST giỏ hàng bị 400 — không nới lỏng `[ValidateAntiForgeryToken]` ở bất kỳ action nào.

### 3.5 Nhật ký chi tiết từng PR (theo thời gian)

> Mỗi mục: **mục tiêu** · **đã làm** · **file chính** · **kiểm chứng**. Đường dẫn tính từ `ichiE_Shop_API/src/` trừ khi ghi khác.

**PR #1 — 2026-09-21 — Dựng backend + MVC client ban đầu** (`b6ceab0`)
- Mục tiêu: có hệ thống chạy thật thay cho web tĩnh, đúng kiến trúc trong đề cương.
- Đã làm: 7 project theo Clean Architecture — `IchiEShop.Entity` (entity + enum), `IchiEShop.Application` (DTO, interface service/repository, `Common`), `IchiEShop.Infrastructure` (EF Core Code-First, `IchiEShopDbContext`, migration, seed, `UnitOfWork`, repository), `IchiEShop.Services` (nghiệp vụ, mapping, DI), `IchiEShop.Caching`, `IchiEShop.WebApi` (:5100, Swagger, JWT, `ApiResponse<T>`, `GlobalExceptionMiddleware`, CORS hẹp, Serilog), `IchiEShop.WebMvc` (:5200, cookie auth, `ApiClient` gắn Bearer từ claim `access_token`) + `test/IchiEShop.Test` (xUnit, EF InMemory, `WebApplicationFactory`). DB `IchiEShopDb_Code` tự migrate + seed khi API khởi động (40 sản phẩm demo, tài khoản `admin`/`khach`).
- Kiểm chứng: 36 test lúc đó; README + `doi-chieu-de-cuong.md` viết ở mốc này (19/09).

**PR #2 — 2026-09-24 — Port giao diện tĩnh sang MVC** (`eccc72a` → `a237166`, 8 commit)
- Mục tiêu: Giai đoạn 1 — bê nguyên markup/class/CSS/hiệu ứng của `E:\ichiE_Shop\ichiE_Shop_Design\*.html`, thay dữ liệu giả bằng dữ liệu thật.
- Đã làm: `_Layout` (chrome đầy đủ, Best Seller thật, giỏ AJAX), Home, Products, Detail, cart-drawer, Cart, Checkout, Success, Auth (double-slider gộp 1 trang), Community + Post (chống stored XSS), About, Contact (3 tab gọi 3 API thật), Profile/MyOrders/OrderDetail (+ API cập nhật hồ sơ, đổi mật khẩu); admin Dashboard/Products (modal CRUD)/Orders/Coupons/Blog/Hàng 2nd/Liên hệ; JS modal dùng chung, `_AdminPagination`.
- Kiểm chứng: từng trang so DOM với bản tĩnh, grep `style="` = 0, thử luồng ghi thật rồi dọn dữ liệu.

**PR #3 — 2026-09-24 — Danh mục, Nhà phân phối, Tài khoản** (`1c75081`)
- Đã làm: API ghi cho danh mục/NCC (`[Authorize(Roles="Admin,Staff")]`, slug/tên duy nhất, chặn xóa khi còn sản phẩm kể cả đã xóa mềm), `api/users` chỉ Admin (khóa thay xóa, không tự hạ quyền/tự khóa); 3 trang admin modal CRUD. Sửa lỗi gốc `UnitOfWork.Dispose` (`ObjectDisposedException`).
- Kiểm chứng: `CategorySupplierServiceTests` (12).

**PR #4 — 2026-09-24 — Doanh thu** (`d009b9d`)
- Đã làm: `api/revenue` (chỉ Admin) gom `GrandTotal` đơn `Completed` theo tháng tạo đơn, doanh thu dự kiến từ đơn Pending/Confirmed/Delivering, bảng tháng liên tục, `months` 1–24; trang Admin/Revenue.
- Kiểm chứng: `RevenueServiceTests` (6), đối chiếu số với DB.

**PR #5 — 2026-09-24 — Đăng nhập & hồ sơ admin** (`558c50c`)
- Đã làm: `/Admin/Login` riêng (chỉ Admin/Staff tạo được phiên, `returnUrl` chỉ nhận `/Admin/...` — chống open-redirect), Admin/Profile + đổi mật khẩu qua modal, dropdown topbar; tách `CookieSignInService` dùng chung cho 2 trang đăng nhập.

**PR #6 — 2026-09-28 — Tài khoản khách + Dashboard thật + Xuất CSV** (`2ea8cea`, `2e80774`, `1e55787`, `732182b`, `6120d5a` + 4 commit tài liệu)
- Đã làm: khách tự hủy đơn `Pending` (hoàn kho + lượt coupon, ghi lịch sử); sổ địa chỉ (tối đa 10, tự chọn mặc định), yêu thích (tim trên card qua `_CardQuick`), voucher khả dụng; `api/dashboard` + `api/dashboard/notifications`; Dashboard bám thiết kế gốc (4 thẻ, hiệu suất danh mục, đơn gần đây), chuông thông báo 4 loại việc chờ; nút "Xuất file" CSV ở 10 trang (UTF-8 BOM, dấu `;`, chống formula injection) qua `Application/Common/CsvBuilder` + `WebMvc/Services/AdminExport`. Tài liệu: rà khoảng trống theo 2 văn bản đề cương, lập lộ trình Sprint A–D (§7).
- Kiểm chứng: `OrderCancelTests` (7), `AddressWishlistCouponTests` (9), `DashboardServiceTests` (8), `CsvBuilderTests` (9); thử CSV có ô `=HYPERLINK(...)`.

**PR #7 — 2026-09-28 — Sprint A: vá bảo mật** (`148a27d`, `809b3ab`, `0f7e1cf`)
- Đã làm: R1 (xem đơn theo mã phải là chủ đơn/Staff/đúng SĐT, `OrderViewer`, mã đơn `ICE`+ngày+6 số ngẫu nhiên, `Checkout/Success` chỉ hiện đơn vừa đặt trong phiên), R12 (`UserId` đặt hàng lấy từ token), R2 (đánh giá: `[Authorize]` + đã mua & nhận + 1 lần/SP, `reviews/eligibility`), R3 (`WebApi/Auth/JwtKey.cs` — khóa từ user-secrets/`Jwt__Key`, từ chối khởi động nếu thiếu/ngắn/khóa cũ), R4 (cookie hết hạn cùng JWT, `Filters/ExpiredSessionFilter` đăng xuất khi API trả 401), R11 (CSRF cho đăng xuất), R9 (xóa file rác `0`).
- Kiểm chứng: `OrderAccessTests` (11), `ReviewServiceTests` (13), `JwtKeyStartupTests` (3), integration chủ/không chủ đơn; thử đổi khóa JWT giữa phiên để thấy tự đăng xuất.

**PR #8 — 2026-09-28 — B1 quên mật khẩu + D6 Việt hóa lỗi Identity** (`cdb805c`) — chi tiết §4.4
- File chính: `Application/DTOs/ForgotPasswordDto.cs`, `ResetPasswordDto.cs`, `Application/Interfaces/Services/IMailSender.cs`, `IAccountRecoveryService.cs`, `Services/Services/AccountRecoveryService.cs`, `Services/Mail/FileMailSender.cs`, `Services/Identity/VietnameseIdentityErrorDescriber.cs`, `WebApi/Controllers/AuthController.cs` (`forgot-password`, `reset-password`), MVC `AuthController.ForgotPassword/ResetPassword`, `ForgotPasswordVm`, `ResetPasswordVm`, `Views/Auth/Login.cshtml`.
- Kiểm chứng: `AccountRecoveryServiceTests` (15), `VietnameseIdentityErrorDescriberTests` (2), 4 integration (dùng `CapturingMailSender`); mở thư trong `mail-outbox/`, bấm liên kết, đổi mật khẩu, đăng nhập lại; mọi test dựng host gom vào `[Collection("Integration")]`.

**PR #9 — 2026-09-28 — B2 lọc sản phẩm phía server** (`4e4089c`) — chi tiết §4.5
- File chính: `Application/DTOs/ProductQueryParams.cs`, `ProductFacetsDto.cs`, `Services/Services/ProductService.cs` (`GetPagedAsync`, `GetFacetsAsync`), `WebApi/Controllers/ProductsController.cs` (`GET api/products/facets`), MVC `ProductsController` (`Index`, `Grid`, `LoadAsync`, `MapSort`, `PriceBucket`), `ProductFilterVm`, `Views/Products/_ProductGrid.cshtml`, `main.js` (`window.ichiSyncWishlistHearts`).
- Kiểm chứng: `ProductServiceTests` (13 lúc đó), 3 integration; thử lọc kết hợp + phân trang + quay lại trang 1 khi đổi lọc.

**PR #10 — 2026-09-29 — B3 phí vận chuyển** (`0cb8b41`) — chi tiết §4.6
- File chính: `Application/Common/ShippingMethods.cs`, `OrderService.CreateAsync`, MVC `CheckoutController` (`BuildTotalsAsync`, `ReRenderIndexAsync`), `Views/Checkout/Index.cshtml`, `Areas/Admin/Views/Orders/Detail.cshtml`.
- Kiểm chứng: `ShippingFeeTests` (16), 1 integration đặt hàng hỏa tốc; đặt đơn thật cả 2 phương thức rồi xóa đơn + hoàn kho.

**PR #11 — 2026-09-29 — B4 upload/quản lý ảnh sản phẩm** (`071ea5b`) — chi tiết §4.7
- File chính: `Application/Common/ImageUploadPolicy.cs`, `DTOs/ProductImageDto.cs`, `Interfaces/Services/IFileStorage.cs`, `Services/Storage/LocalFileStorage.cs`, `ProductService` (4 hàm ảnh), `WebApi/Controllers/ProductsController.cs` (`api/products/{id}/images` GET/POST, DELETE `{imageId}`, PUT `{imageId}/primary`), `WebApi/Program.cs` (`UseStaticFiles` + tạo `wwwroot/uploads`), MVC `ApiClient.PostFileAsync`, `Areas/Admin/Controllers/ProductsController.cs`, `_ProductForm.cshtml`, `WebMvc/Helpers/ImageUrl.cs` (+ 12 view đổi sang helper).
- Kiểm chứng: `ProductImageTests` (15), 3 integration (`FakeFileStorage`); tải ảnh thật, đặt ảnh chính, xóa, xem trên trang khách rồi xóa ảnh test.

**PR #12 — 2026-10-12 — Chỉnh giao diện theo yêu cầu chủ shop** (`a400aa4`) — chi tiết §4.8
- Yêu cầu của chủ shop: thêm giỏ chỉ tăng số, không tự mở giỏ; tìm kiếm giống SKT shop; logo to + hiệu ứng; đã đăng nhập thì bỏ icon người cạnh giỏ; bớt Best Seller để mục tài khoản hiện đủ; Sale đặt ngay dưới banner, dưới nữa là sản phẩm; khối cam kết/lối tắt/series dời sang trang Sản phẩm.
- File chính: `Views/Shared/_Layout.cshtml`, `Services/NavDataService.cs`, `Controllers/HomeController.cs`, `Models/HomeIndexVm.cs`, `Views/Home/Index.cshtml`, `Views/Products/_ShopHighlights.cshtml` (mới), `components.css`, `main.js` (`initSearch`, `flyToCart(btn)`), `test/.../ApiIntegrationTests.cs`.
- Kiểm chứng: bấm thêm giỏ (badge tăng, ngăn không mở), mở/đóng lớp phủ bằng nút/Esc/`/`, đăng nhập/đăng xuất xem icon, màn hình thấp xem mục tài khoản.

**PR #13 — 2026-10-12 — Tách layout thành component** (`ccf944b`) — chi tiết §4.9
- Câu hỏi của chủ shop: các trang con đã dùng layout chung, đã cắt component, đã kế thừa chưa; vì sao "Về chúng tôi"/"Liên hệ" không in đậm trên menu trái.
- Trả lời + làm: đã có kế thừa qua `_ViewStart` từ đầu; nay cắt thêm 5 partial khách + 3 partial admin + tách script admin ra `admin-layout.js`; sửa `activeIf` so cả controller lẫn action.
- Kiểm chứng: build 0 warning, duyệt lại các trang khách + admin, bấm từng mục menu trái để xem mục đang chọn sáng đúng; kiểm thanh bên vẫn dính khi cuộn (bẫy thứ tự anh em ở §4.9).

**PR #14 — 2026-10-12 — Bộ lọc kiểu Shopee** (`8602b5a`) — chi tiết §4.10
- Yêu cầu: "phần lọc nên tinh chỉnh hợp lý, lấy ý tưởng Shopee".
- File chính: `Views/Products/Index.cshtml` (viết lại), `ProductQueryParams.MinRating`, `ProductService` (`sort=bestseller`, lọc rating), MVC `ProductsController`, `ProductFilterVm`, `_ProductGrid.cshtml` (`data-page`, `data-total-pages`), CSS vùng `SHOP-BROWSE`.
- Kiểm chứng: +2 unit test (`ProductServiceTests` 13 → 15); thử từng nhóm lọc, chip "Đang lọc", Từ > Đến báo lỗi, ngăn lọc trên màn hình hẹp.

**PR #15 — 2026-10-12 — Cột lọc bên phải, lưới 3 cột, khối cam kết về trang chủ** (`47dd0a1`)
- Yêu cầu: khối cam kết/lối tắt/series để ở cuối trang chủ trên footer; lọc để bên phải; sản phẩm 3 cột.
- File chính: `Views/Shared/_ShopHighlights.cshtml` (chuyển từ `Views/Products/`), `HomeController` (nạp lại series), `HomeIndexVm.Series`, `Views/Home/Index.cshtml`, `Views/Products/Index.cshtml`, `components.css`.

**PR #16 — 2026-10-13 — Thêm giỏ báo đúng kết quả** (`9727ce3`)
- Bối cảnh: chủ shop báo "ấn thêm sản phẩm không được". Nguyên nhân chính là **2 server dev đã tắt** (trình duyệt báo `ERR_CONNECTION_REFUSED` — server do phiên Claude khởi động sẽ dừng khi phiên kết thúc), nhưng rà ra thêm 2 lỗi thật: (1) `enhance.js` báo "Đã thêm vào giỏ hàng" ngay khi bấm dù thêm thất bại; (2) token CSRF in sẵn trên trang bị cũ khi đăng nhập/đăng xuất ở tab khác → POST trả 400 và bị nuốt im lặng.
- File chính: `wwwroot/assets/js/main.js` (`postCart` thử lại 1 lần với token mới, `cartError()`, chặn bấm dồn bằng `data-busy`), `wwwroot/assets/js/enhance.js`, `Controllers/CartController.cs` (`Token`).
- Kiểm chứng trên trình duyệt: thêm giỏ bình thường (badge tăng, báo thành công); ghi đè mọi token trên trang thành chuỗi hỏng → POST đầu bị 400, tự lấy token mới, thêm được; giả lập mất mạng (chặn fetch /Cart/Add) → báo lỗi, nút không chuyển sang trạng thái đã thêm; dọn giỏ về 0. Đã kiểm lại cả luồng mua hàng (§4.11).

**PR #17 — 2026-10-14 — Tổng hợp bàn giao** (`fed402c`)
- Yêu cầu: "tổng hợp những việc bạn làm vô bản giao, chi tiết nhất". Viết lại §0, §2, bảng commit + bảng PR, nhật ký từng PR (§3.5), luồng mua hàng (§4.11), hướng dẫn làm tiếp B5 (§4.12), rủi ro R16–R20, bẫy 34–43. Lúc rà phát hiện các lỗi R16–R20 → làm tiếp ở PR #18.

**PR #18 — 2026-10-14 — Sửa toàn bộ lỗi đã phát hiện** (11 commit, `9f88ea8` → `3503bf0`) — chi tiết §4.13
- Yêu cầu: "lên kế hoạch sửa lỗi và sửa những lỗi đã phát hiện". Chủ dự án chọn làm hết: R14, R16–R20 + lỗi trang Giỏ (R21) + dọn dấu cách thừa ở dòng 1 `Home/Index.cshtml`. Trong lúc sửa và kiểm, tìm thêm 4 lỗi thật và sửa luôn: R22 (tab trang chủ), R23 (ảnh Cộng đồng), R24 (404 chưa port), R25 (đổi ảnh chính 500).
- Kiểm chứng: build 0/0 và 197/197 test trên **bản checkout sạch** của nhánh (không kèm code B5 chưa commit); `dotnet list package --vulnerable` sạch; kiểm trình duyệt từng lỗi; smoke test 14/15 trang khách (trừ "Đặt hàng thành công" — cần tạo đơn thật, trang này không dùng hàm nào đã xóa) + quét 6 trang admin (console không lỗi JS mới, không còn URL ảnh hỏng, không còn số tiền dấu phẩy); dọn giỏ, ảnh test, thư mục upload; không tạo đơn test.

**PR #19 → #21 — 2026-10-15 — Địa chỉ theo đơn vị hành chính mới** — chi tiết §4.14 (R26)
- Chủ shop báo: "chưa có địa chỉ mới ở Việt Nam" → 34 tỉnh/thành, bỏ quận/huyện; rồi "thêm danh sách phường/xã chọn theo tỉnh"; hỏi có API Google không → chọn tải một lần dữ liệu 34 tỉnh + 3.321 phường/xã thành file JSON trong dự án (không phụ thuộc dịch vụ ngoài lúc chạy).
- Kiểm chứng: lưu địa chỉ Vĩnh Long / Phường Phước Hậu, đặt mặc định, Thanh toán tự điền đúng; dọn dữ liệu thử.

**PR #22 — Sprint B5 Banner** — chi tiết §4.12
- Làm nốt 8 bước còn lại của §4.12 cũ: 2 view admin + mục menu, slider trang chủ đọc banner đang bật, siết link (`BannerLinks`), seed thêm banner 5–7 cho đủ 7 slide như thiết kế.
- Kiểm chứng: 218/218 test; trình duyệt — tạo banner tắt → không hiện, bật + thứ tự 0 → lên đầu slider, link `javascript:` bị chặn, xóa → xóa cả file.

**PR #23 — Sprint B6** — chi tiết §4.15 · 229/229 test; kiểm trên trình duyệt với đơn thử rồi xóa.

**PR #24 — Sprint B7** — chi tiết §4.16 · 233/233 test; đối chiếu số liệu trên SQL Server thật.

**PR #25 — Biến thể sản phẩm + Hàng cũ** — chi tiết §4.17
- Chủ shop hỏi: "sản phẩm chưa có màu, cùng một sản phẩm có bản Limited và bản thường thì sao", "hàng mới và hàng cũ nữa" → chọn: biến thể **Màu × Phiên bản** cho hàng mới, **gộp Chợ 2nd** làm "hàng cũ" (mỗi món ký gửi là một lựa chọn riêng), làm **sau** B5–B7.
- Kiểm chứng: 251/251 test; trình duyệt toàn luồng chọn biến thể → giỏ → đặt → trừ kho đúng biến thể → hủy → hoàn kho; món 2nd Sold → Selling khi hủy; xóa đơn thử.

**PR #26 — Sprint C1** — chi tiết §4.18 · 255/255 test.

**PR #27 — Sprint C2 + C3** — chi tiết §4.19 · 262/262 test; thử khóa tài khoản khi đang đăng nhập ở phiên khác → bị đẩy ra ngay.

**PR #28 — Sprint C4 Kho hàng** — chi tiết §4.20 · 267/267 test; xóa phiếu thử, trả tồn kho.

**PR #29 — Giờ Việt Nam + R15** — chi tiết §4.21 · 272/272 test; gửi ký gửi 2 ảnh + bài viết 1 ảnh từ `/Home/Contact`, admin xem đủ ảnh; xóa dữ liệu và file thử.

**PR #30 — Sprint D3 responsive** — chi tiết §4.22.

**PR #31 — Sprint D4 triển khai + sao lưu** — chi tiết §4.23 · chạy thử sao lưu → khôi phục sang tên mới → đối chiếu số liệu → khôi phục ảnh từ .zip; xóa DB/file thử.

**PR #32 — Sprint D1/D2/D5 + R27** — chi tiết §4.24 · vòng kiểm thử hồi quy cuối trên trình duyệt (52 ca, 1 lỗi phát hiện và sửa ngay: R27); xóa 2 đơn thử, trả kho.

---

## 4. Ghi chú kỹ thuật theo khu vực

### 4.1 Trang khách
- Đổi id của form nếu main.js có hàm mock hijack submit (`#contactForm`→`#contactGeneralForm`, `#articleForm`→`#communityArticleForm`, `#sellForm`→`#contactSellForm`) — **giữ nguyên** mọi `name=` của input.
- Giữ nguyên `initContactTabs()`, `initProfileAccount()`, `initOrderHistoryTabs()` (dựa class/data-attribute, không đụng data giả).
- Pattern AJAX chung: controller trả `Json(new { success, message })`; CSRF bằng `@Html.AntiForgeryToken()` render tay trong từng `<form>`; fetch `application/x-www-form-urlencoded` + `X-Requested-With: XMLHttpRequest`.
- Upload ảnh ở form cộng đồng (`#articlePhotos`/`#sellPhotos`) — backend **chưa có** endpoint upload cho bài viết/ký gửi → chỉ đếm ảnh, không gửi server. Hạ tầng upload đã có từ B4 (`IFileStorage`, `ImageUploadPolicy`) nhưng chưa nối vào 2 form này (R15).
- **CSS trùng tên:** bản MVC chạy thật là `ichiE_Shop_API\...\WebMvc\wwwroot\assets\`. Bản thiết kế (`E:\ichiE_Shop\ichiE_Shop_Design\assets\`, dời từ thư mục gốc 14/12/2026) thuộc workstream web tĩnh, chưa commit — **chỉ sửa và commit bản `wwwroot`**.
- **Không bịa dữ liệu, kể cả bố cục:** bỏ khối không có dữ liệu thật và sửa lưới CSS cho khớp (vd `.account-hero--dashboard{grid-template-columns:1fr}` khi bỏ khối điểm thưởng).
- **Ranh giới thêm API (đã cập nhật):** nếu **đề cương yêu cầu** và Entity đã có sẵn → dựng đủ Service/DTO/Controller + test (như Wishlist/Address/hủy đơn đã làm). Không dựng subsystem **ngoài đề cương** (loyalty, coupon theo khách…).
- Sau `location.reload()` ở Profile, tab đang mở được giữ qua `#hash` (main.js chỉ chuyển tab bằng click → mở lại ở sự kiện `load`).

### 4.2 Tài khoản khách (hủy đơn / sổ địa chỉ / yêu thích / voucher)
- **Tự hủy đơn:** `PUT api/orders/{code}/cancel` (Authorize) — chỉ đơn của chính mình (khác chủ/không tồn tại đều 404) và còn `Pending`; hoàn `StockQuantity`/`SoldCount` + lượt dùng coupon, ghi lịch sử. Admin hủy (`UpdateStatusAsync` → `Cancelled`) cũng hoàn kho; **đơn đã hủy không mở lại được**; tên trạng thái chuẩn hóa hoa/thường. Đơn khách vãng lai (không `UserId`) phải liên hệ shop.
- **Sổ địa chỉ:** `api/addresses` — tối đa 10; địa chỉ đầu tiên tự là mặc định; xóa mặc định → địa chỉ mới nhất còn lại lên thay. Entity không có cột "nhãn" (Nhà riêng/Văn phòng) → thẻ hiện tên người nhận. Tỉnh/Quận dùng cùng danh sách 4 giá trị như Checkout.
- **Yêu thích:** `api/wishlist` (`GET`, `GET ids`, `PUT {productId}` idempotent, `DELETE`), bỏ sản phẩm đã xóa mềm. Tim `.js-wish` qua partial `Shared/_CardQuick.cshtml` trên card Home/Products/Detail; `main.js initWishlist` đồng bộ `/Wishlist/Ids` + `/Wishlist/Toggle`; khách chưa đăng nhập → chuyển trang đăng nhập. `Controllers/WishlistController` (MVC) **cố ý không `[Authorize]`** để fetch nhận JSON `needLogin` thay vì HTML trang login.
- **Voucher khả dụng:** `GET api/coupons/available` (Authorize) — Active, chưa hết hạn, còn lượt; DTO gọn không lộ `UsedCount/UsageLimit`. Không có coupon gán riêng theo khách.

### 4.3 Admin
- **Dashboard (`api/dashboard`, Admin/Staff):** một lời gọi duy nhất trả về mọi số liệu. *Doanh thu tháng* = tổng đơn `Completed` của tháng hiện tại (dùng lại `RevenueService`), **chỉ Admin thấy** — Staff nhận `null` và thẻ bị ẩn (Staff còn 3 thẻ). *Đơn hàng mới* = đơn `Pending` (kèm "N đơn tạo hôm nay", theo ngày UTC). *Sản phẩm còn bán* = tồn kho > 0 (kèm "N mẫu sắp hết", ngưỡng `DashboardService.LowStockThreshold = 5`). *Khách hàng* = số tài khoản role `Customer` (kèm "+N trong 30 ngày"). *Hiệu suất danh mục* = % đơn (trừ đơn hủy) có chứa ít nhất một sản phẩm của danh mục → tổng các % có thể vượt 100 (đúng ý thiết kế: 72+54+46+33); thanh tiến trình đặt độ rộng bằng JS từ `data-progress` (không inline style). *Đơn gần đây* = 5 đơn mới nhất mọi trạng thái. Đã đối chiếu các số với DB thật.
- **Chuông thông báo (topbar):** `GET api/dashboard/notifications` (nhẹ) qua `Admin/Notifications/Summary`; chuông + chấm đỏ + menu 4 dòng: đơn `Pending`, liên hệ `New`, bài blog `Pending`, hàng 2nd `PendingPricing`, mỗi dòng dẫn tới danh sách đã lọc sẵn. JS trong `_AdminLayout` (một menu mở tại một thời điểm, cùng với menu hồ sơ). Lỗi mạng thì chuông giữ trạng thái ẩn, không chặn trang.
- **Nút "Xuất file":** ở 10 trang quản lý (Sản phẩm, Đơn hàng, Coupon, Blog, Hàng 2nd, Liên hệ, Danh mục, Nhà phân phối, Tài khoản, Doanh thu) — xuất **đúng bộ lọc đang áp dụng**, lấy toàn bộ các trang (API tối đa 100 dòng/trang, trần 20.000 dòng). Không có ở Dashboard/Hồ sơ/Đăng nhập (không phải danh sách). Logic chung: `Application/Common/CsvBuilder` (định dạng) + `WebMvc/Services/AdminExport` (lấy dữ liệu + trả file); mỗi controller chỉ thêm 1 action `Export`. **Định dạng:** UTF-8 có BOM, phân tách bằng **dấu chấm phẩy** (Excel máy đặt vùng Việt Nam mở đúng cột; Excel vùng Mỹ sẽ dồn 1 cột — dùng Data → Text to Columns hoặc Google Sheets), số không có dấu phân cách nghìn. **Chống CSV/formula injection:** ô văn bản bắt đầu bằng `= + - @` được thêm `'` phía trước (đã test end-to-end với liên hệ có tên `=HYPERLINK(...)`). Action Export thừa hưởng phân quyền của controller (Tài khoản/Doanh thu chỉ Admin).
- **Chỗ còn lệch thiết kế admin:** không còn. Đã bỏ có chủ ý các khối không có dữ liệu thật (điểm thưởng, "Hoạt động gần đây", "Cài đặt nhanh", số liệu giả) — xem bảng §3.3.
- **Đăng nhập admin:** `/Admin/**` chưa đăng nhập → `/Admin/Login?returnUrl=…`; đăng nhập nhưng không phải Admin/Staff → `/Admin/Login?denied=1` (Program.cs `OnRedirectToLogin`/`OnRedirectToAccessDenied`). Đăng xuất: `POST /Auth/Logout`.
- **Doanh thu (`api/revenue`, chỉ Admin):** doanh thu = tổng `GrandTotal` đơn `Completed` gom theo **tháng tạo đơn** (chưa có ngày hoàn tất riêng); doanh thu dự kiến = đơn `Pending/Confirmed/Delivering`; bảng liên tục theo tháng; `months` 1–24.
- **Danh mục / NCC / Tài khoản:** API ghi `[Authorize(Roles="Admin,Staff")]`; slug danh mục/tên NCC duy nhất; chặn xóa khi còn sản phẩm (kể cả xóa mềm — `IgnoreQueryFilters`) hoặc còn danh mục con; trạng thái NCC 4 giá trị khớp seed. `api/users` **chỉ Admin**: không xóa (khóa thay xóa), không sửa email/mật khẩu, không tự hạ quyền/tự khóa.
- **Sửa lỗi gốc `UnitOfWork.Dispose`:** trước đây dispose DbContext qua getter tạo lười → request lỗi *trước khi chạm DB* dựng context từ scope đã hủy → `ObjectDisposedException`. Nay chỉ dispose transaction.

**Pattern modal CRUD — tái dùng cho mọi CRUD admin mới (Banner, Brand, Series…):**
- `AdminBaseController` có `IsAjax()`, `FirstModelError()`.
- GET Create/Edit: `IsAjax() ? PartialView("_XxxForm", vm) : View(vm)` — gom vào helper `FormResult(vm)` như `CouponsController`.
- POST: `!ModelState.IsValid` → trả lại `PartialView` (giữ dữ liệu + lỗi); thành công → `IsAjax() ? Json(new { success = true }) : RedirectToAction(...)`.
- Partial `_XxxForm.cshtml` tự chứa `<form>` + `@Html.AntiForgeryToken()` + nút Lưu/Hủy (`<a asp-action="Index" data-close-modal>`); Create/Edit.cshtml chỉ còn `<partial>`.
- JS modal đã nằm trong `_AdminLayout.cshtml`: chỉ cần đặt `data-modal-url`/`data-modal-title` lên nút.
- Phân trang: `@await Html.PartialAsync("_AdminPagination", (Model.Page, Model.TotalPages, Model.TotalItems), new ViewDataDictionary(ViewData) { { "Unit", "…" } })`.
- Validation: dùng đúng class `admin-form-error`/`field-validation-error` (CSS đã ẩn `-valid`).

### 4.4 Quên / đặt lại mật khẩu (B1)

- **Luồng:** `auth.html` › "Quên mật khẩu" › `POST /Auth/ForgotPassword` (AJAX) › `POST api/auth/forgot-password` › `AccountRecoveryService` tạo token Identity (`GeneratePasswordResetTokenAsync`) › `IMailSender` gửi thư › khách bấm liên kết `http://…/Auth/ResetPassword?email=…&token=…#forgot` › MVC dựng lại `Login.cshtml` với **form đặt mật khẩu mới thế chỗ form quên mật khẩu** (cùng class `auth-view auth-view--forgot`, không có CSS/JS mới) › `POST /Auth/ResetPassword` › `POST api/auth/reset-password` › về `/Auth/Login#login`.
- **Email giả lập:** `FileMailSender` ghi mỗi thư thành một file `.html` trong `Email:OutboxPath` (mặc định `mail-outbox`, tính từ thư mục chạy của WebApi, tức `src/IchiEShop.WebApi/mail-outbox/`; đã `.gitignore`). Mở file bằng trình duyệt rồi bấm nút trong thư. Muốn gửi thật: viết một `IMailSender` dùng SMTP và đổi một dòng đăng ký trong `ServiceCollectionExtensions.AddIchiEShopServices` (chờ quyết định §8.3).
- **Cấu hình:** `App:PublicUrl` (mặc định `http://localhost:5200`, **bắt buộc** — thiếu thì API báo lỗi với mọi email); `Email:OutboxPath`. Hạn token = `AccountRecoveryService.TokenLifetime` (60 phút, dùng chung cho cấu hình Identity và câu chữ trong thư); chờ gửi lại = `ResendCooldown` (60 giây, lưu trong `IMemoryCache` nên mất khi khởi động lại và không chia sẻ giữa nhiều instance).
- **Đặt lại thành công** còn gỡ khóa "đăng nhập sai nhiều lần" của tài khoản (người dùng vừa chứng minh sở hữu email). Mật khẩu yếu bị từ chối **mà không đốt liên kết** (nhập lại với cùng liên kết được).
- **Không làm:** đặt lại mật khẩu **không** vô hiệu JWT đang lưu hành (R6/R13); chưa giới hạn tần suất theo IP.
- **D6 (làm kèm):** `Services/Identity/VietnameseIdentityErrorDescriber` (đăng ký bằng `.AddErrorDescriber<…>()`) — giữ nguyên `Code`, dịch `Description`; có test phản chiếu buộc phải dịch mọi lỗi mới nếu bản Identity sau này thêm. Lưu ý: ô nhập mật khẩu của thiết kế ghi "Tối thiểu 6 ký tự" nhưng chính sách Identity còn đòi chữ hoa + chữ số + ký tự đặc biệt — thông báo lỗi giờ nói rõ thiếu gì; chưa đổi placeholder vì đó là chữ của thiết kế gốc.

### 4.5 Lọc/sort/phân trang sản phẩm phía server (B2)

- **Vấn đề cũ (R10):** `Products/Index` gọi `api/products?pageSize=100` một lần, server-render cả trăm card vào DOM rồi JS ẩn/hiện bằng `data-*` — đúng với ≤100 sản phẩm, sai khi vượt quá.
- **Giờ:** `ProductQueryParams` (API) có thêm `BrandId`, `SeriesId`, `Status`, `Grade`, `Scale`, `MinPrice`, `MaxPrice`; `ProductService.GetPagedAsync` lọc/sắp thật trên EF Core (giá lọc/so sánh dùng **giá hiệu lực** `SalePrice ?? Price`, giống hiển thị trên card). Thêm `sort=rating` (giảm dần theo `Rating`, hòa thì theo `ReviewCount`).
- **Dropdown Grade/Scale** không thể lấy từ trang hiện tại nữa (chỉ còn 6 sản phẩm/trang) → `GET api/products/facets` trả `Distinct` toàn bộ danh mục (không tính sản phẩm đã xóa mềm).
- **Giữ cảm giác lọc tức thì** (đúng như thiết kế) mà không tải hết dữ liệu: `Views/Products/_ProductGrid.cshtml` tách riêng lưới + phân trang; `ProductsController.Grid` (mới, `GET /Products/Grid`) trả `PartialView` này. `Index.cshtml` render lần đầu bằng chính partial đó, các lần đổi lọc sau gọi `fetch('/Products/Grid?...')` rồi thay `#catalogGrid`/`#productPagination` bằng `outerHTML`-swap (không dùng `innerHTML` để giữ nguyên thuộc tính `id`).
- **3 khoảng giá cố định** của `#productPrice` (dưới 500k / 500k–1.5tr / trên 1.5tr) được `ProductsController.PriceBucket()` quy sang `minPrice`/`maxPrice` — API không biết khái niệm "khoảng giá", chỉ nhận số.
- **`?grade=dx` từ link trang chủ** (chữ thường) so khớp không phân biệt hoa/thường cả ở `ProductService` (SQL `UPPER()`) lẫn lúc chọn `<option selected>` trên server.
- **Nút "Thêm giỏ"/tim yêu thích vẫn hoạt động** sau khi lưới bị thay bằng AJAX vì cả hai đều là `document.addEventListener('click', …)` (ủy quyền sự kiện ở `main.js`) — không bind trực tiếp lên từng nút nên không "chết" khi DOM được thay. Riêng việc **tô sẵn trái tim đã yêu thích** thì KHÔNG tự nhiên đúng cho card mới (chỉ chạy 1 lần lúc tải trang) → tách `initWishlist()` thành `syncWishlistHearts(scope)` và export `window.ichiSyncWishlistHearts`, gọi lại sau mỗi lần thay lưới.
- **Nút phân trang** cũng bị thay nguyên khối mỗi lần lọc → nghe click ở `#productsCatalogSection` (phần tử **không bao giờ bị thay**) bằng ủy quyền sự kiện, không bind trực tiếp lên `#productPagination`.
- Trang Admin/Products **không đụng tới** (controller/API riêng, `ProductQueryParams` chỉ thêm field tùy chọn — không phá tương thích ngược); đã kiểm tay không lỗi.

### 4.6 Phí vận chuyển theo phương thức (B3)

- **Thiết kế chỉ có 2 phương thức** (không phải 3 như ghi nhầm ở bản trước của tài liệu này): "Giao hàng tiêu chuẩn" (30.000đ, 3-5 ngày) và "Giao hàng hỏa tốc" (55.000đ, 2-4 giờ nội thành) — `#shippingOptions` trong `checkout.html`/`Views/Checkout/Index.cshtml`.
- **`Application/Common/ShippingMethods`** là nguồn chân lý duy nhất cho tên phương thức + công thức tính phí — dùng được ở cả `IchiEShop.Services.Services.OrderService` (tính phí THẬT lúc đặt hàng) lẫn `IchiEShop.WebMvc.Controllers.CheckoutController` (xem trước ở MVC) vì `WebMvc` đã tham chiếu thẳng `Application` (không cần qua `Services`).
- **Quy tắc:** miễn phí ship (đơn ≥ 500.000đ) **chỉ áp dụng cho giao hàng tiêu chuẩn**; hỏa tốc là dịch vụ trả thêm để giao nhanh nên luôn tính phí đủ 55.000đ dù đơn lớn cỡ nào. Phương thức rỗng/không nhận diện được → coi như tiêu chuẩn (an toàn, không tính nhầm phí cao hơn).
- **`CheckoutController`** thêm `BuildTotalsAsync`/`ReRenderIndexAsync` dùng chung cho GET Index và cho các nhánh POST `Place` thất bại (validation hoặc API từ chối) — trước đây khi `Place` thất bại, trang render lại với `ViewBag.ShippingFee/Discount/Total` **không được set** nên hiện "0đ" sai; nay dùng đúng phương thức khách vừa chọn.
- **Xem trước tức thì phía client:** đổi phương thức vận chuyển cập nhật ngay `#checkoutShippingReal`/`#checkoutTotalReal` bằng JS (đọc `data-fee`/`data-freeship` trên nút + `data-subtotal`/`data-discount` trên `#checkoutSummary`) — công thức JS **phải khớp tay** với `ShippingMethods.CalculateFee` (có ghi chú trong code); server vẫn tính lại toàn bộ khi đặt hàng thật nên JS sai chỉ làm lệch số xem trước, không mất tiền.
- **Định dạng tiền tệ:** JS dùng `toLocaleString('vi-VN')` (dấu chấm phân cách hàng nghìn) trong khi Razor `ToString("N0")` phía server dùng văn hóa mặc định của máy (thường ra dấu phẩy) vì dự án **chưa cấu hình `CultureInfo`/`RequestLocalization`** — cùng kiểu lệch đã có sẵn ở `Views/Cart/Index.cshtml`, không phải lỗi mới của B3. Đã thêm R14 ở §5, chưa sửa (sửa đúng cách cần cấu hình culture cho toàn site, ngoài phạm vi B3).

### 4.7 Upload & quản lý ảnh sản phẩm (B4)

- **Vì sao ảnh tải lên phải là URL TUYỆT ĐỐI:** Web API (:5100) và WebMvc (:5200) là hai origin khác nhau và không dùng chung `wwwroot`. Ảnh seed là đường dẫn tương đối phục vụ từ `WebMvc/wwwroot`; ảnh admin tải lên (Sprint B4) được ghi vào `WebApi/wwwroot/uploads/products/{productId}/` và Web API tự phục vụ qua `app.UseStaticFiles()` — nên `ProductImage.ImageUrl` cho ảnh mới là URL tuyệt đối kèm host (`App:SelfUrl`, mặc định `http://localhost:5100`). `<img>` hiển thị URL khác origin bình thường, **không cần CORS** (CORS chỉ chặn `fetch`/XHR, không chặn thẻ ảnh).
- **`IFileStorage`** (Application) + **`LocalFileStorage`** (Services) là lớp duy nhất chạm ổ đĩa — `ProductService` gọi qua interface này nên có thể thay bằng S3/Azure Blob sau này mà không sửa nghiệp vụ. `Delete()` tự chặn path traversal (chỉ xóa file thật sự nằm trong `uploads/`) và bỏ qua URL không phải do chính nó quản lý (ảnh seed) — không bao giờ lỡ tay xóa nhầm ảnh thiết kế.
- **`ImageUploadPolicy`** (Application/Common): chỉ nhận `image/jpeg|png|webp`, tối đa 5MB — validate ở tầng Service (ném `BusinessException` → 400 qua `GlobalExceptionMiddleware`, giống mọi lỗi nghiệp vụ khác trong dự án), không phải ở Controller.
- **Ảnh đầu tiên của sản phẩm tự động là ảnh chính**; xóa ảnh chính thì ảnh còn lại có `Position` nhỏ nhất được tự đôn lên — sản phẩm còn ảnh không bao giờ bị "không có ảnh chính".
- **`ImageUrl.Resolve`** (`WebMvc/Helpers/ImageUrl.cs`, có trong `@using` mặc định của cả `Views/_ViewImports.cshtml` và `Areas/Admin/Views/_ViewImports.cshtml`): nhận diện `http(s)://` thì giữ nguyên, còn lại coi là tương đối và thêm `/`. **12 view** trước đó tự làm việc này bằng tay (`u.TrimStart('/')`, `"/" + u`…) — cách cũ biến URL tuyệt đối thành `"/http://…"` sai, đã thay hết bằng helper dùng chung (Products/Detail, Products/_ProductGrid, Home/Index, Cart/Index, Checkout/Index, Account/OrderDetail, Community/Index, Community/Post, Shared/_Layout, Admin/Orders/Detail, Admin/Products/Index, Admin/Products/_ProductForm).
- **Modal Sửa sản phẩm dùng hạ tầng modal-CRUD chung** (`_AdminLayout.cshtml`) nhưng ảnh KHÔNG đi qua submit của `#productForm` — script inline chèn qua `innerHTML` không tự chạy, nên toàn bộ JS xử lý tải lên/xóa/đặt ảnh chính nằm trong `_AdminLayout.cshtml` (ủy quyền sự kiện trên `#adminModalBody`, giống cách bell thông báo/dropdown đã làm), gọi 3 action mới của `Areas/Admin/Controllers/ProductsController` (`UploadImage`/`DeleteImage`/`SetPrimaryImage`) rồi nạp lại đúng form đang mở qua `modalBody.dataset.currentUrl`.
- **`ApiClient.PostFileAsync`** (mới): MVC không lưu file trực tiếp — chỉ chuyển tiếp `multipart/form-data` cho API xử lý, đúng nguyên tắc mọi ghi dữ liệu đi qua API.
- **Sản phẩm mới tạo (chưa có Id) không thêm được ảnh** — modal hiện "Lưu sản phẩm trước", đúng UX chuẩn (ảnh cần gắn vào một `ProductId` đã tồn tại). Sau khi lưu, mở lại modal Sửa để thêm ảnh.
- **Test tích hợp không ghi file thật:** `ApiTestFactory` thay `IFileStorage` bằng `FakeFileStorage` (cùng cách đã làm với `IMailSender`/`CapturingMailSender` ở B1) — test không đụng `wwwroot/uploads` thật trên máy chạy test.

### 4.8 Chỉnh giao diện theo yêu cầu chủ shop (2026-10-12)

Chủ dự án yêu cầu trực tiếp (ngoại lệ có chủ đích so với nguyên tắc "bê nguyên thiết kế" — đây là thay đổi do chủ shop quyết):
- **Thêm vào giỏ không tự mở ngăn giỏ hàng** — chỉ sao bay + nảy icon + tăng số (`main.js`: `flyToCart(btn)` không còn truyền `openCart`).
- **Thêm giỏ báo đúng kết quả (2026-10-13):** trước đây `enhance.js` bắn thông báo "Đã thêm vào giỏ hàng" ngay khi bấm, còn `postCart` nuốt lỗi → server tắt/token hỏng thì khách thấy báo "đã thêm" mà giỏ không đổi. Giờ `main.js` chỉ báo thành công khi server xác nhận, thất bại thì báo lỗi; gặp 400 (token CSRF trên trang đã cũ, vd đăng nhập ở tab khác) thì tự xin token mới qua `GET /Cart/Token` và thử lại 1 lần. **Bẫy khi vá JS bằng `String.replace`:** `$$` trong chuỗi thay thế bị hiểu là một dấu `$` — dùng hàm thay thế hoặc kiểm lại kết quả.
- **Tìm kiếm kiểu SKT shop:** ô tìm ở header thành nút mở lớp phủ `#searchOverlay` trượt từ trên xuống (nền mờ, ô nhập lớn, gợi ý + danh mục hiện lần lượt, nút X xoay; đóng bằng X / nền / Esc; phím `/` mở nhanh). Mọi phần tử có `data-open-search` đều mở được; mobile có thêm nút kính lúp ở header (trước đây mobile không có tìm kiếm). Bỏ `.search-suggest` cũ.
- **Logo to hơn + hiệu ứng** (lơ lửng, vệt sáng quét, nảy khi rê chuột) — phóng bằng `transform: scale` nên **không đổi chiều cao header** (các offset sticky phía dưới giữ nguyên).
- **Đã đăng nhập thì ẩn icon người ở header** (mục tài khoản nằm ở cuối thanh bên); chưa đăng nhập vẫn hiện để vào trang đăng nhập.
- **Best Seller ở thanh bên còn 3 sản phẩm** (`NavDataService`), màn hình thấp tự bớt dần bằng media query `max-height` để mục Tài khoản luôn nằm trong màn hình.
- **Trang chủ:** banner → Sale trong ngày → Hàng mới & Pre-order → thương hiệu. Khối cam kết dịch vụ + 3 lối tắt + "Mua theo series" **chuyển sang đầu trang Sản phẩm** (`Views/Products/_ShopHighlights.cshtml`); series giờ lọc thật bằng `?seriesId=` (trước là tìm theo tên), lối tắt Pre-order dùng `status=PreOrder`. *(Cùng ngày chủ shop đổi ý: khối này về cuối trang chủ ở PR #15 — xem §4.10. Comment ở dòng 29 `Views/Home/Index.cshtml` vẫn ghi "đã chuyển sang trang Sản phẩm" — đã cũ, sửa khi làm B5.)*
- **Link CSS có `asp-append-version`** — trước đó trình duyệt giữ CSS cũ trong cache sau khi sửa.
- Sửa test `ValidateCoupon_ActiveCoupon_ReturnsDiscount`: tự tạo mã riêng thay vì dùng mã seed `GUNDAM15` (hết hạn 30/09/2026 → test đỏ chỉ vì qua ngày). **Lưu ý dữ liệu seed:** `GUNDAM15`, `PREORDER5`, `FREESHIP` đã hết hạn; `ICHIE2024` hết hạn 31/12/2026 — demo mã giảm giá cần gia hạn trong admin.
- ~~**Đang dở (chưa commit):** B5 Banner~~ — đã xong ở PR #22 (§4.12).

### 4.9 Layout & component (2026-10-12)

- **Kế thừa layout:** `Views/_ViewStart.cshtml` gán `_Layout` cho mọi trang khách, `Areas/Admin/Views/_ViewStart.cshtml` gán `_AdminLayout` cho mọi trang quản trị. Chỉ 2 trang cố ý `Layout = null` vì thiết kế có khung riêng: `Auth/Login` và `Admin/Login`.
- **`_Layout` đã tách component** (trước là 1 file 244 dòng, giờ 47 dòng chỉ còn khung): `_SiteHeader` (thanh thông báo + brand bar), `_NavRail` (menu trái, Best Seller, khối tài khoản), `_SiteFooter`, `_CartDrawer` (kèm token CSRF cho AJAX giỏ hàng), `_SearchOverlay` — đều ở `Views/Shared`. Mỗi partial tự `@inject` service và tự tính biến của mình (không truyền qua layout).
- **`_AdminLayout` đã tách component** (411 → 66 dòng): `_AdminSidebar`, `_AdminTopbar`, `_AdminModal`; script nội tuyến ~200 dòng chuyển thành file tĩnh `wwwroot/assets/js/admin/admin-layout.js` (có `asp-append-version`).
- **Sửa lỗi menu trái:** "Về chúng tôi" và "Liên hệ" không bao giờ sáng, còn "Trang chủ" sáng nhầm — vì cả ba đều thuộc `HomeController` mà code chỉ so controller. `_NavRail` giờ so cả controller lẫn action (`activeIf("Home", "About")`).
- **Ràng buộc thứ tự trong `_Layout`:** `.rail-backdrop` phải nằm ngay sau header và ngay trước `.layout` — CSS dùng bộ chọn anh em kề nhau (`.brand-bar.is-scrolled + .rail-backdrop + .layout > .nav-rail`). Lớp phủ tìm kiếm từng bị chèn vào giữa (PR #12) làm bộ chọn này mất tác dụng; đã chuyển `_SearchOverlay` xuống cuối trang.
- **Chưa tách:** thẻ sản phẩm (product card) còn lặp ở `Home/Index` (2 kiểu), `Products/_ProductGrid`, `Cart/Index` — các bản hơi khác nhau về dòng mô tả/giá nên gộp lại sẽ đổi nhẹ giao diện, cần chủ dự án đồng ý trước.

### 4.10 Bộ lọc trang Sản phẩm kiểu Shopee (2026-10-12, theo yêu cầu chủ shop)

- **Bố cục:** cột "Bộ lọc tìm kiếm" (`.shop-filter`, dính khi cuộn; PR #14 đặt bên trái, **PR #15 chuyển sang phải**) + thanh "Sắp xếp theo" (`.shop-sortbar`) + thẻ "Đang lọc" (`#activeFilters`, bấm × để bỏ từng điều kiện) + lưới sản phẩm. Thay hẳn thẻ lọc ngang cũ (`.product-filter-card` — CSS còn đó nhưng không dùng nữa).
- **Nhóm lọc:** danh mục, thương hiệu, series (danh sách > 5 mục thu gọn, có nút "Thêm"), khoảng giá (ô Từ–Đến + "Áp dụng" + 3 khoảng gợi ý; Từ > Đến thì báo lỗi), đánh giá ("từ N sao trở lên"), tình trạng, grade, tỉ lệ, "Xóa tất cả". Mỗi nhóm chọn **một** giá trị (API nhận một giá trị/nhóm); bấm lại ô đang chọn để bỏ.
- **Sắp xếp:** Mới nhất · Bán chạy · Đánh giá cao · Giá (thấp→cao / cao→thấp); bên phải có số kết quả và chuyển trang nhanh `1/4 ‹ ›`.
- **API mới:** `ProductQueryParams.MinRating` (lọc `Rating >= N`) và `sort=bestseller` (theo `SoldCount` giảm dần). MVC: `ProductFilterVm.MinPrice/MaxPrice/MinRating`; liên kết cũ `?price=under-500…` vẫn chạy (quy về ô Từ–Đến).
- **12 sản phẩm/trang** (trước là 6) vì cột lọc cao; PR #14 cho lưới tự chia cột (`auto-fill`), **PR #15 cố định 3 cột** (12 chia hết cho 3 → trang đầy đủ 4 hàng).
- **Màn hình < 1200px:** cột lọc thành ngăn trượt (PR #14 từ trái, PR #15 từ phải), mở bằng nút "Bộ lọc" ở thanh sắp xếp.
- **Bẫy:** khối bọc `#shopBrowse` phải là `<div>`, không phải `<section>` — `main.js` tự gắn AOS (có `transform`) cho mọi `.main > section`, mà phần tử có transform trở thành khung chứa của `position:fixed` → ngăn lọc trượt bị lệch và không ẩn được.
- **Kiểm thử trên trình duyệt ẩn:** transition CSS không chạy khi pane không hiển thị (đo `getBoundingClientRect` ra vị trí cũ) — tắt transition tạm thời rồi mới đo.
- **Chỉnh lại cùng ngày (chủ shop):** cột lọc chuyển sang **bên phải** (thứ tự hiển thị do CSS grid quyết định, DOM vẫn để cột lọc trước), lưới sản phẩm cố định **3 cột** (màn hình < 768px còn 2 cột), ngăn lọc trên màn hình hẹp trượt từ phải. Khối cam kết / lối tắt / "Mua theo series" rời trang Sản phẩm, về **cuối trang chủ ngay trên footer** — partial chuyển thành `Views/Shared/_ShopHighlights.cshtml`. Trang chủ giờ: banner → Sale trong ngày → Hàng mới & Pre-order → thương hiệu → khối này.

### 4.11 Luồng mua hàng end-to-end (đã kiểm lại 2026-10-13)

Chủ shop hỏi "phần sản phẩm (thêm sản phẩm, tính tiền theo số lượng, nhập thông tin thanh toán) xong chưa". **Đã xong và chạy thật từ PR #2** (các sprint sau bổ sung phí ship, voucher, sổ địa chỉ); lần đó bấm không được là vì server dev đã tắt (xem §9 bẫy #34). Toàn bộ luồng:

| Bước | Giao diện | MVC | API / Service | Ghi chú |
|---|---|---|---|---|
| 1. Thêm vào giỏ | nút `.js-add` trên card (Home, Products, Detail, gợi ý ở Cart), `.js-detail-add` + ô số lượng ở Detail | `POST /Cart/Add` (AJAX, CSRF) | — (giỏ lưu trong **Session** MVC, khóa `cart`, qua `Services/CartService`) | sao bay vào giỏ + badge tăng, **không** mở ngăn giỏ; chỉ báo "Đã thêm" khi server trả 200 (PR #16) |
| 2. Xem/sửa giỏ | ngăn giỏ `_CartDrawer` (bấm icon giỏ) hoặc trang `/Cart` | `GET /Cart/Summary` (JSON), `POST /Cart/Update`, `POST /Cart/Remove` | giá/tên/ảnh lấy lại từ `api/products/{id}` mỗi lần dựng giỏ (không tin giá lưu trong session) | tạm tính = Σ giá hiệu lực × số lượng |
| 3. Mã giảm giá | ô coupon ở `/Cart` | `POST /Cart/ApplyCoupon` | `api/coupons/validate` | mã hết hạn/không còn đủ điều kiện theo tạm tính mới → tự gỡ khỏi session |
| 4. Thông tin thanh toán | `/Checkout`: người nhận, SĐT, địa chỉ (điền sẵn địa chỉ mặc định, chọn nhanh từ sổ địa chỉ khi đã đăng nhập), phương thức vận chuyển (2 lựa chọn), phương thức thanh toán (mô phỏng), ghi chú | `GET /Checkout` (`BuildTotalsAsync`) | `api/addresses` (khi đã đăng nhập), `api/coupons/validate` (kiểm lại mã đang áp) | phí ship xem trước tức thì bằng JS, công thức khớp `ShippingMethods` |
| 5. Đặt hàng | nút "Đặt hàng" | `POST /Checkout/Place` (validate `CheckoutVm`) | `POST api/orders` → `OrderService.CreateAsync` | server **tính lại toàn bộ**: giá, phí ship theo phương thức, giảm giá; kiểm tồn kho (`StockQuantity < Quantity` → lỗi), trừ kho + tăng `SoldCount`, tăng lượt dùng coupon, `UserId` lấy từ token |
| 6. Thành công | `/Checkout/Success?code=…` | `Success` chỉ hiện đơn vừa đặt trong phiên (session `LastOrder` = mã + SĐT) | `api/orders/{code}` (kiểm quyền xem) | xóa giỏ; khách đăng nhập xem lại ở `/Account/MyOrders` |

Người dùng không cần đăng nhập để mua (khách vãng lai); đã đăng nhập thì đơn gắn vào tài khoản, xem/hủy được khi còn `Pending`.

### 4.12 Sprint B5 — Banner (PR #22, đã xong)

**Mục tiêu:** ĐATN FR-07 / CNPM FR-12 — admin thêm/sửa/xóa/bật-tắt/sắp thứ tự banner; slider trang chủ đọc banner đang bật từ DB thay cho 7 ảnh viết cứng.

- **API** `WebApi/Controllers/BannersController.cs`: `GET api/banners` (công khai, chỉ banner bật, theo `Position`) · `GET api/banners/all`, `GET {id}`, `POST`/`PUT {id}` (multipart: `file`, `alt`, `linkUrl`, `position`, `isActive`), `DELETE {id}` — quản trị `[Authorize(Roles="Admin,Staff")]`.
- **Service** `BannerService`: ảnh qua `ImageUploadPolicy` + `IFileStorage` (`uploads/banners/{id}/`), đổi ảnh xóa file cũ, xóa banner xóa file (ảnh seed không bị xóa). **`Application/Common/BannerLinks`**: link chỉ nhận đường dẫn nội bộ `/…` hoặc `http(s)://…` — chặn `javascript:`; link seed kiểu web tĩnh (`products.html?category=…`) được quy đổi sang route MVC khi hiển thị.
- **Admin** `Areas/Admin/Controllers/BannersController.cs` + `Views/Banners/Index|_BannerForm|Create|Edit` (modal CRUD, `.admin-upload`, xem trước ảnh hiện tại), mục "Banner" ở sidebar. `ApiClient` gửi file + field trong cùng multipart.
- **Trang chủ** `HomeIndexVm.Banners` → `Views/Home/Index.cshtml` lặp slide; bộ đếm `/ 07` in theo số banner thật; không có banner bật thì ẩn cả slider. Seed thêm banner 5–7 (ảnh có sẵn trong `wwwroot/assets/images/banners/`) → đủ 7 slide như thiết kế.
- **Test** `BannerServiceTests` (ảnh bắt buộc, loại/kích thước sai, chỉ trả banner bật theo thứ tự, sửa không ảnh giữ ảnh cũ, đổi ảnh xóa file cũ, chặn link nguy hiểm…).

### 4.13 Sửa lỗi đã phát hiện (PR #18, 2026-10-14)

Cách làm: nhánh `fix/known-issues-2026-10-14`, mỗi lỗi một commit, chỉ `git add` đúng file của lỗi đó — code B5 chưa commit (`ApiClient.cs`, `LookupMappings.cs`, `ServiceCollectionExtensions.cs` + 6 file Banner) vẫn nằm nguyên trên cây làm việc. Kiểm cuối trên một `git worktree` sạch của nhánh: build 0 lỗi 0 cảnh báo, 197/197 test, không còn gói có lỗ hổng.

| Mã | Lỗi | Nguyên nhân gốc | Đã sửa | Đã kiểm |
|---|---|---|---|---|
| R20 | Gói `System.Security.Cryptography.Pkcs` 9.0.11 dính GHSA-846f-f764-76mx (cao) + GHSA-2fmv-rv2c-59x7 | Kéo gián tiếp: EF SqlServer 10.0.11 → `Microsoft.Data.SqlClient` 6.1.6 | `IchiEShop.Infrastructure.csproj` ghim `PackageReference` 10.0.13 (bản vá của cả 2 advisory). Luật "phụ thuộc gần nhất thắng" → Services/WebApi/Test đều nhận 10.0.13. **Bỏ dòng ghim khi SqlClient tự kéo bản đã vá** (đợt 12/2026: §4.65) | build từ 16 cảnh báo NU1902/NU1903 về 0; `dotnet list package --vulnerable --include-transitive` không còn project nào |
| R16 | Giỏ/ngăn giỏ báo "Mua thêm … để được freeship" theo mốc 1.000.000đ, server miễn phí từ 500.000đ | 3 hằng viết cứng (`Cart/Index` 1_000_000m, `main.js` `FREESHIP`, `CartController.FreeshipThreshold` thừa) | `Cart/Index` dùng `ShippingMethods.FreeShipThreshold`; `/Cart/Summary` trả thêm `freeship`, `renderCart` đọc `cartData.freeship` (chặn chia 0); xóa hằng thừa | 149k → "Mua thêm 351.000 đ", thanh 30%; 468k → 32.000 đ / 94%; 617k → "Bạn được giao hàng miễn phí!", 100%; `/Cart` "Miễn phí" |
| R17 | Ảnh trong ngăn giỏ vỡ khi ảnh chính là ảnh tải lên; tên sản phẩm chèn `innerHTML` không escape | Payload `TrimStart('/')` + JS ghép `"/" + image` → `/http://localhost:5100/...` | Payload dùng `ImageUrl.Resolve`, JS dùng nguyên `it.image`; `name`/`variant`/`href` qua `escapeHtml` | Tải PNG thử cho SP #34, đặt làm ảnh chính → ngăn giỏ `src` = `http://localhost:5100/uploads/...`, ảnh tải được (rộng 120px); rồi trả ảnh chính về ảnh seed, xóa ảnh thử + thư mục |
| R21 *(mới)* | Trang `/Cart`: tăng/giảm/xóa/xóa tất cả/áp mã thất bại thì im lặng; token CSRF cũ → 400 im lặng. Ngăn giỏ: +/−/xóa cũng im lặng | Trang Giỏ tự viết `postForm` không `catch`, không có cơ chế xin token như PR #16 | `main.js` export `window.ichiPostCart` (đã có thử lại khi 400 qua `GET /Cart/Token`) + `window.ichiCartUpdateError`; `Cart/Index` dùng chung, mọi thao tác có `.catch` (toast, hoặc dòng báo lỗi ở ô mã giảm giá) | Ghi đè token thành chuỗi hỏng → bấm − vẫn giảm được (2→1); giả lập mất mạng → toast "Chưa cập nhật được giỏ hàng…" và dòng lỗi ở ô mã |
| R14 | Số tiền server in "1,234,567đ", JS in "1.234.567đ" → đổi dấu ngay trên cùng trang khi áp mã/đổi ship | Máy chủ chạy vùng en-US, dự án không cấu hình culture | `Application/Common/Money.Vi` (một nguồn cho cả view lẫn Services); 65 chỗ `ToString("N0", Money.Vi)` ở 21 view (cả 2 `_ViewImports` thêm `@using IchiEShop.Application.Common`); thông báo "Đơn tối thiểu …đ" của `CouponService`. **Cố ý KHÔNG bật `RequestLocalization`** (bẫy #44) | Quét HTML 7 trang khách + 6 trang admin: 0 số tiền dấu phẩy; test `ValidateAsync_BelowMinOrder_Invalid` kiểm thêm chuỗi "500.000đ" |
| R18 | Coupon seed `GUNDAM15`, `PREORDER5` hết hạn (ô nhập mã ở giỏ còn gợi ý "vd: GUNDAM15"), `ICHIE2024` hết hạn cuối 2026 | Ngày cố định trong `seed-catalog.sql` | Seed → 31/12/2027 cho 3 mã; `FREESHIP` giữ "Tạm dừng" làm mẫu. DB dev `IchiEShopDb_Code` đã `UPDATE` tay (seed chỉ chạy khi DB rỗng) — máy khác dùng DB cũ cần chạy lại câu lệnh này hoặc sửa trong admin | `GUNDAM15` trên giỏ 319.000đ → giảm 47.850đ |
| R22 *(mới)* | Tab "Hàng mới" / "Pre-order" ở trang chủ chỉ đổi màu nút, lưới không đổi | `initTabs` gọi `renderNew()` dựng từ dữ liệu giả `window.ICHIE` (không nạp trên MVC); hơn nữa 8 sản phẩm mới nhất phần lớn là hàng thường | `HomeIndexVm.StatusPicks` (hàng New/PreOrder ngoài 8 SP mới nhất, render sẵn với `hidden`); thẻ có `data-status`/`data-latest`; `initTabs` lọc trong `#homeNewGrid`, hiện thông báo khi trống, gọi `AOS.refresh()`; CSS `.home-page .products-grid > .product-card[hidden]{display:none}` | Tất cả = 8 thẻ, Hàng mới = 3, Pre-order = 3; mọi thẻ hiện đủ hiệu ứng (ảnh chụp) |
| R19 | ~1.600 dòng JS demo + 2 file JS + CSS bộ lọc cũ không còn chạy | Hàm của bản tĩnh dựng từ `window.ICHIE` (rỗng trên MVC) hoặc gắn vào id đã đổi có chủ đích | Xem danh sách bên dưới | `node --check`; đồ thị tham chiếu không còn tên đã xóa; smoke test tương tác (bên dưới) |
| R23 *(mới)* | Ảnh nền carousel đầu trang Cộng đồng không hiện (`ERR_NAME_NOT_RESOLVED`); ảnh "sản phẩm tương tự" ở Chi tiết và ảnh đại diện ở Hồ sơ sẽ vỡ với ảnh tải lên | `Url.Content("~/" + ImageUrl.Resolve(...))` → `//assets/...` (trình duyệt hiểu `assets` là tên miền) — lỗi từ B4; 2 chỗ còn tự ghép `"~/" + url` (bẫy #32) | Dùng thẳng `ImageUrl.Resolve` ở `Community/Index`, `Products/Detail` (sản phẩm tương tự), `Account/Profile` | Quét `src`/`data-bg` của 6 trang: 0 URL bắt đầu bằng `//`, `/http`, `~` |
| R24 *(mới)* | **Trang 404 của thiết kế chưa từng được port**: đường dẫn sai trả 404 trắng; `Shared/Error.cshtml` vẫn là template mặc định tiếng Anh; `HomeController.Error()` trả `View()` không model → chính trang lỗi ném `NullReferenceException` (chỉ lộ ở môi trường production). Văn bản này từng ghi "404 → Shared/Error, sạch sẵn" — sai | Sót từ đợt port giao diện | `Shared/_ErrorPage` (bê nguyên markup `404.html`, nút "Quay lại" gắn bằng `data-history-back` trong `initErrorPageEffects` thay `onclick` nội tuyến) dùng cho `Shared/NotFound` (404) và `Shared/Error` (500, kèm mã tra cứu); `Program.cs` `UseStatusCodePagesWithReExecute("/Home/StatusCodePage/{0}")` → action chỉ vẽ trang 404 cho request trang thường, trả rỗng cho AJAX, file tĩnh thiếu và mã khác 404 (bẫy #47) | `/duong-dan-sai` → trang 404 đúng thiết kế (ảnh chụp); `/Products/Detail?id=99999` → trang 404; fetch AJAX 404, ảnh thiếu 404 và CSRF 400 vẫn trả rỗng như cũ |
| R25 *(mới)* | Admin đặt lại ảnh chính về ảnh có Id nhỏ hơn (vd quay lại ảnh seed sau khi đã chọn ảnh tải lên) → lỗi hệ thống 500 | Index lọc duy nhất `IX_ProductImages_ProductId` (`[IsPrimary] = 1`) được SQL Server kiểm theo từng câu lệnh; `SetPrimaryImageAsync` cập nhật theo thứ tự đọc ra → bật ảnh mới trước khi tắt ảnh cũ. Test unit (InMemory) không kiểm index lọc nên không bắt được (bẫy #45) | Tắt ảnh chính cũ (lưu) rồi mới bật ảnh mới, gói trong giao dịch | Test tích hợp vòng đời ảnh thêm bước đặt ngược về ảnh Id nhỏ hơn: **đỏ (500) khi bỏ bản sửa, xanh khi có bản sửa** |
| — | Dấu cách thừa ở đầu dòng 1 `Views/Home/Index.cshtml` (xuất hiện lúc 19:53 ngày 14/10, không rõ nguồn) | — | Khôi phục đúng bản trên `main` theo yêu cầu chủ dự án | — |

**R19 — đã xóa gì, giữ gì (`wwwroot/assets/js/main.js`):**
- **Xóa** (trên MVC luôn `return` sớm vì `window.ICHIE` rỗng hoặc vì id đã đổi có chủ đích — bẫy #1): `renderBestSellers`, `renderSeries` + `getSeriesLink`, `renderDeals`, `renderNew` + `badgeFor` + `homeCardStateClass`; `initProductDetail` (398 dòng) + `ratingStars`/`getGradeLabel`/`getMaterialLabel`; cả vùng CART-PAGE (`#cartPageItems` đã đổi thành `#cartLinesBox`); `initCheckoutCoupon`, `initCheckoutSubmit`, `updateCheckoutSummary` + biến tổng tiền giả; cả vùng PRODUCTS-PAGE (`#productGrid` đã đổi thành `#catalogGrid`) cùng 13 helper; `cardQuickActions`, `stars`; `initCommunity`, `initCommunityHero`, `initBlogPost` (trang Cộng đồng/Bài viết có script riêng trong view); `initSellForm`, `initArticleForm`, `initContactForm` (form đã đổi id); `initShowcaseFilter`, `initShowcaseLightbox` (không ai gọi — trang showcase không port). Kèm các lời gọi trong `DOMContentLoaded` và selector `.product-filter-card` trong `setAos`.
- **Giữ** (vẫn chạy thật, đã kiểm): giỏ hàng/ngăn giỏ/fly-to-cart, yêu thích, `initTabs` (viết lại ở R22), thanh bên + hồ sơ, marquee, hero slider, sale carousel, lớp phủ tìm kiếm, nút lên đầu trang, `initMotionEnhancements`, `initCheckoutShipping`/`initCheckoutPayment` (chỉ còn đổi `is-active`/icon — phí ship và ô ẩn phương thức thanh toán do script của `Checkout/Index` lo), `initProfileAccount`, `initOrderHistoryTabs`, `initErrorPageEffects` (giờ có trang 404 thật để chạy), `initAuthPage`, `initContactTabs`, `initAboutPageEffects`. `productDetailLink` và helper của nó còn được `initCart` dùng làm đường lùi khi thẻ không có `data-detail-href`.
- **Xóa file:** `wwwroot/assets/js/admin/admin.js` (1.317 dòng dữ liệu admin giả — `_AdminLayout` chỉ nạp `admin-layout.js`), `wwwroot/assets/js/data/products.js` (830 dòng — `_Layout` cố ý không nạp). **CSS** `components.css`: bỏ `.product-filter-card`, `.filter-chip*`, `.filter-toolbar*`, `.filter-select`, `.filter-sort`, `.search-suggest*` (giữ `.search-wrap` vì header còn dùng).
- **Smoke test sau khi dọn:** trang chủ (tìm kiếm mở/đóng bằng Esc, hero slider, sale carousel, đếm ngược, marquee, ngăn giỏ, thêm giỏ + toast, tab mới), Sản phẩm (lọc tình trạng, sắp xếp Bán chạy), Chi tiết (tab, ảnh nhỏ, thêm giỏ), Liên hệ (3 tab, 3 form giữ đúng id), Cộng đồng (lọc chủ đề), Đăng nhập (chuyển quên mật khẩu/đăng ký), Checkout (đổi ship → 55.000đ, chọn thanh toán ghi ô ẩn), Hồ sơ (6 tab), Lịch sử đơn (lọc), Chi tiết đơn, Giới thiệu, Bài viết, 404; admin Dashboard/Đơn/Doanh thu/Sản phẩm/Coupon/Hàng 2nd (quét định dạng tiền — trang admin không nạp `main.js`).

### 4.14 Địa chỉ theo đơn vị hành chính mới (PR #19–#21)

- **Một nguồn danh sách tỉnh:** `Application/Common/VietnamProvinces` (34 tỉnh/thành từ 01/07/2025) + partial `Views/Shared/_ProvinceOptions.cshtml` dùng ở Thanh toán và Sổ địa chỉ. Bỏ ô Quận/Huyện; cột `District` vẫn giữ trong DB cho địa chỉ/đơn cũ (không migration). Giá trị tỉnh cũ ngoài danh mục vẫn hiện thành một lựa chọn để không mất dữ liệu.
- **Phường/Xã chọn theo tỉnh:** `wwwroot/assets/data/vn-wards.json` (34 tỉnh, 3.321 phường/xã, 64 KB) tạo **một lần** từ provinces.open-api.vn API v2 (`?depth=2`) ngày 15/10/2026, khóa = đúng tên trong `VietnamProvinces`. `main.js` `initWardSelects` + `window.ichiFillWards` (chọn địa chỉ từ sổ ở Thanh toán cũng nạp phường đúng). Khi nhà nước điều chỉnh địa giới: tải lại file này, không cần sửa code.
- Không dùng API Google lúc chạy (chủ shop hỏi): Google Places có phí, cần khóa, và trả địa chỉ theo dữ liệu bản đồ chứ không theo danh mục hành chính chuẩn.

### 4.15 Sprint B6 — Xác nhận thanh toán + người thao tác (PR #23, R7, R8)

- `OrderService.ConfirmPaymentAsync` + `PUT api/orders/{orderCode}/payment` (`ConfirmPaymentDto.Note`): `PaymentStatus` → `Paid`, ghi một dòng lịch sử "Đã xác nhận thanh toán". COD tự thành `Paid` khi đơn `Completed`.
- `UpdateStatusAsync(..., changedBy)`: tên người thao tác lấy từ token ở `OrdersController.ActorName()` ("Admin ichiE (Admin)"); khách đặt/hủy ghi "Khách hàng" / "Khách vãng lai".
- Admin `Orders/Detail`: khung thanh toán (nút "Xác nhận đã nhận …đ" + ghi chú), cột người thao tác trong dòng thời gian.

### 4.16 Sprint B7 — Bán chạy + tồn thấp (PR #24)

- `RevenueReportDto.TopProducts` (theo số lượng bán của đơn hoàn thành) và `LowStock`; ngưỡng dùng chung `Application/Common/InventoryRules.LowStockThreshold = 5` với cảnh báo ở Dashboard. Trang `Admin/Revenue` thêm 2 bảng. Test `RevenueTopLowStockTests`.

### 4.17 Biến thể sản phẩm + Hàng cũ (PR #25)

- **Entity** `ProductVariant` (`Edition` Standard/Limited, `Color`, `SKU`, `Price`/`SalePrice` null = theo sản phẩm, `StockQuantity` CHECK ≥ 0, `ImageUrl`, `IsActive`, `Position`); `OrderItem` thêm `VariantId`, `ConsignmentItemId`, `VariantName` (snapshot). Migration `AddProductVariants`.
- **Quy tắc** (`Application/Common/VariantPricing`): nhãn "Phiên bản · Màu"; tồn sản phẩm = tổng biến thể đang bật; sản phẩm có biến thể bắt buộc chọn biến thể khi đặt; trùng nhãn bị chặn (không phân biệt hoa thường); giá sale của biến thể phải thấp hơn giá thường.
- **Hàng cũ:** món ký gửi `Selling` có `BaseProductSlug` khớp sản phẩm hiện thành lựa chọn "Cũ" (giá 2nd, số lượng 1). Đặt hàng đánh dấu `Sold`, hủy đơn trả về `Selling`. Admin chọn sản phẩm gốc khi định giá (`Consignment/Detail`).
- **Giỏ:** `CartItem.Key = "{productId}:{variantId}:{consignmentItemId}"` — cùng sản phẩm khác biến thể là 2 dòng; `Services/CartLineBuilder` dựng dòng giỏ từ API (giá/ảnh/nhãn theo biến thể).
- **Giao diện:** `Products/Detail` bộ chọn Tình trạng (Mới/Cũ) → Phiên bản → Màu, cập nhật giá/tồn/ảnh; admin `_ProductForm` khu biến thể (ủy quyền sự kiện ở `_AdminLayout` — bẫy #31). API `api/products/{id}/variants` CRUD.
- Test `ProductVariantTests` (17 ca, gồm đặt/hủy đơn với biến thể và món 2nd).

### 4.18 Sprint C1 — Thương hiệu + Series (PR #26)

- `SaveBrandDto`/`SaveSeriesDto`, CRUD `api/brands`, `api/series`; chặn xóa khi còn sản phẩm tham chiếu; mặt tiền chỉ hiện mục đang bật. Admin `Brands`, `Series` theo đúng pattern Danh mục (modal CRUD, xuất CSV). Test `BrandSeriesServiceTests`.

### 4.19 Sprint C2 + C3 — Kiểm duyệt đánh giá, thu hồi phiên (PR #27)

- **C2:** `ReviewsAdminController` (`GET api/reviews/admin` lọc trạng thái/số sao/từ khóa, `PUT api/reviews/{id}/status` Approved ↔ Hidden); `ReviewService.AdjustProductStatsAsync` cập nhật điểm trung bình **tăng/giảm dần** (không tính lại toàn bộ), không đếm trùng khi đặt lại cùng trạng thái. Trang `Admin/Reviews`. Thêm helper `WebMvc/Helpers/VnTime` (giờ Việt Nam).
- **C3 (R6, R13):** JWT mang claim `sstamp` (= `SecurityStamp`); `WebApi/Auth/SessionValidator` chạy ở `JwtBearer.OnTokenValidated`: so stamp với DB + chặn `Status = Locked` → 401 → MVC `ExpiredSessionFilter` đăng xuất. Khóa tài khoản, đổi vai trò (`UsersController` gọi `UpdateSecurityStampAsync`), đổi/đặt lại mật khẩu đều đổi stamp. Phiên vừa đổi mật khẩu nhận **token mới** từ `api/auth/change-password` nên không bị đá ra. **Hệ quả triển khai:** token phát hành trước C3 không có `sstamp` → mọi người đăng nhập lại một lần (R29).

### 4.20 Sprint C4 — Kho hàng (PR #28, CNPM FR-10)

- Entity `StockMovement` (`Type` Import/Adjust, `Quantity`, `StockBefore/After`, `SupplierId`, `UnitCost`, `Note`, `CreatedBy`, `VariantId`); migration `AddStockMovements`.
- `InventoryService`: `ImportAsync` (số lượng > 0, NCC tồn tại), `AdjustAsync` (đặt tồn thực tế, **bắt buộc lý do**, không cho đặt trùng tồn hiện tại), `GetMovementsAsync` (mới nhất trước, lọc loại/sản phẩm). Sản phẩm có biến thể bắt buộc chọn biến thể; tồn sản phẩm tính lại = tổng biến thể. `api/inventory/movements|import|adjust`; trang `Admin/Inventory` (phiếu nhập, điều chỉnh, lịch sử).
- Bán hàng/hủy đơn **không** ghi vào lịch sử kho (đã có lịch sử đơn) — trang Kho ghi rõ điều này.

### 4.21 Giờ Việt Nam + R15 ảnh form cộng đồng (PR #29)

- **Giờ:** mọi mốc thời gian lưu UTC (`CreatedAt/ChangedAt/ResolvedAt/PublishedAt`) hiển thị qua `VnTime.Format` thay `ToLocalTime()` (phụ thuộc múi giờ máy chủ) ở 16 view khách + admin và `VnTime.ToVn` trong 6 file CSV xuất.
- **R15:** `POST api/blog/submit-form`, `POST api/consignment/submit-form` (multipart, tối đa 6 ảnh JPG/PNG/WebP ≤ 5MB). `Application/Common/UploadedImage` + `SubmissionImages.ValidateAll` — kiểm **hết** ảnh trước khi lưu bất cứ gì; lỗi ghi file giữa chừng → xóa file đã lưu + xóa bài/món vừa tạo. Ảnh đầu của bài viết làm ảnh bìa. Service nhận `IFileStorage? storage = null` (test cũ `new ConsignmentService(uow)` vẫn chạy). MVC: `ApiClient.PostFilesAsync`, `HomeController.SubmitArticle/SubmitConsignment(..., List<IFormFile>? photos)`, `Contact.cshtml` gửi `FormData` + kiểm trước ở trình duyệt. Admin chi tiết bài/ký gửi có lưới ảnh (`.admin-photo-grid`); sửa ảnh bìa bài viết ở admin bị vỡ khi là URL tuyệt đối (`"/" + url` → `ImageUrl.Resolve`). Test `SubmissionImageTests` (5 ca).

### 4.22 Sprint D3 — Responsive (PR #30, NFR-03)

- Cách rà: script chạy trong trình duyệt nạp từng trang vào iframe rộng 375/768/1280px, đo (1) phần tử tràn ngang không bị khung nào cắt, (2) nút/link/tiêu đề bị cắt ở mép màn hình, (3) vùng cuộn ngang ngoài ý muốn; **tắt transform/transition của AOS khi đo** (nếu không sẽ báo nhầm — bẫy #53). 27 trang khách + admin.
- Kết quả: không trang nào tràn ngang. Sửa 5 chỗ vỡ trên điện thoại (chỉ CSS trong media query): khối "SALE TRONG NGÀY" (tiêu đề gãy 3 dòng, nút trượt lòi mép phải), tab "Hàng mới & Pre-order" bóp tiêu đề, "Xem thêm/Xem tất cả" gãy dòng, thanh bước Thanh toán phải cuộn ngang (bước 3 khuất), breadcrumb Chi tiết cuộn ngang vì tên dài (→ cắt "…").
- Giữ nguyên có chủ ý: carousel sản phẩm, bảng admin và bảng đơn trong hồ sơ cuộn ngang trong khung.

### 4.23 Sprint D4 — Triển khai + sao lưu (PR #31, NFR-07)

- `ichiE_Shop_API/docs/trien-khai.md`: mô hình 2 site IIS + SQL; publish; bảng biến môi trường (`Jwt__Key`, `App__SelfUrl` phải là địa chỉ công khai vì trình duyệt tải ảnh `/uploads` thẳng từ API, `App__PublicUrl`, `Cors__AllowedOrigins__0`, `ApiBaseUrl`); Application Pool **Load User Profile = True** (giữ khóa Data Protection); quyền ghi `uploads`/`logs`; quyền SQL; việc ngay sau lần chạy đầu (đổi mật khẩu admin, **khóa chứ không xóa** `khach` — tài khoản mẫu bị xóa sẽ được seed lại với mật khẩu mặc định); quy trình cập nhật bằng `app_offline.htm`; checklist.
- `ichiE_Shop_API/scripts/backup-db.ps1`: `BACKUP … WITH CHECKSUM` + `RESTORE VERIFYONLY` + nén `wwwroot/uploads` → `ichiE_Shop_API/backups/` (đã .gitignore) + xoay vòng `-Keep`. `restore-db.ps1`: khôi phục sang tên mới (`WITH MOVE` đổi tên file vật lý) hoặc đè khi có `-Force`, giải nén ảnh. Lưu UTF-8 có BOM (bẫy #50).
- Đã chạy thử thật; 3 file `.bak` thử nằm trong thư mục Backup mặc định của SQL Server trên máy dev (`C:\Program Files\Microsoft SQL Server\MSSQL15.MSSQLSERVER\MSSQL\Backup\IchiEShopDb_Code-20261015-*.bak`) — tài khoản thường không xóa được, cần quyền quản trị nếu muốn dọn.

### 4.24 Sprint D1/D2/D5 + R27 (PR #32)

- **D1:** `ichiE_Shop_API/README.md` (tính năng, vai trò Staff/Admin, bảo mật, 272 test, mục 12 tài liệu; bỏ ghi nhầm "Bootstrap 5"); `docs/doi-chieu-de-cuong.md` viết lại theo **nguyên văn** FR/NFR trích từ 2 file .docx trong `docs/de-cuong/`.
- **D5:** `docs/so-do.md` — use case, activity đặt hàng / xử lý đơn, sequence đặt hàng / thu hồi phiên, ERD 23 bảng, máy trạng thái đơn + món ký gửi (Mermaid; đã render thử cả 8 sơ đồ bằng mermaid 10.9.1). Cần ảnh cho Word: dán vào mermaid.live → PNG/SVG.
- **D2:** `docs/kiem-thu-thu-cong.md` — 52 ca theo FR; vòng hồi quy cuối 15/10/2026 trên trình duyệt + đối chiếu CSDL.
- **R27:** xem §5.

### 4.25 Rà soát toàn dự án (PR #34, 2026-10-16)

**Cách rà:** (1) quét thuộc tính phân quyền từng endpoint của 20 controller API — đúng thiết kế, endpoint công khai là cố ý; (2) đếm `[ValidateAntiForgeryToken]` — 61/61 action POST của MVC; (3) mọi `Html.Raw`/`innerHTML` — đều escape hoặc chỉ dùng cho nội dung nội bộ; (4) script bò link trong trình duyệt: 149 trang + 157 tài nguyên, khách + admin — 0 link hỏng trong HTML; (5) mở từng trang trong tab sạch đọc lỗi console — 0 lỗi JS; (6) đọc log Serilog; (7) gọi thẳng API bằng dữ liệu xấu (chuỗi dài, mã lạ, số lượng cực lớn, song song). Kết quả kiểm từng lỗi: `ichiE_Shop_API/docs/kiem-thu-thu-cong.md` §9 (TC-AU-01…16).

**Sửa (nhánh `fix/audit-2026-10-16`):**
- **Bảo mật:** `AuthController.Login` chỉ nhận `returnUrl` nội bộ (`Url.IsLocalUrl` + `LocalRedirect`). `ImageUploadPolicy.HasValidSignature/ValidateContent` kiểm magic bytes JPG/PNG/WebP ở ProductService, BannerService, `SubmissionImages` và lần nữa trong `LocalFileStorage`. `Application/Common/SecurityHeaders` gắn 3 header ở cả API và MVC. `WebMvc/Services/RateLimits` (policy `public-forms` 8/phút, `auth` 10/phút, theo IP) gắn vào 9 action. Bỏ `SubmitBlogPostDto.Thumbnail` (khách vãng lai tự đặt URL ảnh bìa ngoài).
- **Dữ liệu vào:** `Application/Common/InputRules` (mẫu SĐT, `MaxQuantityPerLine = 99`, `ClampQuantity` tính bằng `long`) + `PaymentMethods` (COD/BANK/MOMO/VNPAY, nhãn hiển thị dùng chung). Giới hạn `[StringLength]`/`[RegularExpression]`/`[Range]` + thông báo tiếng Việt cho `CreateOrderDto`, `CreateOrderItemDto`, `CreateContactDto`, `SubmitBlogPostDto`, `SubmitConsignmentDto`, `RegisterDto`, `UpdateProfileDto` và view-model MVC tương ứng (Checkout, Liên hệ, Gửi bài, Ký gửi, Đăng ký, Hồ sơ). `CartService` kẹp số lượng. `GlobalExceptionMiddleware` bắt `DbUpdateConcurrencyException` → 409.
- **Giao diện còn dữ liệu giả của bản tĩnh:** chatbot (`enhance.js`) — link sang route MVC, tra đơn thật qua `POST /Home/TrackOrder` (mã + SĐT, CSRF, rate limit, chỉ trả trạng thái/tổng tiền, không trả địa chỉ), tin nhắn tạo yêu cầu liên hệ thật; form nhận tin ở footer gửi vào hộp thư hỗ trợ (chủ đề "Đăng ký nhận tin"); bỏ toast "thành công" hiện trước khi server trả lời; `main.js` gỡ chuỗi hàm đoán slug → `detail.html` và 3 handler đăng nhập demo, thẻ chỉ đi theo `data-detail-href`/link thật; thẻ Chợ 2nd + thẻ gợi ý ở Giỏ có `data-detail-href`; `ConsignmentItemDto.ImageUrl` → thẻ 2nd hiện ảnh khách gửi; nhãn "Sản phẩm demo" ở Giới thiệu.
- **Chưa chuẩn:** ô "Ghi nhớ tôi" nối thật (`CookieSignInService.SignInAsync(data, persistent)`, đổi mật khẩu giữ lựa chọn cũ); gỡ nút Google/Facebook không hoạt động; `Helpers/OrderStatusText` thay 3 bảng nhãn trạng thái lặp và lệch nhau ("Hoàn tất"/"Đã giao"); `PaymentMethods.Label` thay 2 bảng nhãn + admin hiện tên thay mã; EF `UseQuerySplittingBehavior(SplitQuery)` (log có 18 cảnh báo "cartesian explosion"); gói Microsoft 10.0.11 → 10.0.13.
- **Test mới (+23):** `InputRulesTests` (chữ ký ảnh 8 ca, kẹp số lượng, chuẩn hóa thanh toán, đơn có phương thức lạ không lưu gì); 4 test tích hợp (thanh toán/SĐT/số lượng sai → 400; chuỗi dài ở 4 form → 400; ảnh giả → 400; 6 đơn song song cho món cuối → đúng 1 thành công, không 500). Test cũ đổi sang ảnh mẫu có chữ ký đúng (`TestSupport/TestImage`).
- **Chưa sửa (ghi nhận):** R41, R42 ở §5.

### 4.26 Trang tĩnh (PR #35, 2026-10-16, CNPM FR-12)

- **Quyết định chủ shop:** làm trang tĩnh, **không làm góc trưng bày** (`showcase.html` — vẫn còn trong lịch sử git, CSS `.setup-card`/`.hotspot`/`.showcase-*` trong `wwwroot` đang dư).
- **Dữ liệu:** entity `StaticPage` (Slug unique, Title, Summary, Content `nvarchar(max)`, IsPublished, ShowInFooter, Position, UpdatedBy), migration `AddStaticPages`. `DbInitializer` tạo 5 trang mẫu (`Infrastructure/Seed/StaticPageDefaults`) khi bảng còn trống — chạy cả trên DB đã có dữ liệu.
- **Nội dung an toàn:** lưu văn bản thuần; `Application/Common/PageContent` mã hóa 5 ký tự HTML rồi mới áp quy ước `## tiêu đề` (kèm id neo → mục lục), `- gạch đầu dòng`, `**đậm**`, dòng trống = đoạn mới. Không nhận HTML kể cả từ Staff. Giữ nguyên chữ có dấu (không dùng `WebUtility.HtmlEncode` vì nó đổi "à" thành `&#224;`).
- **API** `PagesController`: `GET api/pages` (đang bật, không kèm nội dung), `GET api/pages/{slug}` (tắt → 404), quản trị `GET api/pages/admin`, `admin/{id}`, `POST`, `PUT {id}`, `DELETE {id}` — `[Authorize(Roles="Admin,Staff")]`, ghi người sửa.
- **MVC:** `PageController` `/Page/{slug}` dùng lại khuôn trang Bài viết (post-layout, post-body, mục lục, "Trang khác"); `NavDataService.GetPublishedPagesAsync` (cache 10 phút, không cache danh sách rỗng) + `InvalidateFooterPages` gọi khi admin lưu/xóa; `_SiteFooter` cột "Chính sách" động. Admin `StaticPages` (bảng + modal CRUD như Thương hiệu, textarea `.admin-textarea--body` + hướng dẫn định dạng), mục "Trang tĩnh" ở sidebar. Link "đồng ý điều khoản" ở form đăng ký, FAQ đổi trả ở trang Giới thiệu.
- **Test (+6):** `StaticPageTests` (mã hóa `<script>`, định dạng, mục lục, trùng slug, chỉ trang bật công khai, danh sách không kèm nội dung, cập nhật/xóa) + 1 test tích hợp (trang mẫu, 401/403, tạo → xem → tắt → 404 → xóa). Kiểm trình duyệt: TC-TT-01…06 trong `kiem-thu-thu-cong.md`.
- **Lưu ý:** email liên hệ đang không thống nhất giữa trang Liên hệ (`support@ichie.vn`) và Giới thiệu (`hotro@ichie.vn`); trang tĩnh dùng `support@ichie.vn` — chủ shop chọn một.

### 4.27 Sẵn sàng chạy sau Cloudflare (PR #36, 2026-10-16)

- **Bối cảnh:** chủ shop định "dùng Cloudflare (1.1.1.1) để bảo mật". 1.1.1.1 là DNS/WARP cho người dùng; bảo vệ website là Cloudflare proxy/Tunnel.
- **Code:** `Application/Common/ReverseProxy` (22 dải IP Cloudflare đối chiếu cloudflare.com/ips ngày 16/10/2026 + localhost + `ReverseProxy:ExtraTrustedNetworks`); `Program.cs` của MVC và API cấu hình `ForwardedHeadersOptions` (header `CF-Connecting-IP`, `X-Forwarded-Proto`, `KnownIPNetworks` = dải tin cậy) khi `ReverseProxy:Mode = Cloudflare`, `UseForwardedHeaders()` đầu pipeline. MVC: cookie đăng nhập/Session/Antiforgery `SecurePolicy = Always` ngoài Development.
- **File triển khai:** `deploy/cloudflared/config.example.yml` (ingress: `ichie.vn` → :5200, `api.ichie.vn` chỉ `^/uploads/` → :5100, còn lại 404), `deploy/cloudflare-firewall.ps1` (cách B: Windows Firewall chỉ cho dải Cloudflare vào 80/443, tải danh sách IP mới nhất; **chưa chạy thử** vì sửa tường lửa máy — chỉ kiểm cú pháp).
- **Hướng dẫn:** `trien-khai.md` §11 — 9 bước trên dashboard Cloudflare + checklist kiểm.
- **Test (+12):** `ReverseProxyTests`; giả lập trên máy dev: TC-CF-01…04 (`kiem-thu-thu-cong.md`).

### 4.28 Giỏ hàng lưu cookie (PR #37, 2026-10-19, R28)

- **Vì sao:** giỏ + mã đang áp nằm trong Session bộ nhớ của MVC → khởi động lại server / recycle Application Pool là khách mất giỏ (bẫy #56). Không chuyển giỏ vào CSDL vì MVC không được đụng DB (Clean Architecture) và khách vãng lai không có tài khoản để gắn giỏ.
- **Cách làm:** `WebMvc/Services/CartService` đọc/ghi cookie `ichie_cart` mã hóa bằng `IDataProtector` (purpose `IchiEShop.Cart.v1`): HttpOnly, SameSite=Lax, Secure khi request HTTPS (cả khi qua Cloudflare), hết hạn 30 ngày; đọc một lần mỗi request. Giải mã thất bại (cookie bị sửa, khóa đổi) → giỏ trống + xóa cookie (không xóa nếu header đã gửi). API của `CartService` giữ nguyên nên controller/view không phải sửa.
- **Định dạng** `Application/Common/CartCookieFormat`: JSON gọn `{"l":[[pid,vid,cid,qty],…],"c":"MÃ"}`; đọc về luôn làm sạch (kẹp 1–99, hàng 2nd = 1, bỏ dòng sai/trùng, tối đa 50 dòng ≈ dưới 3KB). Giá/tồn/biến thể vẫn do API kiểm khi hiển thị và đặt hàng.
- **Lưu ý triển khai:** khóa Data Protection phải bền (IIS: Load User Profile — `trien-khai.md` §5), nếu không giỏ cũ thành trống sau mỗi lần pool khởi động (giống cookie đăng nhập). Session vẫn dùng cho "đơn vừa đặt" ở trang Đặt hàng thành công.
- **Kèm:** ô "Trưng bày" ở trang 404 (dẫn nhầm tới Giới thiệu, góc trưng bày đã bỏ) → "Cộng đồng".
- **Test (+7):** `CartCookieFormatTests`; trình duyệt TC-GC-01…04.

### 4.29 Chạy thử công khai qua Cloudflare Quick Tunnel (PR #39, 2026-10-21)

- **Bối cảnh:** chủ shop đã đăng nhập Cloudflare nhưng chưa có tên miền → chọn chạy thử bằng Quick Tunnel (`*.trycloudflare.com`, không cần tên miền). Cách làm + giới hạn: `trien-khai.md` §11.3b.
- **Lỗi tìm ra khi chạy thật:** sau Tunnel, khách gõ `http://` gặp **500** (cookie Secure/chống CSRF từ chối request http) vì app chỉ nghe http nội bộ nên bước tự chuyển hướng không biết cổng HTTPS. Sửa: `AddHttpsRedirection(o => o.HttpsPort = 443)` khi `ReverseProxy:Mode = Cloudflare` (MVC + API) → giờ 307 sang `https://`.
- **Trước khi mở link:** chủ shop khóa `khach` và **tự đổi mật khẩu admin** (Claude không nhập mật khẩu; đã kiểm mật khẩu mẫu không còn đăng nhập được). Chỉ MVC được mở ra ngoài; API vẫn chỉ `localhost`.
- **Đã kiểm qua link thật:** `server: cloudflare`, header bảo mật đủ, `/api/*` và `/swagger` 404, rate limit theo IP khách thật (8×200 → 429), header `CF-Connecting-IP` giả bị Cloudflare chặn (403/1000).
- **R42 vẫn mở:** Quick Tunnel không có WAF/Access; đóng R42 khi có tên miền (§11.3).

---

### 4.30 Microservice G1 — API Gateway (PR #40, 2026-10-26)

- **Vì sao:** tên đề tài có "microservice" mà hệ thống là một khối dùng chung 1 CSDL → chủ dự án chọn tách dần (hướng B). G1 dựng Gateway trước để mọi bước tách sau **không phải đổi MVC**.
- **Gateway** `src/Gateway/IchiEShop.Gateway` (YARP 2.3.0): cổng **5100** (cổng cũ của API → `ApiBaseUrl` của MVC và URL ảnh tuyệt đối trong CSDL giữ nguyên). Bảng route ở `appsettings.json` mục **`Yarp`** (không dùng mục `ReverseProxy` — tên này đã là cấu hình Cloudflare). Đã khai sẵn route cho identity/catalog/inventory nhưng 3 cluster này **vẫn trỏ về Core :5110** cho tới khi tách.
- **Core API** chuyển cổng **5110** (`launchSettings`), thêm `/health`. `App:SelfUrl` vẫn là `http://localhost:5100` — địa chỉ công khai của Gateway.
- **Dùng chung** `src/BuildingBlocks/IchiEShop.ServiceDefaults`: chuyển `ReverseProxy` + `SecurityHeaders` từ `Application/Common` sang; thêm `AddIchiEForwardedHeaders` (gộp khối Cloudflare đang lặp ở MVC và API), `UseIchiESecurityHeaders` (gắn lúc gửi, không nhân đôi qua Gateway), `UseCorrelationId` + `CorrelationIdHandler` (mã `X-Correlation-Id` MVC → Gateway → Core, có trong mọi dòng log), `UseIchiESerilog`.
- **Đã kiểm trên máy dev:** route + query qua Gateway; ảnh `/uploads` qua Gateway (200, header bảo mật không lặp); đăng nhập `khach` trên MVC; trang Sản phẩm 12 thẻ, 0 ảnh vỡ, console sạch; cùng một mã tương quan có ở log Gateway và Core.
- **Test (+28):** `test/IchiEShop.Gateway.Test` (27 — đường dẫn nào đi service nào, health, mã tương quan, header) + 1 test Core (`/health` + mã tương quan). Tổng **348**.
- **Triển khai:** `trien-khai.md` §1, §3, §4.2b, §5 — thêm site Gateway (công khai), Core API chỉ binding `localhost:5110`.

### 4.31 Microservice G2 — Identity service (PR #41, 2026-10-27)

- **Service mới** `src/Services/Identity/` (Domain / Application / Infrastructure / Api), cổng **5111**, CSDL `IchiE_Identity`. Chuyển từ Core sang: `AuthController` (đăng ký, đăng nhập, me, đổi/quên/đặt lại mật khẩu), `UsersController`, phát JWT, `AccountRecoveryService`, `FileMailSender` (mail-outbox giờ ở thư mục Identity), `VietnameseIdentityErrorDescriber`. Route + JSON giữ nguyên → MVC không sửa. Gateway: cluster `identity` → :5111.
- **JWT RS256:** chỉ Identity giữ khóa riêng (`Jwt:SigningKey`, user-secrets; tạo bằng `--generate-signing-key`), công bố khóa công khai ở `/.well-known/jwks.json`. Core bỏ `Jwt:Key`, kiểm token bằng `Jwt:MetadataAddress` (JWKS). Token cũ (HS256) hết hiệu lực → **mọi người đăng nhập lại một lần** khi triển khai.
- **Core giữ bản sao `UserDirectory`:** nhận sự kiện `UserAccountChanged` (outbox ở Identity, inbox ở Core — MassTransit 8.5.12, giấy phép Apache-2.0). `SessionValidator` của Core kiểm khóa/dấu bảo mật trên bản sao; tài khoản chưa có (sự kiện chưa tới) thì thêm từ token; token phát sau lần đổi dấu cuối mà Core biết thì nhận. Dashboard đếm khách, đánh giá lấy tên từ bản sao. Khóa tài khoản không đổi dấu (mở khóa thì phiên cũ dùng lại được — như trước).
- **Building blocks mới:** `SharedKernel` (ApiResponse, BusinessException, PagedResult — chuyển từ Application, có global using), `Contracts` (sự kiện), `Messaging` (MassTransit + RabbitMQ + outbox). `ServiceDefaults` thêm phong bì/middleware lỗi (chuyển từ WebApi), `AddIchiEJwtAuthentication`, `MapIchiEHealthChecks` (`/health` sống + `/health/ready` đủ phụ thuộc).
- **Dữ liệu:** migration Core `MicroserviceG2_UserDirectory` (bỏ 5 khóa ngoại tới AspNetUsers, giữ cột `nvarchar(450)`, tạo UserDirectory + outbox/inbox, chép tài khoản; **không xóa** bảng AspNet* cũ). `scripts/microservice/migrate-identity.sql` chép tài khoản sang Identity (giữ mật khẩu) — đã chạy trên dev: 2/2 tài khoản, 0 lệch; mật khẩu admin chủ shop đã đổi vẫn giữ.
- **Đã kiểm trên máy dev:** đăng nhập `khach` trên MVC qua Gateway → Identity (token RS256), Hồ sơ (Identity) và Đơn hàng (Core) hiện đúng; token bị sửa → 401; `/health` 200, `/health/ready` 503 (chưa có RabbitMQ — đúng thiết kế).
- **Test:** `test/IchiEShop.Identity.Test` (33, chuyển 7 test tài khoản từ Core + test JWKS/sự kiện/khóa ký), Core 300 (token test tự ký bằng `TestTokens`, +3 test bản sao/sự kiện). Tổng **360**.
- **Chưa làm (chờ Docker):** chạy RabbitMQ thật để sự kiện đi giữa hai tiến trình; hiện đã kiểm bằng bus trong bộ nhớ của MassTransit.

### 4.32 Microservice G3 — Inventory service + saga đặt hàng (PR #42, 2026-10-27)

- **Service mới** `src/Services/Inventory/` (Domain / Application / Infrastructure / Api), cổng **5113**, CSDL `IchiE_Inventory`. Chuyển từ Core: màn Kho hàng (`/api/inventory/*`), nhà cung cấp (`/api/suppliers`), bảng tồn/phiếu kho. Route + JSON giữ nguyên; Gateway: cluster `inventory` → :5113.
- **Saga đặt hàng (choreography):** Core tạo đơn Pending + ghi `OrderPlaced` vào outbox cùng giao dịch; Inventory giữ hàng cho CẢ đơn hoặc không gì (`StockReservations` — mỗi đơn một lần) → `StockReserved` (Core ghi lịch sử "Kho đã giữ hàng") hoặc `StockReservationFailed` (Core tự hủy đơn, ghi lý do, hoàn coupon / lượt bán / món 2nd). Hủy đơn → `OrderCancelled` → kho trả đúng phần đã giữ. Hàng 2nd không qua kho.
- **Tồn chỉ một nơi quyết định (Inventory):** Core giữ `Products/ProductVariants.StockQuantity` làm bản sao (cập nhật bằng `ProductStockChanged` có số phiên bản — cột mới `Products.StockVersion`). Sửa sản phẩm/biến thể ở admin KHÔNG đổi tồn nữa: ô tồn kho chỉ dùng khi tạo (thành phiếu "Tồn ban đầu"), khi sửa thì chỉ đọc kèm gợi ý "đổi ở trang Kho hàng". Trang Kho hàng thêm 3 loại phiếu: Giữ hàng cho đơn / Trả hàng (đơn hủy) / Tồn ban đầu.
- **Đồng bộ danh mục → kho:** Core phát `ProductCatalogChanged` khi tạo/sửa/xóa sản phẩm, biến thể; cài mới thì phát toàn bộ sau khi nạp dữ liệu mẫu; Admin có `POST /api/products/catalog-sync` để phát lại.
- **Tách bản sao tài khoản thành thư viện** `BuildingBlocks/IchiEShop.UserDirectory` — Core và Inventory đều giữ bản sao riêng để kiểm phiên (khóa / dấu bảo mật).
- **Lỗi tìm ra nhờ test:** (1) outbox MassTransit mặc định `RepeatableRead` → 6 đơn tranh món cuối khóa chết nhau mãi → chuyển `ReadCommitted` + RowVersion; (2) hai `StockReserved` trùng xử lý cùng lúc ghi lịch sử 2 lần → cập nhật dòng đơn (RowVersion) để bên sau xung đột và thử lại.
- **Dữ liệu:** migration Core `MicroserviceG3_StockReplica` (bỏ FK Products→Suppliers, thêm StockVersion, **giữ** bảng Suppliers/StockMovements cũ). `scripts/microservice/migrate-inventory.sql` — đã chạy trên dev: 4 nhà cung cấp, 42 sản phẩm, 6 biến thể, tổng tồn 756 + 50 khớp hai bên.
- **Đã kiểm trên máy dev (chưa có RabbitMQ):** 5 tiến trình chạy; `/api/inventory`, `/api/suppliers` qua Gateway tới Inventory (401/403 đúng quyền); khách đặt rồi hủy đơn → outbox Core có OrderPlaced + OrderCancelled, tồn bản sao không bị Core tự trừ; đã dọn đơn thử + outbox.
- **Test:** `test/IchiEShop.Inventory.Test` (26 — gồm 6 đơn tranh món cuối trên SQL Server: đúng 1 giữ được), Core 297 (bỏ test kho/nhà cung cấp đã chuyển, +test saga/bản sao tồn/sự kiện danh mục), `test/IchiEShop.Testing` (tiện ích dùng chung). Tổng **383**.

### 4.33 Microservice G4 — Catalog service + bản sao danh mục (PR #43, 2026-10-27)

- **Service mới** `src/Services/Catalog/` (Domain / Application / Infrastructure / Api), cổng **5112**, CSDL `IchiE_Catalog`. Chuyển từ Core: `/api/products` (lọc, facets, chi tiết, ảnh, biến thể, catalog-sync), `/api/categories`, `/api/brands`, `/api/series`, ảnh `/uploads/products/**`. Route + JSON giữ nguyên; Gateway: cluster `catalog` → :5112 (route đánh giá `/api/products/{id}/reviews` vẫn về Core).
- **Core giữ bản sao danh mục** `CatalogProducts` / `CatalogVariants` / `CatalogCategories` (`CatalogReplicaService` + consumer `ProductCatalogChanged`, `CategoryCatalogChanged`, `ProductStockChanged`). 7 service của Core (đơn, yêu thích, đánh giá, dashboard, doanh thu, ký gửi) đọc bản sao thay vì bảng `Products`. Đơn / đánh giá / yêu thích bỏ khóa ngoại tới sản phẩm (chỉ giữ `ProductId`).
- **Quy tắc áp sự kiện:** sản phẩm mới lấy hết (cả tồn ban đầu, lượt bán, điểm); đã có thì cập nhật thông tin / giá / ảnh / biến thể nhưng GIỮ tồn (chỉ Inventory đổi) và lượt bán / điểm (Core quản); sự kiện cũ (`ChangedAt`) bỏ qua; xóa → ẩn bằng bộ lọc `IsDeleted`.
- **Sự kiện mới:** `CategoryCatalogChanged` (Catalog → Core), `ProductSalesChanged` (Core → Catalog, đặt +/hủy −), `ProductRatingAdjusted` (Core → Catalog, duyệt/ẩn đánh giá). `ProductCatalogChanged` thêm slug, danh mục, giá, ảnh chính, trạng thái…
- **Hàng cũ (Chợ 2nd):** chi tiết sản phẩm của Catalog không còn kèm `UsedOptions`. Core có `GET /api/consignment/used-options?slug=` (công khai); MVC `ProductDetailLoader` gọi thêm và ghép vào trang chi tiết + giỏ (chỉ khi giỏ có món 2nd).
- **Bỏ project `IchiEShop.Caching`** (MemoryCache) và `DataServiceBase`/`IDataService`: nhiều bản Catalog mỗi bản một cache sẽ trả dữ liệu cũ → giữ service không trạng thái.
- **Dữ liệu:** migration Core `MicroserviceG4_CatalogReplica` (bỏ 3 FK tới Products, tạo + đổ bản sao từ bảng cũ, **giữ** 6 bảng danh mục cũ — EF không quản lý nữa; seed Core vẫn ghi vào đó rồi đổ sang bản sao, SQL ở `Seed/CatalogReplicaFill.cs`). `scripts/microservice/migrate-catalog.sql` — đã chạy trên dev: 5 danh mục, 7 thương hiệu, 10 series, 42 sản phẩm, 119 ảnh, 6 biến thể khớp 3 bên (cũ / Catalog / bản sao). Dev không có ảnh sản phẩm tải lên nên không phải chép thư mục.
- **Đã kiểm trên máy dev (chưa có RabbitMQ):** Gateway → `/api/products`, `/api/categories` vào Catalog (log `[catalog]`), `/api/products/1/reviews` và `used-options` vào Core; trang chi tiết Wing Gundam Zero hiện "Hàng cũ (2nd) · 1 món"; thêm món 2nd vào giỏ → giá 250.000đ đúng từ Core; đã dọn giỏ thử. Không lỗi trong log.
- **Test:** `test/IchiEShop.Catalog.Test` (71: unit chuyển từ Core + sự kiện + tích hợp trên SQL Server CSDL `IchiE_Catalog_IntegrationTest`), Core 238 (test đặt hàng theo biến thể viết lại trên bản sao — `OrderVariantTests`; +bản sao danh mục, đặt hàng trên bản sao, lượt bán ±, hàng cũ theo slug). Tổng **395**.

### 4.34 Microservice G5 — Docker Compose + demo mở rộng / chịu lỗi (PR #44, 2026-10-27 — CHƯA merge)

- **Tệp mới** (trong `ichiE_Shop_API/`): `Dockerfile` (một file cho 6 tiến trình .NET, build nhiều tầng, chạy bằng người dùng thường, có curl cho health check), `.dockerignore`, `docker-compose.yml` (project `ichie`: sqlserver 2022, rabbitmq 3.13-management, identity, catalog, inventory, core, gateway :5100, mvc :5200; volume cho CSDL, ảnh tải lên, khóa Data Protection), `scripts/docker/init-env.ps1` (sinh `.env`: mật khẩu sa + RabbitMQ + khóa ký JWT — `.env` đã gitignore), `demo-scale.ps1` (đếm X-Instance), `demo-fault.ps1` (tắt Inventory → vẫn đặt được → bật lại → kho xử lý bù).
- **Code đổi:** `UseIchiEInstanceHeader` (ServiceDefaults; header `X-Instance` khi `App:InstanceHeader=true`) ở Core/Identity/Catalog/Inventory; Gateway `Gateway:DnsDiscovery` → `AddDnsDestinationResolver` (YARP 2.3, làm mới 10 giây) + cluster catalog `RoundRobin`; Catalog nạp mẫu dưới khóa `sp_getapplock` trên `master` (nhiều bản khởi động cùng lúc chỉ một bản nạp); MVC có `/health`.
- **Đã kiểm (không cần Docker):** `dotnet publish -c Release` cả 6 tiến trình; 142 đường dẫn ảnh trong dữ liệu mẫu + 32 file css/js trong view khớp ĐÚNG hoa/thường với file thật (container Linux phân biệt hoa/thường); `init-env.ps1` chạy được, `.env` bị gitignore; 3 script PowerShell không lỗi cú pháp; MVC `/health` 200; test 398/398.
- **Đã chạy thật 30/10/2026** (Docker Desktop 29.9.2 + WSL 3.0.3): 8 container *healthy*; Gateway định tuyến đúng (sản phẩm/danh mục → Catalog, đánh giá/hàng cũ/banner → Core, route cần đăng nhập trả 401); trang chủ MVC hiển thị bình thường; `--scale catalog=3` chia tải 10/10/10 (30 yêu cầu) và 20/20/20 (60 yêu cầu); demo chịu lỗi đạt — tắt kho vẫn đặt được đơn `ICE261029702081`, bật lại thì đơn có lịch sử "Kho đã giữ hàng". Bảng số liệu cho báo cáo: `kien-truc-microservice.md` §8.1.
- **3 lỗi tìm ra khi chạy thật, đã sửa trong PR #44:** (1) 6 image build song song dùng chung bộ đệm NuGet → hỏng build, thêm `sharing=locked`; (2) **mọi route 502** — `ENTRYPOINT ["sh","-c",…]` làm shell Linux loại bỏ biến môi trường có dấu gạch ngang (`…Destinations__catalog-1__Address`), Gateway dùng nhầm `localhost` trong appsettings → chuyển sang `ENTRYPOINT ["dotnet"]` + `command` trong compose; (3) `demo-scale.ps1` đọc header kiểu mảng ở PowerShell 5.1.
- **Dọn sau demo:** đơn thử `ICE261029702081` nằm trong CSDL của Docker (volume riêng, không đụng CSDL dev trên máy) — hủy ở trang Admin, hoặc `docker compose down -v` để xóa sạch toàn bộ dữ liệu Docker.

### 4.35 Microservice G6 — tài liệu bảo vệ (PR #45, 2026-10-30)

- **`docs/so-do.md` vẽ lại theo kiến trúc mới:** §4 sequence đặt hàng nay là **saga qua sự kiện** (Core tạo đơn + ghi outbox trong cùng giao dịch → RabbitMQ → Inventory giữ hàng → báo lại; nhánh thiếu hàng thì đơn tự hủy); §5 sequence đăng nhập nay đi qua Gateway + Identity ký RS256 + JWKS + bản sao `UserDirectory`; §6 ERD thêm **§6.1 ranh giới 4 CSDL** (sơ đồ + bảng "bản gốc ở đâu, bản sao ở đâu, cập nhật bằng sự kiện nào") và ghi rõ quan hệ nào không còn khóa ngoại vì đi xuyên service.
- **Hai sơ đồ mới:** §8 **triển khai** (8.1 Docker Compose với 3 bản Catalog, 8.2 IIS + Cloudflare) và §9 **kiến trúc trước / sau khi tách** đặt cạnh nhau.
- **`kien-truc-microservice.md` §9:** bảng so sánh 10 tiêu chí trước/sau (tiến trình, CSDL, mở rộng, chịu lỗi, triển khai, số test…), bảng **7 đánh đổi** kèm cách đã xử lý (nhất quán sau cùng, dữ liệu trùng, vận hành phức tạp, khó lần theo lỗi, outbox, xử lý lặp…), mục "những gì KHÔNG đổi" và "nếu làm tiếp".
- **`doi-chieu-de-cuong.md`:** đổi theo tên đề tài microservice, thêm bảng **đối chiếu riêng cho yêu cầu "tối ưu mở rộng ứng dụng microservice"** (6 dòng, mỗi dòng trỏ tới bằng chứng/số đo), thêm cột **Service** vào bảng FR ĐATN, cập nhật NFR-02/04/05/06 theo kiến trúc mới, cập nhật mục "hướng phát triển".
- **Đã kiểm 12/12 sơ đồ Mermaid vẽ được** bằng Mermaid 11 chạy thật trong trình duyệt (parse + render). Bắt được 2 lỗi: dấu `;` trong câu thoại của sequence làm Mermaid hiểu là hết câu, và nhãn chứa `http://` bị hiểu thành link markdown ("Unsupported markdown: link") — đã sửa cả hai.
- README + `kiem-thu-thu-cong.md` cập nhật số test (398) và bảng tài liệu.

### 4.36 Rà soát toàn hệ thống sau microservice (PR #47, 2026-10-30)

- **Phạm vi:** build + 407 test + quét lỗ hổng; giao diện khách (85 liên kết, 77 tệp tĩnh, lỗi JavaScript, tràn ngang ở 375px); 27 trang quản trị; 4 luồng xuyên service chạy bằng dữ liệu thật; log của cả 6 tiến trình.
- **LỖI THẬT tìm ra — service chết khi khởi động lại cụm.** SQL Server báo "khỏe" (trả lời được trên `master`) trước khi các CSDL người dùng khôi phục xong → EF tưởng CSDL chưa có, phát lệnh `CREATE DATABASE`, tới lúc chạy thì CSDL đã online → lỗi 1801 *"Database ... already exists"* và **cả 4 service cùng chết một lần**. Docker tự chạy lại nên che mất; trên IIS service sẽ nằm im. Sửa: `DatabaseStartup.MigrateWithRetryAsync` (`BuildingBlocks/IchiEShop.Messaging`) — thử lại khi gặp mã lỗi "CSDL chưa sẵn sàng" (1801, 4060, 18401, hết giờ…), chờ tăng dần tối đa 10 giây, tối đa 12 lần; dùng ở cả 4 service. **Kiểm chứng:** khởi động lại cụm, số lần container phải chạy lại **1 → 0**, không còn dòng lỗi. Thêm 9 test (`DatabaseStartupTests`).
- **Kết quả các luồng xuyên service** (chạy thật rồi trả lại nguyên trạng): sửa sản phẩm ở Catalog → bản sao Core cập nhật sau ~5 giây; nhập kho 27 → 34 khớp ở cả 3 nơi; đặt hàng → lịch sử "Đã đặt hàng" + "Kho đã giữ hàng", tồn 34 → 32 khớp 3 nơi, lượt bán đồng bộ; hủy đơn → tồn hoàn 34, lượt bán về 0; outbox của cả 4 CSDL rỗng.
- **Giao diện:** không có liên kết hỏng, không thiếu ảnh/CSS/JS, không lỗi JavaScript của hệ thống (4 cảnh báo 404 trên console là do môi trường kiểm thử chặn CDN ngoài — Google Fonts và Font Awesome, không phải lỗi hệ thống); không trang nào tràn ngang ở 375px, kể cả các trang quản trị nhiều cột.
- **Đã dọn 9,5 MB thư viện không dùng** (PR #48): `wwwroot/lib` (Bootstrap, jQuery, jQuery Validation — rác từ khuôn mẫu mặc định của ASP.NET Core) và `Views/Shared/_ValidationScriptsPartial.cshtml` (tệp mồ côi, chỉ nó trỏ tới `/lib/` nhưng không view nào gọi). Kiểm trước khi xóa bằng 7 cách: 39 trang HTML không có chuỗi `/lib/`·`bootstrap`·`jquery`; lúc chạy `window.jQuery` và `window.bootstrap` đều `undefined`; chỉ 3 tệp JS được nạp (aos, main, enhance); không `@import` CSS; không có libman/bundleconfig; `$` trong `main.js` là hàm rút gọn tự viết cho `querySelector` (dòng 4) chứ không phải jQuery. Sau khi xóa: build sạch, 407 test xanh, 38 trang vẫn 200, không tài nguyên nào lỗi, giao diện và icon nguyên vẹn. **Hệ quả cần biết:** các biểu mẫu chỉ kiểm dữ liệu ở máy chủ, không kiểm tại trình duyệt (vốn đã vậy từ trước, không phải do xóa).
- **Việc CHƯA làm, chờ chủ dự án quyết:** giới hạn tần suất ở Gateway (R42) — hiện chỉ chặn ở lớp giao diện MVC, gọi thẳng Gateway thì chưa bị chặn.

### 4.37 Gửi thư thật qua SMTP (PR #50, 2026-11-02)

- **Trước:** chỉ có thư "quên mật khẩu", và nó được ghi ra file HTML trong `mail-outbox/` chứ không gửi đi đâu.
- **Nay:** khai báo `Email:Smtp:Host` thì gửi **THẬT** qua SMTP (thư viện **MailKit 4.18.2**); để trống thì vẫn ghi ra file như cũ — không khai báo gì thì hệ thống chạy y hệt trước, không ảnh hưởng ai đang dùng.
- **Cấu hình:** `Email:From` và `Email:Smtp` (`Host`, `Port`, `User`, `Password`, `Security`). `Security` mặc định là `Auto`: cổng 465 dùng SSL ngay từ đầu, cổng khác dùng STARTTLS nếu máy chủ hỗ trợ — chạy được với cả Gmail lẫn máy chủ thư thử không mã hóa. **Mật khẩu chỉ đặt ở user-secrets / biến môi trường**, appsettings để trống.
- **Máy chủ thư thử trong Docker (Mailpit `v1.33.0`):** nhận thư thật qua SMTP rồi giữ lại cho xem ở <http://localhost:5080>, không gửi ra internet — nhờ vậy demo được luồng gửi thư thật mà không cần tài khoản mail thật.
- **Đã kiểm chạy thật:** gọi quên mật khẩu qua Gateway → thư tới hộp thư thử, người gửi `no-reply@ichie.vn`, tiêu đề và nội dung tiếng Việt hiển thị đúng, nút "Đặt lại mật khẩu" mở ra biểu mẫu với token còn hiệu lực. Thêm 11 test (`MailSenderTests`) → Identity 44, tổng 418.
- **Hai bẫy gặp khi kiểm:** (1) `docker compose up -d` KHÔNG dựng lại image — phải `docker compose build <service>` hoặc thêm `--build`, nếu không vẫn chạy mã cũ (mất 20 phút mới nhận ra); (2) tiếng Việt trong PowerShell 5.1 hiện ra chữ rác dù thư hoàn toàn đúng — phải mở bằng trình duyệt mới đánh giá được.
- **Thư đơn hàng:** làm tiếp ở PR #51 (§4.38).

### 4.38 Thư đơn hàng (PR #51, 2026-11-02)

- **Tách phần gửi thư thành thư viện dùng chung** `BuildingBlocks/IchiEShop.Mail` (`IMailSender`, `MailOptions`, `FileMailSender`, `SmtpMailSender`, `AddIchiEMail`) — trước đó nằm trong Identity. Nay Identity và Core cùng dùng, không lặp mã.
- **Khách nhận 5 loại thư:** *đã nhận đơn* (khi đặt), *đã xác nhận*, *đang giao*, *đã giao thành công*, *đã hủy*. Trạng thái khác không gửi. Khách vãng lai không để email thì bỏ qua, không coi là lỗi.
- **Thư đi qua outbox, không gửi thẳng:** Core ghi sự kiện `OrderMailRequested` vào outbox **trong cùng giao dịch với đơn**, một consumer của chính Core nhận rồi gửi. Nhờ vậy khách không phải chờ máy chủ thư, và máy chủ thư lỗi thì thư được gửi bù chứ không mất. Sự kiện chỉ mang mã đơn + loại thư; nội dung đọc lại từ CSDL lúc gửi nên luôn khớp trạng thái mới nhất.
- **Nội dung thư:** bảng sản phẩm (tên, biến thể, số lượng, thành tiền), tạm tính, phí vận chuyển, giảm giá, tổng cộng theo định dạng tiền Việt; mã đơn, người nhận, địa chỉ, phương thức thanh toán. Mọi dữ liệu người dùng đều được mã hóa HTML (có test chèn `<script>`).
- **Đã kiểm chạy thật trong Docker:** đặt một đơn qua Gateway → thư "Đã nhận đơn hàng" tới ngay, nội dung và tiếng Việt đúng; đổi trạng thái Confirmed → Delivering → Completed thì nhận thêm 3 thư tương ứng; hủy đơn thử xong tồn hoàn đúng (9 ở cả 3 nơi), outbox rỗng.
- **Test:** 9 test mới (`OrderMailServiceTests`) → Core 256, tổng **427**.

### 4.39 Thanh toán VNPay — môi trường thử (PR #52, 2026-12-07)

- **Bối cảnh:** chủ dự án báo MoMo sandbox ngừng hỗ trợ nhà phát triển → chọn **VNPay sandbox** (đăng ký bằng email ở `sandbox.vnpayment.vn/devreg`). MoMo giữ nguyên kiểu cũ (admin xác nhận tay).
- **Luồng:** Thanh toán chọn "Cổng VNPay" → MVC `POST api/payments/vnpay/{mã đơn}` (Core giữ chuỗi bí mật, ký HMAC-SHA512 chuẩn 2.1.0) → chuyển khách sang trang VNPay → VNPay đưa khách về `/Checkout/VnPayReturn` và gọi IPN → Core kiểm chữ ký, mã website, số tiền → đơn `Paid`, lịch sử "Đã xác nhận thanh toán · Cổng VNPay" kèm mã giao dịch VNPay, thư "Đã nhận thanh toán" (loại thư mới `PaymentReceived`). Thất bại/khách hủy → ghi lý do tiếng Việt ("Khách hủy giao dịch", "Tài khoản không đủ số dư"…), đơn vẫn chờ, có nút **Thanh toán qua VNPay** ở trang thành công và trang chi tiết đơn.
- **Dữ liệu:** bảng mới `PaymentTransactions` (migration `AddPaymentTransactions`) — mỗi lần bấm một dòng với `TxnRef` = mã đơn + giờ (VNPay không cho trùng trong ngày), lưu mã phản hồi, mã GD VNPay, ngân hàng, giờ trả. Đơn `Order` không đổi cấu trúc.
- **An toàn:** chỉ tin dữ liệu có chữ ký đúng + đúng mã website + đúng số tiền (×100); xử lý trùng (IPN và trang quay về cùng đến) không ghi hai lần — đụng `RowVersion` của đơn, bên sau nhận "02 đã xác nhận"; quyền tạo đường dẫn như quyền xem đơn (chủ đơn / nhân viên / đúng SĐT người nhận, sai → 404); khách trả tiền cho đơn đã hủy → vẫn ghi nhận tiền + ghi chú "cần hoàn tiền".
- **IPN:** Core `GET api/payments/vnpay/ipn` trả đúng `{"RspCode","Message"}` (dùng `JsonResult` để `ApiResponseWrapperFilter` không bọc); Web MVC có `GET /Checkout/VnPayIpn` chuyển tiếp — dùng khi chỉ MVC được mở công khai qua Cloudflare Tunnel. Máy cá nhân không nhận IPN; trang quay về vẫn xác nhận được (cùng dữ liệu đã ký).
- **Cấu hình:** `VnPay:TmnCode`, `VnPay:HashSecret` (user-secrets / `.env`: `VNPAY_TMN_CODE`, `VNPAY_HASH_SECRET`), `VnPay:ReturnUrl`, `VnPay:PaymentUrl`. Chưa đặt khóa thì nút VNPay báo "cổng chưa được cấu hình", đơn vẫn lưu. Hướng dẫn: `ichiE_Shop_API/docs/trien-khai.md` §4.1e.
- **Test:** +18 test đơn vị (`VnPayServiceTests`: vector HMAC-SHA512 chuẩn, mã hóa giống VNPay, giờ Việt Nam, tạo đường dẫn, sai chữ ký/sai mã website/sửa số tiền sau khi ký → 97, sai tiền → 04, không thấy → 01, gửi trùng → 02, khách hủy rồi thanh toán lại, trả tiền đơn đã hủy) + 1 test tích hợp đi hết luồng qua HTTP trên SQL Server thật → Core 275, tổng **446**.
- ~~**Chờ chủ dự án:** đăng ký VNPay sandbox và tự đặt 2 khóa~~ — **xong 11/12/2026**, xem §4.47 (kèm hạn chế của môi trường thử).

### 4.40 Quên mật khẩu bằng mã OTP qua email (PR #53, 2026-12-09)

- **Yêu cầu chủ dự án:** thay liên kết đặt lại mật khẩu bằng **mã OTP gửi về mail** để đổi mật khẩu.
- **Luồng:** `/Auth/Login#forgot` (trang đăng nhập admin có thêm liên kết "Quên mật khẩu?") → nhập email → Identity gửi thư chứa **mã 6 số** → ngay trong ô đó hiện bước 2: nhập mã + mật khẩu mới + xác nhận → đổi xong tự về ô đăng nhập. Có nút **Gửi lại mã** (đếm ngược 60 giây, khớp giới hạn gửi lại của API) và **Đổi email**. Liên kết `/Auth/ResetPassword?token=…` trong thư cũ tự chuyển về ô quên mật khẩu.
- **An toàn:** mã sinh bằng `RandomNumberGenerator`, chỉ lưu bản băm SHA-256 gắn Id tài khoản trong `IMemoryCache` của Identity; hết hạn 10 phút; dùng xong là hủy; sai 5 lần là hủy (kể cả mã đúng sau đó); mọi trường hợp lỗi (sai, hết hạn, đã dùng, email lạ, tài khoản khóa) trả **cùng một thông báo** → không dò được email nào có tài khoản; mã không nằm trong tiêu đề thư (tiêu đề hiện trên màn hình khóa); mật khẩu yếu bị từ chối nhưng mã vẫn dùng lại được. Mã đúng → Identity tự sinh token đặt lại nội bộ rồi đổi mật khẩu như trước (đổi dấu bảo mật → Core từ chối token đăng nhập cũ; gỡ khóa đăng nhập sai nhiều lần).
- **Hạn chế đã biết:** mã nằm trong bộ nhớ một tiến trình Identity — khởi động lại Identity thì mã đang chờ mất (khách bấm "Gửi lại mã"); nếu sau này chạy nhiều bản Identity phải chuyển sang bộ nhớ đệm phân tán (Redis) hoặc bảng CSDL.
- **API đổi:** `POST api/auth/reset-password` nhận `{ email, code, newPassword }` (bỏ `token`); `App:PublicUrl` của Identity không còn dùng.
- **Đã kiểm chạy thật trong Docker:** tạo tài khoản thử → gửi mã → thư tới Mailpit (tiêu đề không có mã, không còn liên kết) → nhập mã sai bị từ chối → mã đúng đổi được → mật khẩu mới đăng nhập 200, mật khẩu cũ 400, dùng lại mã 400.
- **Test:** viết lại `AccountRecoveryServiceTests` (17 ca: gửi mã, chống dò, giới hạn gửi lại, mã sai/hết hạn/đã dùng/của tài khoản khác, 5 lần sai hủy mã, 4 lần sai rồi đúng vẫn được, mật khẩu yếu giữ mã, gỡ khóa đăng nhập…) + test tích hợp đi hết luồng qua HTTP → Identity 46, tổng **448**.

### 4.41 Docker gửi thư Gmail thật qua cấu hình .env (PR #54, 2026-12-09)

- **Vấn đề chủ dự án gặp:** quên mật khẩu không thấy thư về Gmail. Không phải lỗi code — nhật ký ghi *"Đã gửi thư tới …@gmail.com qua mailserver:1025"*: `docker-compose.yml` ghi cứng máy chủ thư của Identity và Core là **Mailpit** (thư thử, chỉ xem ở http://localhost:5080).
- **Sửa:** khối `x-mail-env` trong `docker-compose.yml` đọc `SMTP_HOST/PORT/SECURITY/USER/PASSWORD/FROM` từ `.env`, mặc định vẫn là Mailpit (không khai báo gì thì chạy y như cũ). Identity và Core dùng chung khối này (`<<: [*service-env, *mail-env]`).
- **Script `scripts/docker/set-gmail-smtp.ps1`:** chủ dự án tự chạy — hỏi địa chỉ Gmail, mật khẩu ứng dụng (gõ ẩn, tự bỏ khoảng trắng), tên người gửi; ghi các dòng `SMTP_*` vào `.env`, giữ nguyên các khóa khác; `-Off` để quay về Mailpit. Mật khẩu không đi qua chat/git.
- **Đã kiểm:** `docker compose config` ra đúng giá trị mặc định (Mailpit) và giá trị Gmail mẫu; tạo lại container identity/core → biến môi trường đúng, gửi mã quên mật khẩu vẫn tới Mailpit; chạy thử `-Off` trên file `.env` giả (giữ nguyên các khóa khác).
- **Còn lại từ review PR #53 (chưa sửa):** ~~giới hạn số mã/lần sai theo tài khoản~~ (đã sửa ở PR #55, §4.42); gửi thư đồng bộ làm lộ email có tài khoản qua thời gian phản hồi; gửi lỗi vẫn báo "đã gửi"; vài điểm trải nghiệm (đổi email, mã cũ hết tác dụng khi gửi lại, mất mã khi khởi động lại Identity, admin quên mật khẩu về trang khách).
- **Hướng dẫn:** `ichiE_Shop_API/docs/trien-khai.md` §4.1b mục "Chạy bằng Docker Compose".

### 4.42 Chặn đoán mã OTP theo tài khoản (PR #55, 2026-12-09)

- **Lỗ hổng (review PR #53):** giới hạn 5 lần sai chỉ tính cho từng mã, mà cứ 60 giây xin được mã mới, và `/api/auth/*` gọi thẳng được qua Gateway không giới hạn → kẻ xấu đoán mãi được (~7.200 lần/ngày, ~0,7%/ngày trúng một tài khoản).
- **Sửa trong `AccountRecoveryService` (Identity), theo từng tài khoản:** tối đa **5 mã/giờ** (cũng chặn spam hộp thư người khác); nhập sai **dồn qua mọi mã 10 lần trong 24 giờ** → khóa quên mật khẩu của tài khoản đó 24 giờ: không gửi mã mới, mã nào cũng bị từ chối. Mọi trường hợp vẫn trả cùng phản hồi (200 khi xin mã, cùng một thông báo khi đổi) → không lộ tài khoản; ghi cảnh báo vào nhật ký khi khóa. Kẻ đoán chỉ còn ~10 lần/ngày trên 1.000.000 khả năng. Đăng nhập bằng mật khẩu cũ không ảnh hưởng.
- **Không làm giới hạn theo IP ở Gateway:** mọi yêu cầu từ web đi qua MVC chung một IP → chặn theo IP sẽ chặn cả shop; giới hạn theo tài khoản đã đủ cho kiểu tấn công này.
- **Đánh đổi:** người lạ có thể cố tình nhập sai 10 lần để khóa chức năng quên mật khẩu của một tài khoản trong 24 giờ (không chiếm được tài khoản, chủ tài khoản vẫn đăng nhập bằng mật khẩu cũ). Bộ đếm nằm trong bộ nhớ Identity — khởi động lại Identity là xóa.
- **Test:** +4 (`AccountRecoveryServiceTests`: vượt 5 mã/giờ thì dừng gửi và mở lại sau 1 giờ; sai dồn 10 lần qua 2 mã thì khóa rồi mở sau 24 giờ; khóa theo từng tài khoản; 9 lần sai vẫn đổi được) → Identity 50, tổng **452**.

### 4.43 Thiết kế lại thư gửi khách (PR #56, 2026-12-09)

- **Vì sao:** chủ shop nhận thư đơn hàng thật qua Gmail (PR #54) thấy thư chỉ là bảng chữ đơn giản, không logo, không ảnh; muốn thư hóa đơn đẹp và có sẵn mẫu cho thư giới thiệu sản phẩm / quảng cáo sau này.
- **Khung chung `MailLayout`** (`IchiEShop.Mail`): đầu thư có logo (ảnh 144px ~9KB gắn sẵn trong thư viện, thu nhỏ từ `ichie-logo.jpg`), thẻ trắng bo góc với dải màu xanh → cam của website, nhãn trạng thái, khối "Cần hỗ trợ?" (trả lời thư / hotline / email), chân thư nói vì sao khách nhận thư. Viết kiểu thư điện tử (bảng lồng + style nội tuyến), rộng tối đa 600px, điện thoại tự xếp cột. Có dòng xem trước (preheader) và **bản chữ thường** đi kèm (`MailText.FromHtml`).
- **Thư đơn hàng** (đặt / đã thanh toán / xác nhận / đang giao / hoàn tất / hủy): thanh tiến trình 4 bước (đơn hủy thì thay bằng khung đỏ), ô Mã đơn · Ngày đặt (giờ VN) · Thanh toán (trạng thái trả tiền), **ảnh từng sản phẩm** + SL × đơn giá, bảng tiền (miễn phí vận chuyển ghi "Miễn phí"), thông tin giao hàng, nhắc thanh toán khi đơn VNPay chưa trả, nút "Xem chi tiết đơn hàng" (thành viên) hoặc hướng dẫn tra đơn bằng mã + SĐT (khách vãng lai). Tên khách viết hoa chữ đầu.
- **Ảnh sản phẩm gắn thẳng vào thư** (`IMailImageSource` → MailKit LinkedResources, `cid:`) vì website đang chạy trên máy mình — Gmail không tải được ảnh `localhost`. Trong Docker, Core tải ảnh qua `http://mvc:8080` (ảnh seed) / `http://gateway:8080` (ảnh tải lên); tối đa 8 ảnh, mỗi ảnh ≤400KB, lỗi ảnh nào bỏ ảnh đó (thư vẫn gửi). Có tên miền thì đặt `Email__EmbedImages=false` để dùng liên kết ảnh.
- **Thư mã OTP** dùng cùng khung (mã chữ to trong ô riêng, cảnh báo không chia sẻ mã; dòng xem trước không chứa mã).
- **Mẫu thư giới thiệu sản phẩm** `PromoMailTemplate`: nhãn chiến dịch, banner, mã giảm giá khung đứt nét, lưới sản phẩm 2 cột (giá gạch + % giảm tự tính, nhãn Pre-order), nút kêu gọi, liên kết **hủy nhận tin** (bắt buộc khi gửi hàng loạt — NĐ 91/2020). ~~Chưa có chức năng gửi hàng loạt~~ → đã làm ở PR #57 (§4.44).
- Nhật ký gửi thư giờ ghi cả **câu trả lời của máy chủ thư** (Gmail: `2.0.0 OK … gsmtp`) để đối chiếu khi khách báo không nhận được.
- **Test:** +20 (`MailLayoutTests` 11: logo, khung, bản chữ, MIME có ảnh cid, xem trước file, đổi URL ảnh nội bộ, thư khuyến mãi; `OrderMailServiceTests` +6: ảnh sản phẩm + bỏ ảnh lỗi, nút theo loại khách, đơn hủy, nhắc thanh toán, mã hóa tên sản phẩm; sửa 2 test cũ theo giao diện mới) → **472/472** (Core 281, Identity 64).

### 4.44 Gửi thư quảng cáo hàng loạt (PR #57, 2026-12-09)

- **Vì sao:** chủ shop muốn gửi thư giới thiệu sản phẩm / mã giảm giá cho nhiều khách (mẫu thư đã có từ PR #56). Làm theo **Nghị định 91/2020** về chống thư rác: chỉ gửi người **đồng ý trước**, tiêu đề có nhãn **[QC]** ở đầu, **mọi thư có cách từ chối**, **≤3 thư quảng cáo / địa chỉ / 24 giờ**.
- **Đăng ký 2 bước (double opt-in):** form "Đăng ký nhận tin" ở chân trang (trước đây gửi vào hộp Liên hệ) giờ gọi `/Newsletter/Subscribe` → Core tạo bản ghi **Chờ xác nhận** và gửi thư "Xác nhận đăng ký"; khách bấm nút trong thư (`/Newsletter/Confirm?token=`) mới thành **Đang nhận tin**. Chặn việc nhập email người khác. Câu trả lời luôn như nhau (không dò được email nào đã đăng ký); thư xác nhận không gửi lại cho cùng địa chỉ trong 10 phút và tối đa 60 thư/giờ cho cả shop (chống lợi dụng form để đốt hạn mức Gmail); MVC giới hạn 8 lần/phút/IP. Dưới form có dòng nói rõ sẽ có thư xác nhận, tối đa 3 thư/ngày, hủy bất cứ lúc nào.
- **Hủy nhận tin:** liên kết riêng từng người cuối mỗi thư → trang `/Newsletter/Unsubscribe?token=` hiện email đã che (`ru•••@gmail.com`) và nút "Hủy nhận tin" (**bấm mới hủy** — trình quét liên kết của hộp thư mở GET không làm khách bị hủy nhầm). Thư còn có header `List-Unsubscribe` + `List-Unsubscribe-Post: One-Click` (RFC 8058) → Gmail/Outlook hiện nút "Hủy đăng ký" cạnh tên người gửi, bấm là POST thẳng `/Newsletter/OneClick?token=` (không cookie/CSRF, mã trong liên kết là thứ xác thực). Hủy rồi đăng ký lại phải xác nhận lại; mã giữ nguyên nên liên kết trong thư cũ vẫn dùng được. Thư đơn hàng/OTP không bị ảnh hưởng.
- **Admin → "Thư quảng cáo"** (`/Admin/Newsletter`): thẻ số liệu (đang nhận tin / chờ xác nhận / đã gửi 24h ÷ hạn mức), danh sách chiến dịch + tiến độ. **Soạn thư**: tiêu đề (hệ thống tự gắn `[QC]`, gõ sẵn cũng tự bỏ để khỏi trùng), nhãn nhỏ, tiêu đề lớn, đoạn giới thiệu (giữ xuống dòng), mã giảm giá + điều kiện, nút + liên kết (chỉ nhận đường dẫn trong shop `/…` hoặc http(s) — chặn `javascript:`, `//host`), **chọn tối đa 6 sản phẩm** bằng ô tìm kiếm; khung **xem trước bên phải cập nhật khi gõ** (iframe `sandbox`). **Chi tiết chiến dịch**: gửi thử tới email bất kỳ (tiêu đề thêm "(thư thử)"), danh sách kiểm luật, nút **"Gửi tới N người"** (chỉ **Admin**; Staff soạn/gửi thử được), đang gửi thì có thanh tiến độ tự cập nhật 4 giây/lần và nút **Dừng gửi**. Bản nháp sửa/xóa được; đã bấm gửi thì khóa nội dung, giữ lại làm nhật ký (và để tính hạn mức 3 thư/24 giờ). **Người đăng ký**: lọc trạng thái, tìm email, xuất CSV, hủy nhận tin hộ khách.
- **Bộ gửi chạy nền trong Core** (`MailCampaignWorker` + `MailCampaignSender`): bấm gửi = chốt danh sách người **Đang nhận tin** vào bảng `MailCampaignRecipients` (một dòng/người = nhật ký gửi). Mỗi nhịp gửi **một** thư rồi nghỉ `SendIntervalMs` (1,5 giây); trước khi gửi kiểm lại người nhận còn nhận tin không (hủy giữa chừng → "bỏ qua"), đủ 3 thư/24h thì **hoãn tới lúc thư cũ nhất ra khỏi cửa sổ 24 giờ** rồi gửi bù; cả shop đủ `DailyLimit` (300) thư/24h thì nghỉ 5 phút hỏi lại; Gmail báo hết hạn mức (`5.4.5`/quota) thì hoãn 1 giờ, không tính là lần thử; lỗi khác thử lại sau 5/10 phút, quá `MaxAttempts` (3) thì "lỗi". Dựng thư + tải ảnh **một lần cho cả chiến dịch** (bộ nhớ đệm 30 phút), liên kết hủy thay theo từng người. "Giành" từng dòng bằng concurrency token trên cột `Status` → chạy nhiều bản Core không gửi trùng; tiến trình chết giữa chừng thì dòng kẹt "Đang gửi" quá 10 phút tự trả về hàng chờ. Bấm gửi đánh thức bộ gửi ngay (không chờ nhịp 10 giây).
- **Dữ liệu:** migration `AddNewsletter` (Core DB) — `NewsletterSubscribers` (email duy nhất, mã 48 ký tự hex ngẫu nhiên), `MailCampaigns` (RowVersion), `MailCampaignRecipients` (duy nhất theo chiến dịch + người nhận); 3 check constraint trạng thái. API: `api/newsletter/*` (subscribe/confirm/subscription/unsubscribe công khai; subscribers/stats Admin+Staff), `api/mail-campaigns/*` (Admin+Staff; `start`/`cancel` chỉ Admin).
- **Cấu hình** mục `Newsletter` (`ichiE_Shop_API/docs/trien-khai.md`): `SubjectLabel`, `DailyLimit`, `MaxPerSubscriberPerDay`, `SendIntervalMs`, `MaxAttempts`, `ConfirmResendMinutes`, `ConfirmPerHourLimit`, `WorkerEnabled`.
- **Đã chạy thật trên Docker** (Core trỏ tạm Mailpit để không gửi thư thật qua Gmail của shop): đăng ký ở chân trang → thư xác nhận → bấm xác nhận → Admin soạn thư 3 sản phẩm, xem trước, gửi thử, gửi hàng loạt → thư tới Mailpit với tiêu đề `[QC] …`, 4 ảnh gắn kèm, header `List-Unsubscribe`, liên kết hủy riêng; mô phỏng nút "Hủy đăng ký" của Gmail (POST không cookie) → 200, trang hủy hiện "Bạn đã hủy nhận tin". Dữ liệu thử còn lại: người đăng ký `khach-thu@ichie.test` (đã hủy) và chiến dịch #1.
- **Còn lại / lưu ý:** liên kết trong thư trỏ `SHOP_PUBLIC_URL` (hiện `http://localhost:5200` → chỉ bấm được trên máy shop; Gmail chỉ hiện nút "Hủy đăng ký" khi liên kết là https công khai) — có tên miền thì đặt `SHOP_PUBLIC_URL`. Xác nhận đăng ký bằng GET (một số máy quét liên kết của công ty có thể tự xác nhận — chấp nhận được, khách vẫn hủy được bất cứ lúc nào). Gmail cá nhân giới hạn ~500 thư/ngày (tính cả thư đơn hàng) nên `DailyLimit` mặc định 300; danh sách lớn nên chuyển sang dịch vụ gửi thư chuyên dụng.
- **Test:** +22 (`NewsletterTests` 20: đăng ký/chuẩn hóa email, không gửi dồn, giới hạn giờ, lỗi SMTP, xác nhận/hủy/đăng ký lại, che email, kiểm nội dung chiến dịch + chặn liên kết xấu, xem trước, chốt người nhận, khóa sửa sau khi gửi, gửi từng người có nhãn + header + ảnh dựng một lần, bỏ qua người vừa hủy, 3 thư/24h, hạn mức ngày, thử lại rồi lỗi, hạn mức Gmail, dừng chiến dịch + trả dòng kẹt, thống kê; `MailLayoutTests` +2: header hủy một chạm trong MIME, giữ xuống dòng + mã hóa đoạn giới thiệu) → **494/494** (Core 301, Identity 66, Catalog 73, Gateway 28, Inventory 26).

### 4.45 Đăng nhập bằng Google (PR #58, 2026-12-10)

- **Vì sao:** chủ shop muốn khách đăng nhập nhanh bằng Google (trước đây nút Google/Facebook của bản thiết kế đã gỡ vì chưa tích hợp).
- **Cách làm — chỉ cần Client ID, không client secret:** trang `/Auth/Login` tải thư viện "Sign in with Google" (Google Identity Services) và vẽ nút chính thức của Google: ô Đăng nhập "Tiếp tục với Google", ô Đăng ký "Đăng ký bằng Google". Bấm → cửa sổ Google → trình duyệt nhận **ID token** → `POST /Auth/Google` (antiforgery + giới hạn 10 lần/phút/IP) → Identity `POST /api/auth/google`. `GoogleTokenValidator` (Identity) kiểm chữ ký RS256 bằng khóa công khai Google (tải từ tài liệu OpenID của `accounts.google.com`, tự làm mới; gặp khóa lạ thì tải lại một lần), người phát, **đúng Client ID của shop**, còn hạn; email phải được Google xác minh.
- **Tài khoản (`GoogleSignInService`):** mã Google (`sub`) đã liên kết → đăng nhập; email mới → **tạo tài khoản Khách hàng** (tên đăng nhập = email, họ tên lấy từ Google, chưa có mật khẩu) + liên kết, phát `UserAccountChanged` qua outbox như đăng ký thường; email **đã có tài khoản mật khẩu** → **không tự liên kết**, ô Đăng nhập chuyển sang bước "nhập mật khẩu tài khoản này một lần để liên kết" (điền sẵn email, có nút bỏ qua). Lý do: đăng ký bằng mật khẩu ở ichiE không xác minh email → tự liên kết theo email sẽ cho phép chiếm tài khoản trước (tạo sẵn tài khoản bằng Gmail của người khác). Nhập sai tính chung bộ đếm khóa đăng nhập. Tài khoản **nhân viên/quản trị** và tài khoản **bị khóa** bị từ chối. Một tài khoản chỉ liên kết một Google. Liên kết lưu ở bảng `AspNetUserLogins` có sẵn của ASP.NET Identity — **không cần migration**.
- **Đặt mật khẩu cho tài khoản Google:** `AuthResponseDto` thêm `HasPassword`, `ExternalLogins`; `change-password` cho phép bỏ trống mật khẩu hiện tại **khi tài khoản chưa có mật khẩu** (dùng `AddPasswordAsync`, đổi security stamp → trả token mới). Trang Tài khoản: tab thành "Đặt mật khẩu" (không có ô mật khẩu hiện tại), thẻ bảo mật ghi "Đã liên kết Google".
- **Giao diện:** khung đăng nhập cao thêm 60px khi có nút Google (ô Đăng ký bỏ dòng giới thiệu, khoảng cách 12px) để không bị cắt; trên điện thoại ô đang mở nằm trong luồng trang nên khung tự cao theo nội dung (trước đây ô Đăng ký trên màn hẹp đã sát mép dưới). Sửa luôn dòng "Tôi đồng ý với điều khoản…" bị xếp thành nhiều cột. Trang chính sách bảo mật mẫu (seed) thêm dòng về dữ liệu nhận từ Google.
- **Cấu hình:** `Google__ClientId` cho **cả Identity và Web MVC** (Docker: `GOOGLE_CLIENT_ID` trong `.env`). Để trống = ẩn nút. Cách tạo Client ID ở Google Cloud Console + origin `http://localhost:5200`: `ichiE_Shop_API/docs/trien-khai.md` §4.1f.
- **Đã chạy trên Docker:** nút hiện đúng ở máy tính (1440×900) và điện thoại (375px), cả hai ô vừa khung; gửi token giả → Identity tải được khóa Google và từ chối ("Phiên đăng nhập Google không hợp lệ…").
- **Đã chạy thật với Google (10/12/2026):** chủ dự án tự tạo Client ID (Google Cloud project "ichiE Shop", client loại Web application, chế độ Testing) → `GOOGLE_CLIENT_ID` trong `ichiE_Shop_API/.env`. Đăng nhập bằng Gmail thật thành công: Identity tạo tài khoản Khách hàng (tên đăng nhập = email, họ tên lấy từ Google, chưa có mật khẩu, liên kết `Google` ở `AspNetUserLogins`); Core nhận sự kiện và có bản sao trong `UserDirectory` cùng thời điểm; outbox của cả Identity và Core rỗng. Muốn mọi khách dùng được thì bấm **Publish app** ở Google Auth Platform → Audience (đang Testing: chỉ Gmail trong Test users).
- **Test:** +8 Identity (`GoogleLoginTests` 5: tạo tài khoản + sự kiện + đăng nhập lại theo `sub`, bắt mật khẩu khi liên kết / sai mật khẩu / Google khác cùng email, chặn quản trị + tài khoản khóa, token sai / email chưa xác minh / chưa bật, đặt mật khẩu lần đầu rồi đổi phải có mật khẩu cũ; `GoogleTokenValidatorTests` 3 với "Google giả" ký bằng khóa RSA tự sinh: token đúng, sai client ID / người phát / chữ ký / hết hạn, chưa cấu hình) → **502/502** (Core 301, Identity 74, Catalog 73, Gateway 28, Inventory 26).

### 4.46 Đăng nhập bằng Facebook (PR #60, 2026-12-10)

- **Vì sao:** chủ shop hỏi "nút đăng nhập Facebook, Google đâu" (bản thiết kế gốc có 2 nút tròn nhưng chỉ là hình — đã gỡ ở PR #34; Google làm ở PR #58 nhưng ẩn vì chưa có Client ID). Chủ shop chọn **"Làm luôn Facebook"**.
- **Cách làm:** trang `/Auth/Login` tải **Facebook JavaScript SDK** (`connect.facebook.net/vi_VN/sdk.js`, chỉ khi có App ID) và vẽ nút của trang theo màu Facebook (#1877F2, logo "f"): ô Đăng nhập "Tiếp tục với Facebook", ô Đăng ký "Đăng ký bằng Facebook", **xếp dưới nút Google, cùng bề rộng 400px**. Bấm → `FB.login` (gọi ngay trong sự kiện bấm để không bị chặn cửa sổ bật lên, xin `public_profile,email`) → **access token** → `POST /Auth/Facebook` (antiforgery + giới hạn 10 lần/phút/IP) → Identity `POST /api/auth/facebook`.
- **Kiểm token (`FacebookTokenValidator`, Identity):** token Facebook không phải JWT nên phải hỏi Facebook: `GET graph.facebook.com/v26.0/app` → **token phải thuộc đúng App ID của shop** (thiếu bước này thì token khách cấp cho ứng dụng Facebook khác đem tới đây là vào được tài khoản khách); rồi `GET /me?fields=id,name,email`. Facebook từ chối (4xx) → "Phiên đăng nhập Facebook không hợp lệ…"; Facebook lỗi / mất mạng → "Chưa kết nối được tới Facebook…". Có `Facebook:AppSecret` thì kèm `appsecret_proof` (HMAC-SHA256). Token nằm trong query string (cách Meta ghi trong tài liệu) nên HttpClient này **tắt ghi nhật ký yêu cầu** (`RemoveAllLoggers`) — đã kiểm trong Docker: token không có trong log.
- **Dùng chung luồng tài khoản với Google:** `GoogleSignInService` đổi thành **`ExternalSignInService`** (`GoogleAsync` / `FacebookAsync` cùng gọi một hàm): đã liên kết → đăng nhập; email mới → tạo tài khoản Khách hàng; email đã có tài khoản mật khẩu → hỏi mật khẩu một lần để liên kết; nhân viên/quản trị, tài khoản khóa → từ chối. DTO đổi tên `GoogleLoginStatuses/GoogleLoginResultDto` → `ExternalLoginStatuses/ExternalLoginResultDto` (Identity + MVC). Thêm 2 trường hợp:
  - Facebook **không trả email** (tài khoản chỉ có SĐT / khách bỏ quyền email) → trạng thái `EmailRequired`: không tạo tài khoản, trang mời bấm lại (lần sau `auth_type: 'rerequest'` để Facebook hỏi lại quyền email). Tài khoản đã liên kết thì vẫn vào được dù không có email.
  - Email đã có tài khoản **tạo bằng Google (chưa có mật khẩu)** → không hỏi mật khẩu mà chỉ đường: đăng nhập Google → Tài khoản → Đặt mật khẩu → bấm Facebook nhập mật khẩu đó. (Áp dụng cả chiều ngược lại.)
  - Một tài khoản liên kết được **cả Google lẫn Facebook**. Trang Tài khoản hiện "Đã liên kết Facebook", lời nhắc đặt mật khẩu ghi đúng tên dịch vụ.
- **Giao diện:** có cả 2 nút thì khung đăng nhập máy tính cao 820px (1 nút: 760px) — ô Đăng ký vừa khung (đo trong 1440×900: nội dung 143→901px trong khung 112→932px); điện thoại ô tự dài theo nội dung (375px: nút cuối nằm trong khung). Trang chính sách bảo mật mẫu (seed) ghi thêm dữ liệu nhận từ Facebook + cách xin xóa dữ liệu.
- **Cấu hình:** `Facebook__AppId` cho **cả Identity và Web MVC** (Docker: `FACEBOOK_APP_ID` trong `.env`); `Facebook__AppSecret` chỉ Identity, tùy chọn, **bí mật** (`FACEBOOK_APP_SECRET`); `Facebook__GraphApiVersion` mặc định `v26.0`. Để trống App ID = ẩn nút. Cách tạo ứng dụng ở Meta for Developers + chế độ phát triển/Live: `ichiE_Shop_API/docs/trien-khai.md` §4.1g.
- **Lưu ý của Facebook:** ứng dụng mới ở **chế độ phát triển** — chỉ tài khoản Facebook có vai trò trong ứng dụng (Admin/Developer/Tester) đăng nhập được; muốn mọi khách dùng phải chuyển **Live**, cần tên miền **https**, đường dẫn chính sách bảo mật và hướng dẫn xóa dữ liệu công khai. `http://` chỉ chạy ở `localhost`.
- **Đã chạy trên Docker** (gắn tạm App ID/Client ID giả, xong trả về như cũ): cả 2 nút hiện đúng ở 1440×900 và 375px, không lỗi console, SDK Facebook tải được; gửi token giả → Identity gọi Graph API thật, Facebook trả `OAuthException #190` → từ chối đúng thông báo. **Chưa bấm thử với Facebook thật** — chờ chủ dự án tạo App ID.
- **Chạy với ứng dụng Facebook thật (10/12/2026, chiều):** chủ dự án tạo ứng dụng "ichiE Shop" ở Meta for Developers (giao diện tiếng Việt), App ID ghi vào `.env` (`FACEBOOK_APP_ID`). Token thật qua được bước kiểm App ID. Tài khoản Facebook chủ dự án thử **đã cho quyền email nhưng Facebook không trả email** (tài khoản chưa có email đã xác nhận) → bổ sung: khi thiếu email, `FacebookTokenValidator` hỏi thêm `GET /me/permissions` để phân biệt **khách bỏ quyền email** (`EmailRequired` — bấm lại, SDK xin lại quyền) với **đã cho quyền mà Facebook không có email** (báo cách thêm email ở Trung tâm tài khoản Facebook); nhật ký Identity ghi trạng thái quyền email. Trên Brave, cửa sổ Facebook bị Shields chặn → câu "chưa hoàn tất đăng nhập Facebook" nay nhắc cho phép cửa sổ bật lên / tắt chặn cho trang. Test +3 Identity → **517/517** (Identity 89).
- **Test:** +12 Identity (`FacebookLoginTests` 5: tạo tài khoản + sự kiện + đăng nhập lại theo mã dù bỏ quyền email; thiếu email → `EmailRequired` rồi cho quyền thì tạo được; liên kết bằng mật khẩu + liên kết thêm Google vào cùng tài khoản + Facebook khác cùng email bị chặn; tài khoản tạo bằng Google được chỉ đường thay vì hỏi mật khẩu; quản trị / bị khóa / token sai / chưa bật. `FacebookTokenValidatorTests` 7 với "Graph API giả": token đúng, token của ứng dụng khác (không hỏi `/me`), không email, Facebook từ chối, Facebook lỗi 500, chưa cấu hình / token trống, `appsecret_proof` đúng vector chuẩn HMAC-SHA256) → **514/514** (Core 301, Identity 86, Catalog 73, Gateway 28, Inventory 26).

### 4.47 VNPay chạy bằng khóa thật + hạn chế của môi trường thử (PR #63, 2026-12-11)

- **Khóa thật:** chủ dự án đăng ký merchant sandbox ngày 11/12 bằng Gmail của shop. `.env` có `VNPAY_TMN_CODE=JW4EVKD9` và `VNPAY_HASH_SECRET` (không ghi vào git). Đã kiểm: VNPay nhận chữ ký và mã website, chuyển tới trang chọn phương thức thanh toán; đơn thử `ICE261211381202144042354` mở được trang VNPay.
- **VNPay dời môi trường thử (PR #63):** trang đăng ký chuyển từ `sandbox.vnpayment.vn/devreg` sang `pay.vnpaytest.vn/dev-registration`, thư cấp khóa ghi địa chỉ thanh toán `https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html` → đổi `VnPay:PaymentUrl` mặc định, Docker cho đặt `VNPAY_PAYMENT_URL`. Test vẫn 517/517.
- **Đã cân nhắc rồi bỏ:** gửi `vnp_BankCode=NCB` để vào thẳng trang nhập thẻ NCB. Chủ dự án chọn **giữ trang chọn phương thức** để thử nhiều phương thức/tài khoản → không merge.
- **Hạn chế do nhà cung cấp (VNPay) — ghi vào báo cáo ĐATN:**
  1. **Không có ứng dụng di động thử nghiệm.** Tài liệu và trang demo sandbox của VNPay không cung cấp app test; ứng dụng ngân hàng/ví thật không thanh toán được mã VNPAY-QR của môi trường thử. → Luồng **quét mã QR chỉ minh họa được giao diện**, không thanh toán thử trọn vẹn được.
  2. **Chỉ có một thẻ test nội địa (ngân hàng NCB)** do VNPay cấp trong thư: số thẻ `9704198526191432198`, chủ thẻ `NGUYEN VAN A`, ngày phát hành `07/15`, OTP `123456`. Các ngân hàng khác trong danh sách chỉ hiện giao diện. → Thanh toán thử trọn vẹn **chỉ bằng thẻ NCB**.
  3. **IPN không tới được máy cá nhân.** VNPay chỉ gọi địa chỉ công khai; chạy `localhost` thì đơn được xác nhận qua trang quay về (cùng dữ liệu đã ký). Muốn có IPN thật phải mở web qua Cloudflare Tunnel (§11.3b) và khai báo IPN URL trong trang merchant.
  4. **Đăng ký sandbox có ràng buộc:** ô địa chỉ website không nhận `localhost`, báo "Email hoặc website đã được đăng ký" khi tên miền đã có người dùng (vd. `github.com`) → khai tên miền mẫu `https://ichieshop-dtrung.example.com`. Trang thanh toán thử hiện "Nhà cung cấp: vnshop.vn" — tên mặc định của VNPay cho tài khoản thử.
  5. **Không lên môi trường thật (Live) được.** Theo thư VNPay, Live cần khai báo merchant với bộ phận kinh doanh, nghiệm thu kết nối bằng thông tin chính thức và ký hợp đồng — cần pháp nhân/đăng ký kinh doanh, ngoài phạm vi đồ án sinh viên. Thông tin sandbox không dùng được cho giao dịch thật.
  6. **MoMo đã đóng môi trường thử cho nhà phát triển** (12/2026, trang tài liệu 403) → thay bằng ví ZaloPay (§4.48). ZaloPay có app sandbox để quét QR trên điện thoại, nhưng trang đăng ký sandbox ZaloPay đang lỗi nên chưa có khóa (hạn chế ở §4.48).
  7. **Môi trường thử có thể đổi không báo trước** (đã gặp: đổi tên miền ở mục trên). Hoàn tiền làm tay trên trang merchant, đồ án không gọi API hoàn tiền.
- **Demo khi bảo vệ:** chọn "Thẻ nội địa và tài khoản ngân hàng" → NCB → nhập thẻ test → OTP → quay về shop, đơn **đã thanh toán** + thư "Đã nhận thanh toán". Không quét QR bằng app ngân hàng thật.

### 4.48 Ví ZaloPay thay MoMo (PR #65, 2026-12-11)

- **Bối cảnh:** MoMo đã đóng môi trường thử cho nhà phát triển (`developers.momo.vn` trả 403, chứng chỉ sai tên miền; `test-payment.momo.vn` 403) → chủ dự án bỏ tích hợp MoMo, chọn **ZaloPay sandbox**. Trang thanh toán thay ô MoMo bằng **Ví ZaloPay**; mã `MOMO` vẫn giữ trong `PaymentMethods` để đơn cũ hiện đúng nhãn.
- **Luồng:** chọn "Ví ZaloPay" → MVC `POST api/payments/zalopay/{mã đơn}` → Core ghi `PaymentTransactions` (Provider `ZALOPAY`, `TxnRef` = `app_trans_id` `yyMMdd_<mã đơn><giờ>`), gọi API tạo đơn ZaloPay v2 (mac HMAC-SHA256 key1) → khách sang `order_url` (QR ví ZaloPay / ATM / thẻ quốc tế) → về `/Checkout/ZaloPayReturn` → Core kiểm checksum (key2) **rồi gọi API tra cứu `v2/query`** để lấy kết quả thật → đơn `Paid`, lịch sử "Cổng ZaloPay", thư "Đã nhận thanh toán". Nhờ tự tra cứu nên **chạy localhost vẫn xác nhận được** (khác VNPay chỉ dựa trang quay về). Có địa chỉ công khai thì thêm callback `/Checkout/ZaloPayCallback` → Core `api/payments/zalopay/callback/relay`; xử lý trùng chỉ ghi một lần.
- **Code:** `Application/Common/ZaloPay.cs` (options + `ZaloPaySigner`), `DTOs/ZaloPayDtos.cs`, `IZaloPayService` + `IZaloPayGateway` (HTTP tách riêng, HttpClient tắt logger), `Services/ZaloPayService.cs`, `ZaloPayGateway.cs`, `WebApi/Controllers/ZaloPayPaymentsController.cs`; MVC `CheckoutController` (`PayZaloPay`, `ZaloPayReturn`, `ZaloPayCallback`), trang Checkout/Success/OrderDetail dùng chung cho VNPay và ZaloPay. Không đổi CSDL (dùng lại `PaymentTransactions`).
- **Cấu hình:** `.env` `ZALOPAY_APP_ID`, `ZALOPAY_KEY1`, `ZALOPAY_KEY2` (tùy chọn `ZALOPAY_CALLBACK_URL`). Trống → nút ZaloPay báo "cổng chưa được cấu hình", đơn vẫn lưu. Chi tiết `ichiE_Shop_API/docs/trien-khai.md` §4.1h.
- **Test:** +13 (`ZaloPayServiceTests`: vector HMAC-SHA256, `app_trans_id` theo giờ VN ≤40 ký tự, checksum, form tạo đơn có mac đúng, từ chối sai phương thức/đơn hủy/đã trả/chưa cấu hình/người lạ, ZaloPay từ chối → Failed, trang quay về xác nhận qua tra cứu đúng một lần, sai số tiền/thất bại/chưa trả/ZaloPay không trả lời, callback sai mac/sai tiền/trùng) → Core 314, tổng **530/530**. Đã chạy Docker: trang thanh toán hiện ô Ví ZaloPay, API callback sai mac trả `-1`.
- **Hạn chế do ZaloPay (11/12/2026) — ghi vào báo cáo ĐATN:**
  1. **Không có bộ khóa sandbox dùng chung.** Bộ khóa demo công khai cũ (app_id 2553) đã bị ZaloPay vô hiệu (API trả "Chữ ký không hợp lệ", mã -402). Theo tài liệu ZaloPay, tài khoản sandbox phải đăng ký hoặc xin bộ phận kinh doanh cấp.
  2. **Trang đăng ký đối tác sandbox gặp sự cố.** `sbmc.zalopay.vn/mso-v3/register` báo "Bạn đã yêu cầu OTP quá số lần cho phép", sau đó báo lỗi máy chủ nội bộ `all SubConns are in TransientFailure … dial tcp 10.30.83.17:443: i/o timeout` (lỗi phía ZaloPay, không phụ thuộc số điện thoại). → Chưa lấy được AppId/Key1/Key2, **chưa thanh toán thử trọn vẹn** qua giao diện.
  2b. **Thử lại ngày 12/12/2026 — vẫn lỗi:** trang đăng ký sandbox báo lần lượt `Http response at 400 or 500 level, http status code: 0` rồi lại `all SubConns are in TransientFailure … dial tcp 10.30.83.17:443: i/o timeout` (máy chủ ZaloPay không kết nối được máy chủ nội bộ của chính họ). Lỗi lặp lại qua 2 ngày (11–12/12), đổi số điện thoại / trình duyệt không khác → lỗi phía ZaloPay. Chủ dự án giữ ảnh chụp lỗi làm minh chứng cho báo cáo; hướng xử lý: nhắn hỗ trợ qua nút chat Zalo trên trang hoặc email `hotro@zalopay.vn` xin tài khoản sandbox.
  3. **Bù lại bằng kiểm thử tự động:** 13 test `ZaloPayServiceTests` mô phỏng phản hồi ZaloPay (tạo đơn, tra cứu, checksum, callback, trùng lặp, sai số tiền, ZaloPay không trả lời). Ký HMAC-SHA256 khớp vector chuẩn và đúng định dạng của mẫu chính thức `zalopay-samples/quickstart-payment-gateway`.
  4. **Callback cần địa chỉ công khai** (như IPN VNPay); localhost dựa vào API tra cứu `v2/query` nên vẫn xác nhận được khi có khóa.
  5. **Không lên Live được** trong phạm vi đồ án: Live cần đăng ký merchant thật ở `mc.zalopay.vn`, ZaloPay duyệt và ký biên bản nghiệm thu.
- **Hướng xử lý tiếp:** thử lại trang đăng ký sau (mỗi số chỉ bấm "Nhận OTP" một lần), hoặc gửi email `hotro@zalopay.vn` xin tài khoản sandbox (kèm SĐT + email). Có khóa thì ghi `ZALOPAY_APP_ID/KEY1/KEY2` vào `.env` → `docker compose up -d core`, không cần sửa code.
- **Chờ chủ dự án:** lấy AppId/Key1/Key2 sandbox — bộ khóa demo công khai cũ (app_id 2553) đã hết hiệu lực. Đăng ký ở `https://sbmc.zalopay.vn/mso-v3/register` (số điện thoại + OTP) hoặc xin bộ phận kinh doanh ZaloPay theo tài liệu. Cài app ZaloPay sandbox (tài liệu ZaloPay → *Test wallets*, mã xác minh `111111`) để quét QR trên điện thoại.

### 4.49 Chuyển khoản tự xác nhận qua SePay (PR #67, 2026-12-11)

- **Bối cảnh:** chủ dự án hỏi SePay rồi chọn làm luôn. SePay đọc biến động số dư tài khoản **của shop** (không phải cổng trung gian) → nâng cấp phương thức "Chuyển khoản ngân hàng" (`BANK`): mã VietQR theo đơn + tự xác nhận khi tiền về. Chưa cấu hình thì như cũ (admin xác nhận tay).
- **Đăng ký (chủ dự án làm 11/12):** my.sepay.vn, gói FREE, **Test mode**; tài khoản thử MBBank `0000000001` "ICHIE SHOP"; token Test mode ghi `.env` (`SEPAY_*`). Chủ dự án muốn hiện ngân hàng thật → cần Live (liên kết ngân hàng thật + token Live + `SEPAY_API_BASE=https://userapi.sepay.vn/v2/`); 11/12 chọn **giữ Test mode**.
- **Luồng:** trang thành công / chi tiết đơn hiện `_BankTransferQr` (ảnh `qr.sepay.vn`, nút Chép số TK/số tiền/nội dung) → JS gọi `/Checkout/BankTransferStatus` 5 giây/lần → Core `api/payments/bank-transfer/{mã}/check` hỏi SePay theo mã đơn; thêm `SePayPollingWorker` quét nền 30 giây. Khớp mã `ICE\d{12}` trong nội dung + đúng số TK + số tiền ≥ tổng đơn → `Paid`, lịch sử "SePay (chuyển khoản)", thư "Đã nhận thanh toán"; thiếu → "Nhận chuyển khoản chưa đủ" + trang báo khách. Chống ghi trùng theo mã tham chiếu ngân hàng (`PaymentTransactions`, Provider `SEPAY`). Không cần webhook nên chạy localhost được. Tài liệu `trien-khai.md` §4.1i.
- **Đã chạy thật trên Docker:** đơn thử `ICE261211481497` (khách "Khach Thu SePay", không email) hiện đúng mã VietQR MB Bank 1.990.000đ; dịch vụ nền khởi động "Quét giao dịch SePay mỗi 30 giây". Bước mô phỏng giao dịch trên SePay chờ chủ dự án bấm.
- **Test:** +10 (`SePayServiceTests`) → Core 324, tổng **540/540**.
- **Hạn chế (ghi báo cáo):** Test mode không có app điện thoại (mô phỏng giao dịch trên trang my.sepay.vn); webhook realtime chưa làm (cần địa chỉ công khai); Live dùng tiền thật và gói FREE chỉ 50 giao dịch tiền vào/tháng; khách phải giữ nguyên nội dung chuyển khoản (sửa nội dung → shop không nhận ra đơn, admin xác nhận tay).

### 4.50 Đưa shop lên máy ảo Azure (PR #69, 2026-12-12)

- **Địa chỉ công khai:** `https://ichie-shop.eastasia.cloudapp.azure.com`. Chủ dự án kích hoạt Azure for Students (100 USD, hết hạn 11/12/2027, không cần thẻ) và duyệt chạy liên tục tới hết 01/2027.
- **Máy:** `ichie-rg` / `ichie-shop`, East Asia (gói sinh viên chặn Southeast Asia), `Standard_B2als_v2` 2 CPU / 4 GB RAM, Ubuntu 24.04. Đủ cả cụm: còn khoảng 1,6 GB RAM trống khi chạy 10 container. Ước tính khoảng 45 USD/tháng, trừ vào credit.
- **Cấu hình:** `deploy/azure/docker-compose.azure.yml` + `Caddyfile` (lớp phủ lên compose gốc, không sửa code): Caddy là cửa HTTPS duy nhất, các service khác chỉ nghe `127.0.0.1`, chế độ Production, SQL Server Express giới hạn 1,5 GB, mật khẩu SQL/RabbitMQ/khóa JWT sinh riêng cho máy chủ.
- **Bảo mật trước khi mở:** đổi mật khẩu `admin`, khóa `khach` khi web còn đóng (mật khẩu mẫu đã thử lại, không vào được). Mật khẩu admin mới ở `ichiE_Shop_API/.env` trên máy chủ dự án, dòng `AZURE_ADMIN_PASSWORD` (không vào git).
- **Đã kiểm từ Internet:** HTTPS Let's Encrypt, http → https, trang chủ / sản phẩm / đăng nhập 200; `/api`, `/swagger` 404; cổng 1433, 14333, 5100, 5200, 15672, 5080 đóng. Đặt đơn thử `ICE261212293893` qua VNPay: sang trang VNPay, hủy, quay về đúng tên miền với lý do "Khách hủy giao dịch". CSDL trên máy chủ là dữ liệu mẫu mới, không chép tài khoản/đơn từ máy dev.
- **Thanh toán thật trên bản Azure (chủ dự án thử 12/12, đã đối chiếu CSDL + nhật ký):** VNPay sandbox đơn `ICE261212427043` 1.450.000đ, thẻ NCB, mã GD 15767349 → `Paid`; SePay Test mode đơn `ICE261212600029` 1.450.000đ, `SBF32DA1CCE7C0` → `Paid` 4 giây sau khi có giao dịch. Cả hai đều ghi lịch sử một lần và gửi đủ thư đặt hàng + đã nhận thanh toán. ZaloPay vẫn chưa có khóa (§4.48).
- **Google/Facebook trên tên miền Azure (12/12):** đã khai `https://ichie-shop.eastasia.cloudapp.azure.com` ở Google (*Authorized JavaScript origins*) và Facebook (*Miền được phép cho JavaScript SDK*). **Google đăng nhập thật được** (tạo tài khoản mới). Facebook: trên https SDK tự dùng FedCM của trình duyệt, khách bị đưa tới trang chủ Facebook rồi dừng → `FB.init` thêm `fedCM: false` (PR #70); sau PR #71 đã đăng nhập Facebook thật được (§4.51).
- **Nhớ:** sau bảo vệ xóa bằng `az group delete -n ichie-rg`. Vận hành: `ichiE_Shop_API/docs/trien-khai.md` §12.

### 4.51 Facebook không trả email: khách nhập email + mã 6 số (PR #71, 2026-12-12)

- **Bối cảnh:** chủ dự án đã cho quyền email, ứng dụng có quyền email, Tài khoản Meta có email, nhưng Graph API vẫn không trả email (2 lần: 10/12 và 12/12). Chưa rõ nguyên nhân phía Facebook; trang Tài khoản Meta không có chỗ chỉnh. Câu báo cũ "chưa có email đã xác nhận" là suy đoán nên đã bỏ.
- **Luồng:** `EmailRequired` → khung "Email của bạn" → Identity gửi mã 6 số (`CodeSent`) → nhập mã → email mới thì tạo tài khoản; email của tài khoản **chưa có mật khẩu** (tạo bằng Google) thì gắn Facebook luôn; email của tài khoản **có mật khẩu** thì hỏi thêm mật khẩu một lần, vì đăng ký không xác minh email nên người khác có thể đã tạo trước. Facebook có trả email thì bỏ qua email khách nhập.
- **Code:** `ExternalEmailOtpService` (mã gắn với cả tài khoản Facebook lẫn email, chỉ giữ bản băm, 10 phút, sai 5 lần hủy mã, 5 mã/giờ và 10 lần sai/24 giờ theo email lẫn theo Facebook), `RateWindow` tách chung với quên mật khẩu, `FacebookLoginDto.Email/Code`, khung `verify-email` trong `Views/Auth/Login.cshtml`. Bước gửi mã không tiết lộ email đã có tài khoản; thư không chứa tên Facebook của người yêu cầu.
- **Test:** +9 → Identity 98, tổng **549/549**. Giao diện đã đi hết các bước với phản hồi giả lập; đã đưa lên Azure. **Chủ dự án đăng nhập Facebook thật thành công lúc 17:17 ngày 12/12**: Facebook không trả email (quyền granted) → nhập email → nhận mã qua Gmail → Facebook gắn vào đúng tài khoản tạo bằng Google trước đó (1 tài khoản, liên kết Facebook + Google, chưa có mật khẩu; Core có 1 bản sao).
- **Hạn chế:** mã và bộ đếm nằm trong bộ nhớ Identity (khởi động lại là mất), như quên mật khẩu.

### 4.52 Thiết kế lại phương thức thanh toán, tạm ẩn ví ZaloPay (2026-12-12)

- Trang thanh toán: 4 ô bấm → **một danh sách radio thật** (bàn phím và trình đọc màn hình dùng được), mỗi dòng có biểu tượng, tên, mô tả; dòng đang chọn mở lời giải thích. Nút đặt hàng đổi chữ theo phương thức. Chủ shop yêu cầu, được phép lệch thiết kế tĩnh.
- **Ví ZaloPay ẩn khi `ZALOPAY_APP_ID` trống** (Web MVC đọc `ZaloPay__AppId`); gửi thẳng `ZALOPAY` thì `/Checkout/Place` từ chối, không tạo đơn. Có khóa thì ví tự hiện lại (`docker compose up -d core mvc`).
- Dải thông báo đầu trang bỏ "MoMo", thay bằng "Chuyển khoản".
- Đã xem ở 375, 800 và 1440px. Không có test tự động cho phần này (chưa có dự án test cho Web MVC).

### 4.53 Hộp xác nhận hủy đơn và theo dõi hoàn tiền (2026-12-12)

- **Bối cảnh:** chủ dự án lỡ hủy đơn SePay đã trả tiền trên Azure; shop không hỏi lại và đơn chỉ hiện "Đã hủy · Đã thanh toán", dễ quên trả tiền khách.
- **"Cần hoàn tiền" là trạng thái suy ra** (`PaymentStatuses.NeedsRefund`: đơn `Cancelled` mà `PaymentStatus = Paid`), không lưu riêng nên không cần migration. Mọi đường đều được nhắc: admin hủy, khách tự hủy, kho hết hàng tự hủy, tiền về muộn sau khi hủy.
- **Ghi nhận đã hoàn:** `PUT api/orders/{code}/refund` (Admin, Staff), ghi chú bắt buộc → `PaymentStatus = Refunded`, ghi lịch sử kèm người thao tác, gửi thư cho khách. Chỉ làm được một lần. **Hệ thống không tự chuyển tiền.**
- **Quản trị:** hộp xác nhận hủy ghi mã đơn, khách, số tiền, cảnh báo khi khách đã trả; nút "Giữ đơn" được chọn sẵn. Danh sách lọc được "Cần hoàn tiền" / "Đã hoàn tiền", chuông báo có số đơn cần hoàn. Đơn đã hủy ẩn ô đổi trạng thái.
- **Khách:** trang đơn và tra cứu đơn hiện "Đang chờ hoàn tiền" / "Đã hoàn tiền"; thư báo hủy nêu rõ số tiền sẽ hoàn.
- **Test:** +5 → Core 329, tổng **554/554**. Đã đi hết luồng trên trình duyệt ở bản chạy trên máy.
- **Chạy thật trên Azure (chủ dự án thử 12/12, đã đối chiếu CSDL + nhật ký):** đơn SePay `ICE261212600029` 1.450.000đ, nhận tiền 17:22 → hủy 17:51 → ghi nhận hoàn tiền 18:10:19 (`Refunded`, người ghi nhận Admin ichiE). Lịch sử ghi một lần, kho đã trả hàng, máy chủ thư đã nhận thư "Đã hoàn tiền" lúc 18:10:25, không còn đơn nào cần hoàn. Tiền SePay ở Test mode là giả lập, mã giao dịch hoàn là mã ví dụ.
- **Hạn chế:** số tiền hiển thị là tổng đơn. Khách chuyển dư, trả trùng thì xem số thật ở lịch sử đơn; chuyển **thiếu** rồi hủy thì đơn không có nhãn "Cần hoàn tiền" (lịch sử vẫn ghi khoản đã nhận).

### 4.54 Ảnh đại diện: lấy từ Google / Facebook, đổi và xóa (2026-12-12)

- **Trước đây** cột `Avatar` có sẵn nhưng không chỗ nào ghi; trang Tài khoản luôn hiện ảnh trống, nút máy ảnh báo "đang phát triển".
- **Tự lấy ảnh khi đăng nhập Google / Facebook** nếu tài khoản **chưa từng có ảnh** (tài khoản cũ chỉ cần đăng nhập lại một lần). Đã có ảnh thì giữ, không đổi theo lần đăng nhập sau. Bỏ qua hình người mặc định của Facebook. Tải ảnh lỗi thì vẫn đăng nhập bình thường.
- **Ảnh được tải về shop**, không trỏ thẳng sang Google / Facebook (địa chỉ ảnh Facebook hết hạn). Chỉ tải HTTPS từ `googleusercontent.com`, `fbcdn.net`, `fbsbx.com`, tối đa 2 MB và 5 giây, kiểm lại tên miền ở mỗi lần chuyển hướng.
- **Khách tự đổi / xóa** ở trang Tài khoản: `PUT` / `DELETE api/auth/me/avatar`. Trình duyệt cắt vuông và thu về 512×512 trước khi gửi (mất luôn vị trí GPS trong ảnh); Identity kiểm nội dung file là JPG/PNG/WebP. Đổi hoặc xóa thì file cũ bị xóa.
- **Xóa rồi thì không tự quay lại:** `AppUser.Avatar` = `null` là chưa từng có ảnh, chuỗi rỗng là khách đã xóa. Không cần migration.
- **Hiển thị:** trang Tài khoản và menu trái; không có ảnh hoặc ảnh hỏng thì hiện chữ cái đầu của tên. URL ảnh ghi trong cookie đăng nhập nên các trang không phải gọi thêm API.
- **Triển khai:** Identity có thêm `App__SelfUrl` và volume `identity-uploads`; Gateway có route `/uploads/avatars/**`.
- **Test:** +25 (Identity 122, Gateway 29), tổng **579/579**. Đã đổi, xóa, gửi file hỏng trên trình duyệt ở bản chạy trên máy.
- **Chạy thật trên Azure (chủ dự án thử 12/12, đã đối chiếu CSDL + file + nhật ký):** đăng nhập Facebook 18:45 lấy được ảnh; đăng nhập Google cùng tài khoản 18:46 giữ nguyên ảnh đó; tài khoản Google mới lấy được ảnh lúc tạo, rồi tự đổi ảnh 18:47 → file cũ đã xóa, ảnh mới 512×512. Trên máy chủ còn đúng 2 file cho 2 tài khoản có ảnh. Nút xóa ảnh chưa thử trên Azure (đã thử ở máy). Trang Chính sách bảo mật đã ghi thêm "ảnh đại diện".

### 4.55 Kênh liên hệ thật: Zalo + Facebook (2026-12-12)

- Chân trang và trang Liên hệ dùng Zalo `0909 877 520` và `facebook.com/genos.koz` (chủ dự án cung cấp), thay icon Facebook trỏ tạm và Messenger giả `m.me/ichieshop`. Đổi sau này: sửa `WebMvc/Helpers/ShopContact.cs`.
- **Bổ sung cùng ngày:** thêm Gmail `bigbosss2k5@gmail.com` (cùng địa chỉ gửi thư) và GitHub `chunpapogreyrat`; bỏ hotline `1900 1234`, `support@ichie.vn`, `hotro@ichie.vn`, LinkedIn, Discord ở web, thư và trang Điều khoản. Thẻ tác giả luôn hiện đủ 4 kênh để điện thoại bấm được. Muốn in số điện thoại trong thư: đặt `SHOP_HOTLINE` trong `.env`.

### 4.56 Đề tài còn một người thực hiện (2026-12-12)

- Trang Giới thiệu chỉ còn thẻ Trần Đức Trung; 2 bài viết của shop (Id 2, 8) đổi tên tác giả sang Đức Trung (seed + CSDL máy + Azure).
- Báo cáo, slide, kịch bản **giữa kỳ** đã dựng lại chỉ còn Trần Đức Trung, xưng "em"; bản nộp 21/11 giữ ở `docs/bao-cao-giua-ky/ban-hai-ten-21-11/`. Video tập thuyết trình giữa kỳ chưa dựng lại.

### 4.57 Sửa theo góp ý kiểm thử từ ngoài (2026-12-12)

| Góp ý | Sửa |
|---|---|
| Giỏ nhận quá tồn kho (bước đặt hàng đã chặn sẵn, giỏ thì chưa) | `CartStock`: `/Cart/Add` từ chối khi vượt tồn (tính cả số đã có, theo từng biến thể), `/Cart/Update` hạ về số còn bán kèm câu báo; trang chi tiết, giỏ, ngăn giỏ khóa nút + ở mức tối đa; giỏ cũ vượt tồn thì cảnh báo và `/Checkout` đưa về giỏ |
| Nhãn "-20%" nhưng không có giá gốc | `ProductPriceView`: một quy tắc giá bán / giá gạch / % giảm cho mọi trang. Trước đó trang chi tiết bỏ qua `OldPrice`, và sẽ lỗi 500 nếu hàng "Sale" không có cả `SalePrice` lẫn % giảm |
| "4.5 · 0 đánh giá" | Điểm và lượt mẫu trong seed về 0; chưa có ai đánh giá thì hiện "Chưa có đánh giá". Hệ thống cài trước đó chạy `scripts/reset-product-ratings.sql` (tính lại từ bảng Reviews) |
| "2000+ sản phẩm" ở trang đăng nhập | Lấy số thật từ API; "24/7 Hỗ trợ" đổi thành "7 ngày Đổi trả" |
| `?page=999` ra lưới trống | Hiện trang cuối |
| Tìm "Gundam SEED" ra 0 | Mỗi từ khớp tên, SKU, series, thương hiệu hoặc danh mục |
| Thiếu robots.txt, sitemap.xml, CSP | `SeoController`; `ContentSecurityPolicy` (còn `unsafe-inline` vì giao diện có script nội tuyến; không đặt `form-action` để không chặn chuyển sang VNPay) |

Thêm nguồn script / khung nhúng / phông từ site khác thì phải khai trong `Helpers/ContentSecurityPolicy.cs`, nếu không trình duyệt sẽ chặn. Test: 591/591.

### 4.58 Bình luận sản phẩm (2026-12-12)

- **Khác đánh giá sao:** đánh giá chỉ dành cho khách có đơn `Completed`, tính vào điểm. Bình luận thì ai đăng nhập cũng viết được, không tính điểm, để hỏi đáp với shop.
- **Dữ liệu:** bảng `ProductComments` ở Core (migration `AddProductComments`), hai cấp; trả lời một trả lời vẫn nằm dưới bình luận gốc. Ẩn bình luận gốc là ẩn cả cuộc trò chuyện.
- **API:** `GET/POST api/products/{id}/comments`, `DELETE …/comments/{id}` (chỉ của mình); quản trị `GET api/comments/admin`, `PUT api/comments/{id}/status`. Gateway có route riêng `core-product-comments` (Order 5); thiếu route này thì yêu cầu rơi vào Catalog.
- **Tên hiển thị:** Admin/Staff gửi thì hiện "ichiE Shop" kèm nhãn Shop. Tài khoản chưa đặt họ tên mà tên đăng nhập là email thì che còn `abc***` (`PublicName`, dùng chung cho đánh giá mới).
- **Chống spam:** MVC 8 lần/phút theo IP (`RateLimits.PublicForms`), service 20 bình luận/giờ theo tài khoản và không nhận trùng nội dung. Bình luận hiện ngay, admin ẩn sau.
- **Admin:** `/Admin/Comments` (lọc "Chờ shop trả lời"), chuông báo có dòng "Bình luận chờ trả lời". Shop trả lời thì khách nhận email (§4.59).
- Không tạo bình luận mẫu: mục này trống cho tới khi có người thật viết. Test: 598/598.

### 4.59 Email báo khách khi shop trả lời bình luận (2026-12-13)

- **Luồng:** `ProductCommentService` lưu câu trả lời và phát `CommentReplyMailRequested` trong cùng giao dịch (outbox) → hàng đợi `core-comment-reply-mail-requested` → `CommentReplyMailService` gửi thư. Máy chủ thư hỏng thì câu trả lời vẫn lưu; thư được thử lại trong vài giây, vẫn hỏng thì nằm ở `core-comment-reply-mail-requested_error` chờ chuyển lại bằng tay.
- **Gửi cho ai:** bấm "Trả lời" ở một câu cụ thể thì báo người viết câu đó. Trả lời cả cuộc trò chuyện (form ở `/Admin/Comments`) thì báo mọi khách đã viết sau lần shop trả lời gần nhất, mỗi người một thư. Không gửi khi khách trả lời nhau, khi cuộc trò chuyện đang ẩn, tài khoản bị khóa hoặc không có email.
- **Đọc lại lúc gửi:** câu trả lời bị ẩn hay câu hỏi bị xóa trong lúc thư còn chờ thì bỏ qua, không gửi.
- **Bấm đúp:** shop gửi lại đúng câu vừa gửi trong cùng cuộc trò chuyện thì bị từ chối, nên khách không nhận hai thư giống nhau.
- **Liên kết trong thư:** `/Products/Detail?id=…#binh-luan-12` mở tab Bình luận, tự tải thêm trang nếu cần, cuộn tới và viền sáng cuộc trò chuyện 12. Khách chưa đăng nhập bấm "Trả lời" thì đăng nhập xong quay lại đúng chỗ.
- **Lưu ý khi thử trên máy:** `.env` đang trỏ Gmail thật. Chuyển Core sang Mailpit trước khi trả lời tài khoản mẫu (bẫy 88). Test: 611/611.

### 4.60 Gateway tự hồi phục sau khi thay container (PR #86, 2026-12-13)

- **Lỗi:** thay container Core và Identity xong, Gateway gửi yêu cầu của Core sang Identity và ngược lại hơn 3 phút. API trả 404/502, đăng nhập hỏng, mọi container vẫn `healthy`.
- **Nguyên nhân:** bộ phân giải DNS có sẵn của YARP ném lỗi khi gặp một tên chưa phân giải được (container đang bị thay). YARP bỏ cả lượt nạp cấu hình, của mọi service, rồi 5 phút sau mới thử lại; mốc này nằm cứng trong YARP 2.3. Trong lúc đó Docker cấp IP cũ của Core cho Identity.
- **Sửa:** `ResilientDnsDestinationResolver` ở project Gateway thay cho `AddDnsDestinationResolver`. Tên phân giải được thì tách thành mọi IPv4 như trước (`catalog-1[ip]`, giữ Host gốc, làm mới 10 giây). Tên lỗi, hoặc DNS không trả lời trong 2 giây, thì chuyển tiếp theo tên thay vì dùng IP cũ và tra lại sau 2 giây; các service khác không bị ảnh hưởng. Gateway cũng khởi động được khi DNS chưa có tên nào.
- **Log:** mỗi đợt lỗi ghi hai dòng, "Chưa phân giải được tên core…" và "Phân giải lại được tên core…". Xem ở `/app/logs` trong container nếu `docker logs` đứng im sau khi khởi động lại Docker Desktop.
- **Đã thử trên máy,** gọi liên tục API bình luận (Core) và đăng nhập (Identity) trong lúc tạo lại hai container:

| Lần thử | Gateway | Kết quả |
|---|---|---|
| Dừng Core 12 giây rồi tạo lại cả hai | Cũ | Hai bên đổi IP cho nhau, cả hai API trả 404, hơn 3 phút sau vẫn hỏng |
| Dừng Core 12 giây rồi tạo lại cả hai (3 lần) | Mới | Không có 404; gọi được sau 1,1–4,0 giây kể từ lúc service nghe cổng |
| Tạo lại cả hai (3 lần) | Mới | Không có 404; gọi được sau 1,4–2,7 giây |
| 3 bản Catalog, 30 yêu cầu, trước và sau sự cố | Mới | 10/10/10 cả hai lượt |

- **Vẫn còn:** trong lúc Core/Identity dừng và khởi động lại (13–23 giây trên máy dev) API của chúng trả 502. Đây là thời gian service chưa chạy, không phải lỗi của Gateway.
- **Azure:** đã lên bản mới 13/12/2026. Thay cả Core, MVC và Gateway thì web trả 502 khoảng 12 giây rồi tự chạy lại. Test: 620/620.

### 4.63 Vá tám lỗi của luồng đặt hàng (2026-12-13)

Tìm thấy khi rà toàn hệ thống; không lỗi nào do một PR riêng gây ra.

| Lỗi | Cách sửa |
|---|---|
| Bấm "Đặt hàng" hai lần ra hai đơn | Trang Thanh toán sinh mã lần đặt (`RequestId`), CSDL có chỉ mục duy nhất. Gửi lại cùng mã thì nhận về đơn đã tạo. Nút đặt hàng khóa lại sau lần bấm đầu. |
| Dịch vụ sản phẩm lỗi chốc lát là mất giỏ | Chỉ bỏ món khi API trả 404 hoặc món thật sự hết bán. Lỗi khác thì giữ nguyên giỏ, báo khách tải lại, chưa cho thanh toán. Các món được hỏi song song. |
| Đơn đã giao xong vẫn lùi/hủy được | `OrderStatuses`: chỉ đi tới, được bỏ qua bước; hủy được tới trước khi Hoàn thành. Hoàn thành và Đã hủy là hết. |
| Ghi chú hoàn tiền/lý do hủy dài không lưu được | Cột `Note` từ 255 lên 500 ký tự, form và API giới hạn 300. |
| Đơn tự hủy vì hết hàng, khách không được báo | Mọi kiểu hủy đi qua một hàm `CancelAsync`, luôn gửi thư và nói đúng lý do. |
| Đã trả tiền mà đơn vẫn "Chưa thanh toán" khi có người sửa đơn cùng lúc | `PaymentLock` khóa dòng đơn trước khi ghi kết quả VNPay/ZaloPay. Chỉ trả "đã xử lý" (02) khi giao dịch thật sự đã ghi. |
| Mã giảm giá vừa hết hiệu lực bị bỏ qua im lặng | Đơn không được tạo; trang Thanh toán nói lý do, gỡ mã và hiện tổng tiền mới. |
| Đơn trả trước không trả tiền giữ hàng mãi | `UnpaidOrderWorker` tự hủy sau 24 giờ. Trang đặt xong, chi tiết đơn và thư đều ghi hạn. Cấu hình: `trien-khai.md` §4.1k. |

- **Migration:** `OrderRequestIdAndLongerNotes` (tự chạy khi Core khởi động).
- **Đổi hành vi cần nhớ:** đơn đã Hoàn thành không hủy được nữa, nên khách trả hàng sau khi nhận thì hoàn tiền ngoài hệ thống. Shop xác nhận tiền bằng tay cho đơn trả trước thì khách cũng nhận thư "Đã nhận thanh toán".
- **Bẫy:** không dùng `ChangeTracker.Clear()` rồi phát lại sự kiện trong cùng một scope: outbox của MassTransit nằm trong DbContext nên thư/sự kiện sẽ mất. Vì vậy chọn khóa dòng thay cho "xung đột thì thử lại".
- **Đã thử trên máy:** gửi ba yêu cầu đặt cùng lúc ra một đơn; tắt Catalog thì giỏ còn nguyên và hiện lại khi bật; mã hết lượt ngay trước lúc bấm; admin lùi/hủy đơn đã hoàn thành bị từ chối; ghi chú 300 ký tự ở cả bốn chỗ; bốn đơn cũ quá hạn tự hủy, thư vào Mailpit.
- **Đã lên Azure (13/12/2026, PR #95):** thay image Core, MVC và `docker-compose.yml`; web gián đoạn 1–2 giây, migration tự chạy. Lúc lên không có đơn trả trước nào chưa trả tiền nên không đơn nào bị tự hủy. Một đơn COD thật đặt ngay sau đó: kho giữ hàng và thư xác nhận đều chạy.
- **Quay lại bản cũ nếu cần** (trên máy chủ): image `ichie-core:truoc-pr95`, `ichie-mvc:truoc-pr95`, tệp `docker-compose.yml.truoc-pr95`, bản sao lưu `IchiEShopDb_truoc_pr95.bak` trong thư mục dữ liệu SQL. Bản cũ chạy được với CSDL đã nâng cấp nên thường không cần khôi phục CSDL.
- **Test:** 724/724 (thêm 51). Có project mới `test/IchiEShop.WebMvc.Test` chạy web MVC thật với API giả. Test thanh toán song song đã kiểm ngược: bỏ khóa dòng thì test hỏng.

### 4.64 Nhân bản Catalog khi đang có tải (2026-12-14)

Tìm thấy khi đo tải cho quyển đồ án; cả hai lỗi chỉ lộ khi bật thêm bản Catalog lúc đang có khách.

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| Bật thêm bản thì khách gặp 502 (7.532 trên 26.058 yêu cầu) | DNS của Docker có tên ngay khi container bật, ứng dụng chưa nghe cổng; YARP mặc định coi bản chưa kiểm là dùng được | `ReadyFirstDestinationsPolicy` ở Gateway, bật cho cụm `catalog` trong `docker-compose.yml`: có bản khỏe thì bản chưa kiểm không nhận khách |
| Bản mới chờ 120 giây rồi tự thoát | Phiên SQL của container đã tắt vẫn "sleeping" và giữ khóa `ichie-catalog-seed` hơn 20 phút; đóng kết nối không chắc nhả khóa | Gọi `sp_releaseapplock` trước khi đóng, tắt MARS ở kết nối giữ khóa |

- **Đo lại:** bật thêm hai bản khi đang có 20 luồng gọi liên tục, 3 lần: 61.550 yêu cầu, không còn 502 (2 lỗi 500 ở lần đầu).
- **Vẫn còn:** tắt một bản khi đang có tải thì 1,6–2% yêu cầu lỗi trong 30 giây đo, vì Gateway chỉ biết ở lần kiểm kế tiếp.
- **Gặp lại lỗi khóa** trên hệ thống chạy bản cũ: tìm phiên giữ khóa trong `sys.dm_tran_locks` (`resource_type = 'APPLICATION'`) rồi `KILL` phiên đó.
- Azure chỉ chạy một bản Catalog nên không gặp hai lỗi này. Test: thêm 3 ở Gateway.

### 4.65 Vá gói NuGet có lỗ hổng (PR #99, 2026-12-14, R20)

NuGet báo ba lỗ hổng của .NET, cùng loại từ chối dịch vụ (làm máy chủ tốn CPU, không lộ dữ liệu), đều vá ở 10.0.16.

| Lỗ hổng | Gói đang dùng | Shop có bị ảnh hưởng không |
|---|---|---|
| GHSA-jhxf-6qff-p2jg (cao) | `Microsoft.Bcl.Cryptography` 10.0.2 | Không. Bản cho .NET 10 của gói chỉ trỏ sang thư viện có sẵn trong .NET, không chứa mã lỗi; shop cũng không dùng các hàm bị lỗi |
| GHSA-47j5-f64q-w7xc (trung bình) | `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.Extensions.Identity.Core` 10.0.13 | Không. Lỗi nằm ở đăng nhập bằng passkey, shop không có |
| GHSA-fq9x-gv3c-8fxr (cao) | `Microsoft.Extensions.Identity.Core` 10.0.13 | **Có.** Đăng nhập, quên mật khẩu và đặt lại mật khẩu nhận tên/email dài tùy ý từ người chưa đăng nhập |

- **Gói nào kéo `Microsoft.Bcl.Cryptography` vào:** `Microsoft.AspNetCore.Authentication.JwtBearer` → `Microsoft.IdentityModel.Tokens`. Bản mới nhất của cả hai vẫn kéo 10.0.2, nên ghim 10.0.16 ở `ServiceDefaults`, `UserDirectory` và `IchiEShop.Testing`. Bỏ dòng ghim khi chúng tự kéo bản đã vá.
- **Identity:** gói Identity và EF Core của service này lên 10.0.16 (các gói EF trong một service phải cùng phiên bản). Service khác vẫn ở 10.0.13.
- **Giới hạn 256 ký tự:** bản vá của .NET ném lỗi khi tên có dấu dài quá 256 ký tự, nên chỉ nâng gói thì ba đường trên trả 500. `LoginDto`, `ForgotPasswordDto`, `ResetPasswordDto` nay giới hạn 256 ký tự (bằng cột trong CSDL) và trả 400.
- **Đã kiểm:** `--vulnerable` sạch cả 32 project; build 0 cảnh báo, kể cả trong Docker (SDK 10.0.405); test 730/730 (thêm 3 ở Identity). Chạy thử image Identity và Catalog mới với CSDL trống: đăng nhập, phân quyền bằng token và tên quá dài đều đúng.
- **Để sau:** khi nâng cả solution lên EF Core 10.0.16 thì bỏ được các dòng ghim `System.Security.Cryptography.Pkcs` (§4.13), vì gói EF SqlServer bản này tự kéo bản đã vá.
- **Đã lên Azure (16/12/2026):** chỉ thay image Identity, dựng bằng `docker compose build --pull identity` nên chạy .NET 10.0.16. Image cũ giữ trên máy chủ với nhãn `ichie-identity:truoc-pr99`. Đăng nhập gián đoạn khoảng 4 giây, không có migration, khóa ký JWT giữ nguyên (`kid` không đổi) nên khách đang đăng nhập không bị đăng xuất. Trên web thật: tên 300 ký tự có dấu trả 400 "Tên đăng nhập không quá 256 ký tự", sai tài khoản vẫn trả 400 như cũ. Image Identity mới mang theo các thay đổi nhỏ khác đã có trên `main` từ 12/12 (bỏ hotline mẫu, thêm kiểu thư cho Core), không ảnh hưởng bản đang chạy. Các service khác trên Azure vẫn ở 10.0.13 và không bị ảnh hưởng (bảng trên). Quay lại bản cũ: `docker tag ichie-identity:truoc-pr99 ichie-identity:latest` rồi `docker compose --profile public up -d --no-build --no-deps identity`.

### 4.62 Trợ lý AI qua Cloudflare Workers AI cho web trên Azure (2026-12-13)

- **Vì sao:** máy chủ Azure ở Hồng Kông, Google không phục vụ Gemini ở đó. Cloudflare nhận, miễn phí 10.000 đơn vị/ngày và không cần thẻ. Máy dev vẫn dùng Gemini.
- **Mã:** `CloudflareAssistantModel`, chọn khi `ASSISTANT_MODEL` bắt đầu bằng `@cf/`; thêm `ASSISTANT_CLOUDFLARE_ACCOUNT_ID`. `set-ai-key.sh` trên máy chủ mặc định hỏi khóa Cloudflare.
- **Chọn mô hình:** hỏi thật từ máy chủ Azure với danh sách hàng thật. `gemma-4-26b-a4b-it` tắt suy nghĩ cho kết quả tốt nhất (đúng tầm giá, không bịa thời gian giao, 2–5 giây, khoảng 33 đơn vị/câu). SEA-LION, Mistral Small, GLM 4.7 Flash đều bịa "2–4 ngày" giao tới Đà Nẵng dù chính sách không ghi.
- **Riêng tư:** Cloudflare không giữ và không huấn luyện bằng câu hỏi → không hỏi tuổi. Trang Chính sách bảo mật mẫu ghi cả hai dịch vụ, tự cập nhật nếu admin chưa sửa trang.
- **Đã lên Azure (13/12/2026, PR #93):** chỉ thay image Core và khóa trong `.env`. Hỏi thử 3 câu bằng trình duyệt trên web thật: đúng món, đúng giá, 2–4 giây/câu, không hỏi tuổi.
- Test: 673/673 (thêm 11).
- **Bẫy:** mô hình Cloudflare bị gỡ thì trả 410; hết phần miễn phí là 429 mã 3036 (khác 3040 là hết chỗ tạm thời).

### 4.61 Khung chat hai hướng: hỏi nhanh trợ lý AI hoặc gặp người của shop (2026-12-13)

- **Chủ shop yêu cầu:** hỏi nhanh thì AI gợi ý vài món đơn giản, mỗi khách 10 câu/ngày; muốn gặp người thì sang thẳng Zalo / Messenger. Thay cho ô nhắn tin qua email cũ của chatbot (form Liên hệ vẫn còn ở `/Home/Contact`).
- **Giao diện** (`enhance.js`, `components.css`): trang đầu có hai thẻ; tab "Hỏi AI" có câu gợi ý sẵn, thẻ sản phẩm, số câu còn lại. Cuộc trò chuyện giữ trong tab trình duyệt (`sessionStorage`) nên xem món rồi quay lại vẫn còn. Sửa luôn lỗi cũ: thanh đầu trang che mất nút đóng của khung chat ở màn hình thấp.
- **Máy chủ** (Core): `AssistantService` → `GeminiAssistantModel` (Interactions API, REST) hoặc `ClaudeAssistantModel` (SDK `Anthropic` 13.20.0), chọn theo tên mô hình. AI chỉ trả lời đáp + mã sản phẩm; giá, tên, ảnh lấy từ CSDL. Bảng mới `AssistantUsages` (migration `AddAssistantUsage`) chỉ giữ số đếm, không lưu câu hỏi.
- **Hạn mức:** 10 câu/khách/ngày (tài khoản hoặc IP), thêm mức chung 100 câu/ngày cho cả shop để chặn chi phí. Trừ lượt bằng một câu UPDATE có điều kiện nên bấm dồn cũng không vượt; AI lỗi thì trả lại lượt.
- **Mô hình:** chủ shop chọn **Gemini miễn phí** vì không có thẻ ngân hàng (Claude tính tiền riêng, gói Claude Pro không gồm API). Hai mô hình `gemini-3.5-flash-lite` → `gemini-3.6-flash`, cái đầu hết lượt thì dùng cái sau. Có thẻ thì đổi sang Claude bằng `set-ai-key.ps1 -Model haiku`, không phải sửa mã.
- **Điều khoản Gemini:** chỉ cho người từ 18 tuổi → khung chat hỏi tuổi trước câu đầu tiên, Core chặn câu chưa xác nhận. Khách tự khai nên vẫn còn rủi ro Google khóa API vì shop mô hình dễ có khách nhỏ tuổi.
- **Riêng tư:** bậc miễn phí cho Google đọc và dùng câu hỏi; Core che số điện thoại, email trước khi gửi, khung chat và trang Chính sách bảo mật nói rõ.
- **Đã thử bằng khóa Gemini thật (13/12/2026, trên máy):** 18 câu, tất cả do `gemini-3.5-flash-lite` trả lời, 1–2 giây/câu, khoảng 3.300–3.600 token vào và 60–80 token ra. Đúng phí giao hàng, không tự giảm giá, từ chối câu ngoài lề, không lộ lời dặn. Ban đầu chọn sai tầm giá (hỏi "tầm 1 triệu" ra món 349.000đ) vì mô hình nhỏ so số kém → gửi danh sách hàng **xếp theo giá tăng dần** và ghi rõ khoảng giá thì chọn đúng.
- **Bẫy:** Google trả lỗi theo hai kiểu. Sai khóa là HTTP **400** (không phải 401), thân là **mảng** `[{"error":{"code":400,…}}]`, khác tài liệu của họ.
- **Cấu hình, chi phí, cách bật:** `ichiE_Shop_API/docs/trien-khai.md` §4.1j. **Chưa có khóa API thì phần AI tự ẩn**, Zalo / Messenger vẫn chạy.
- **Trang chính sách mẫu tự cập nhật:** khi khởi động, trang nào admin chưa từng sửa sẽ nhận câu chữ mẫu mới (`DbInitializer.RefreshSamplePagesAsync`). Trang Chính sách bảo mật thêm mục trợ lý AI.
- **Giới hạn đã biết:** nhiều khách dùng chung một mạng (quán net, ký túc xá) mà chưa đăng nhập thì dùng chung 10 câu. Hạn mức miễn phí thật của Gemini chưa biết (xem ở `https://aistudio.google.com/rate-limit`).
- **Đã sửa lỗi đếm lượt:** nhiều câu gửi cùng lúc khi chưa có dòng đếm của ngày thì có câu bị báo hết lượt oan (thấy dòng vừa được tạo mà không xem số đếm). Test song song cũ hỏng 4/12 lần, sau sửa qua 16/16.
- **Azure (13/12/2026):** đã lên khung chat mới (PR #87–#90). Khóa AI trên máy chủ nhập riêng bằng `deploy/azure/set-ai-key.sh`, không có khóa thì chỉ hiện Zalo / Messenger. **Gemini không chạy được trên Azure** (đã thay bằng Cloudflare, xem §4.62): Google không phục vụ Gemini cho máy chủ ở Hồng Kông (`eastasia`), trả 400 `User location is not supported` dù khóa đúng. Trên máy ở Việt Nam thì chạy bình thường.
- Test: 662/662 (thêm 42).

## 5. Rủi ro & lỗi phát hiện khi rà (2026-09-24, bổ sung đến R31 ngày 2026-10-15) — trạng thái xử lý

| # | Mức | Vấn đề (đã kiểm trong code) | Đề xuất |
|---|---|---|---|
| R1 | 🔴 Cao | ✅ ĐÃ SỬA (A1). **Tra đơn theo mã lộ thông tin khách.** `GET api/orders/{orderCode}` công khai; `Account/OrderDetail` (`AccountController.cs` ~dòng 146) và `Checkout/Success` (`CheckoutController.cs` ~dòng 130) lấy đơn theo mã **không kiểm chủ đơn**. Mã đơn `ICE`+`yyMMdd`+4 số (`OrderService.cs` ~dòng 305) → chỉ ~9.000 mã/ngày, dò được → lộ tên, SĐT, địa chỉ. Mâu thuẫn với mục "Object-Level Authorization" trong README và dòng 15 "chống IDOR" của bảng đối chiếu. | Đăng nhập: chỉ chủ đơn hoặc Admin/Staff xem được; khách vãng lai tra đơn phải kèm SĐT/email đặt hàng; Success chỉ hiện đơn vừa đặt trong session; mã đơn ngẫu nhiên dài hơn. Thêm integration test "user B xem đơn user A → 404". — **Đã làm: API kiểm quyền xem (Admin/Staff · chủ đơn · đúng SĐT người nhận, 404 nếu không đủ quyền); `Checkout/Success` chỉ hiện đơn vừa đặt trong phiên; mã đơn `ICE`+ngày+6 số. Chưa có giới hạn số lần thử (rate limit) — để Sprint D nếu cần** |
| R2 | 🟠 TB | ✅ ĐÃ SỬA (A2). **Đánh giá sản phẩm không cần đăng nhập và tự duyệt** (`ReviewsController` POST không `[Authorize]`; `ReviewService` gán `Status="Approved"`). Mở cửa cho spam; trái FR-08 báo cáo CNPM ("đánh giá sản phẩm **đã mua**"). | Bắt buộc đăng nhập; chỉ khách có đơn `Completed` chứa sản phẩm; 1 đánh giá/sản phẩm/khách; admin ẩn/hiện được. — **Đã làm: `[Authorize]`, chỉ khách có đơn `Completed` chứa sản phẩm, 1 đánh giá/khách/sản phẩm (kể cả đã ẩn), tên lấy từ tài khoản, rating ngoài 1–5 bị từ chối; endpoint `reviews/eligibility` cho giao diện. Việc ẩn/hiện đánh giá ở admin còn lại ở C2** |
| R3 | 🟠 TB | ✅ ĐÃ SỬA (A3). **Khóa ký JWT nằm trong `WebApi/appsettings.json` đã commit** (vi phạm Guardrail #8 "secret ở user-secrets"). | Chuyển sang user-secrets/biến môi trường, file chỉ để placeholder; **đổi khóa** vì khóa cũ đã lộ trên GitHub. — **Đã làm: `appsettings.json` để trống `Jwt:Key`; đọc từ user-secrets/biến môi trường `Jwt__Key`; API **từ chối khởi động** nếu thiếu/ngắn hơn 32 ký tự/là khóa cũ (có test). **Khóa cũ vẫn còn trong lịch sử git → coi như đã lộ, không dùng lại**; nếu repo từng public thì cần đổi khóa ở mọi môi trường đã dùng** |
| R4 | 🟠 TB | ✅ ĐÃ SỬA (A4). **Phiên MVC sống lâu hơn token.** Cookie `SlidingExpiration=true` (2h, gia hạn khi dùng) còn JWT cố định 120'. Token hết hạn → `ApiClient.GetAsync` nuốt lỗi 401 trả rỗng → trang tài khoản/admin **trống âm thầm** dù vẫn "đăng nhập". | Cookie hết hạn cùng token (tắt sliding hoặc `ExpiresUtc` = hạn token); `ApiClient` gặp 401 → đăng xuất + chuyển trang đăng nhập. — **Đã làm: cookie hết hạn cùng lúc với JWT (tắt gia hạn trượt); `ApiClient` ghi nhận 401 → `ExpiredSessionFilter` đăng xuất và chuyển về `/Auth/Login` hoặc `/Admin/Login` (kèm `?expired=1` và thông báo), AJAX nhận 401 JSON. Đã thử thật bằng cách đổi khóa JWT giữa chừng** |
| R5 | 🟠 TB | ✅ ĐÃ SỬA (B3). **Phí vận chuyển không theo lựa chọn.** Checkout cho chọn "Hỏa tốc 55k" nhưng server luôn tính 30k/miễn phí ≥500k; lựa chọn chỉ lưu nhãn. Trái FR-05 ("chọn vận chuyển"). | Bảng phí theo phương thức tính **server-side** trong `OrderService`, UI hiển thị đúng số server trả. — **Đã làm: xem §4.6.** |
| R6 | 🟡 Thấp | ✅ ĐÃ SỬA (C3, PR #27). Khóa tài khoản không chặn phiên đang mở (token/cookie cũ còn hiệu lực). | JwtBearer `OnTokenValidated` kiểm `Status=="Locked"`; MVC kiểm lại khi 401 (R4). |
| R7 | 🟡 Thấp | ✅ ĐÃ SỬA (B6, PR #23). `OrderStatusHistory.ChangedBy` **không bao giờ được ghi** → lịch sử đơn không biết ai thao tác (luồng 1.5 đề cương: "ghi nhận lịch sử thao tác"). | Ghi tên/ID người đổi trạng thái (admin hoặc "Khách hàng"). |
| R8 | 🟡 Thấp | ✅ ĐÃ SỬA (B6, PR #23). `PaymentStatus` chỉ được gán `Unpaid` lúc tạo đơn, **không có đường nào đổi** → admin không "xác nhận thanh toán" được (FR quản trị đơn). | Thêm thao tác xác nhận thanh toán; COD tự `Paid` khi `Completed`. |
| R9 | 🟡 Thấp | ✅ ĐÃ SỬA một phần (A5). File rác `ichiE_Shop_API/0` (8 byte) đã bị commit. Role `Warehouse` được seed nhưng không dùng ở đâu. | Xóa file; quyết vai trò ở §8. — **Đã xóa file `0`; còn quyết định vai trò `Warehouse` ở §8** |
| R10 | 🟡 Thấp | ✅ ĐÃ SỬA (B2). Trang Sản phẩm tải `pageSize=100` rồi lọc phía client — ổn với 40 SP, sẽ sai khi >100 SP. | Chuyển lọc/sort/phân trang sang server (gộp với Sprint B2). — **Đã làm: xem §4.5.** |
| R11 | 🟡 Thấp | ✅ ĐÃ SỬA (A5). `POST /Auth/Logout` không có `[ValidateAntiForgeryToken]` (trang khác có thể ép người dùng đăng xuất). Các form đăng xuất đều đã render token sẵn. | Thêm attribute (gộp vào A5). — **Đã thêm `[ValidateAntiForgeryToken]` cho `POST /Auth/Logout` (mọi form đăng xuất đã có token)** |
| R12 | 🟠 TB | **`POST api/orders` tin `userId` do client gửi** → ai gọi API cũng gắn được đơn giả vào lịch sử/quyền hủy đơn của người khác. Phát hiện lúc làm A1. | **✅ ĐÃ SỬA (A1):** `UserId` luôn lấy từ token, bỏ qua giá trị trong body (có integration test). |
| R13 | 🟡 Thấp | ✅ ĐÃ SỬA (C3, PR #27 — đặt lại mật khẩu thu hồi token cũ; PR #34 — giới hạn tần suất theo IP ở MVC, PR #36 — lấy đúng IP sau Cloudflare). **Quên mật khẩu (B1) còn 2 giới hạn:** (1) chỉ chống spam theo tài khoản (60 giây, bộ nhớ trong) — chưa có rate limit theo IP/tổng, và vì MVC gọi API nên IP thấy ở API luôn là của MVC, nếu làm rate limit theo IP phải lấy IP thật từ header chuyển tiếp; (2) đặt lại mật khẩu không thu hồi JWT đang lưu hành (chung gốc với R6). | Gộp vào C3 (kiểm `SecurityStamp`/`Status` khi validate token) và rate limit ở Sprint D nếu cần. |
| R14 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #18). **Định dạng tiền tệ lệch giữa server và JS** (server ra dấu phẩy vì thiếu cấu hình culture, JS `toLocaleString('vi-VN')` ra dấu chấm) — thấy rõ nhất khi đổi phương thức vận chuyển ở Checkout (B3) nhưng đã có sẵn ở giỏ hàng trước đó. | ~~Cấu hình `RequestLocalization` (culture `vi-VN`) cho WebMvc~~ → đổi hướng: chỉ truyền culture lúc định dạng (`Money.Vi`), vì `RequestLocalization` làm model binding đọc sai số từ form (bẫy #44). — **Đã làm: xem §4.13.** |
| R15 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #29, §4.21). **Hạ tầng upload ảnh (B4) chưa dùng cho form cộng đồng** — ô chọn ảnh ở form gửi bài viết (`#articlePhotos`) và ký gửi (`#sellPhotos`) vẫn chỉ đếm số ảnh phía client, không gửi lên server (entity `BlogPostImage`/`ConsignmentImage` đã có sẵn, chỉ chưa nối). Không chặn FR bắt buộc nào (CNPM FR-09 chỉ đòi ảnh sản phẩm) nhưng roadmap B4 gốc có nhắc "dùng lại cho form cộng đồng" — để dành Sprint C/D nếu cần trọn vẹn. | Thêm `POST api/blog/{id}/images`, `api/consignments/{id}/images` dùng lại `IFileStorage`/`ImageUploadPolicy` sẵn có — phần khó (lưu trữ, validate) đã xong, chỉ còn nối controller + form. |
| R16 | 🟠 TB | ✅ ĐÃ SỬA (PR #18). **Ngưỡng miễn phí ship hiển thị ở giỏ hàng lệch với server** (phát hiện khi rà 2026-10-14). Server: `ShippingMethods.FreeShipThreshold = 500_000m`, thanh thông báo đầu trang cũng ghi "Freeship đơn 500K+". Nhưng `Views/Cart/Index.cshtml` dùng `Freeship = 1_000_000m`, ngăn giỏ dùng `main.js` `FREESHIP = 1000000`; `CartController.FreeshipThreshold = 1_000_000m` là hằng thừa không dùng. Hậu quả: giỏ 600.000đ vẫn hiện "Mua thêm 400.000đ để được freeship" và "Tính khi đặt hàng" dù thực tế đã được miễn phí (tiền thật vẫn đúng vì server tính lại). (`CART_PAGE_FREESHIP = 4000000` trong `main.js` là code demo của bản tĩnh, không chạy trên MVC.) | `Cart/Index` đọc thẳng `ShippingMethods.FreeShipThreshold` (WebMvc đã tham chiếu Application — bẫy #29); `/Cart/Summary` trả thêm `freeship` để ngăn giỏ dùng thay hằng JS; xóa hằng thừa trong `CartController`. Cỡ S, nên làm ngay đầu phiên sau. — **Đã làm: xem §4.13.** |
| R17 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #18). **Ảnh trong ngăn giỏ hàng sẽ vỡ nếu ảnh chính là ảnh tải lên (B4).** `CartController.BuildSummaryPayload` làm `Image.TrimStart('/')` còn `main.js` ghép `src="/${it.image}"` → URL tuyệt đối `http://localhost:5100/uploads/...` thành `/http://localhost:5100/...` (đúng kiểu lỗi bẫy #32 nhưng nằm ở JSON + JS nên lần thay 12 view ở B4 không phủ tới). Dữ liệu seed chưa lộ lỗi vì ảnh chính đều là ảnh tương đối. Cùng chỗ: `${it.name}` chèn `innerHTML` không escape (tên do admin nhập). | Payload trả `ImageUrl.Resolve(l.Image)`, JS dùng nguyên `it.image`; escape tên trước khi chèn. Cỡ S. — **Đã làm: xem §4.13.** |
| R18 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #18). **Dữ liệu seed có hạn dùng/định dạng cũ.** Coupon `GUNDAM15`, `PREORDER5`, `FREESHIP` đã hết hạn, `ICHIE2024` hết hạn 31/12/2026 → demo voucher cần gia hạn trong admin; banner seed có `LinkUrl` kiểu web tĩnh `products.html?category=…` (xem §4.12 bước 5). | Gia hạn trước buổi bảo vệ; test không được dựa vào dữ liệu seed có hạn (đã sửa test coupon ở PR #12). — **Đã làm: xem §4.13.** |
| R19 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #18). **Code/CSS thừa sau các đợt đổi giao diện:** CSS `.product-filter-card` (bộ lọc ngang cũ) không còn dùng; `main.js` còn các hàm demo của bản tĩnh (lọc client-side theo `priceRange`, `CART_PAGE_FREESHIP`, `cartPageItems` dữ liệu giả) — vô hại vì guard theo id không khớp trên MVC nhưng làm file nặng và dễ nhầm; comment cũ dòng 29 `Home/Index.cshtml`. | Dọn ở Sprint D (sau khi chốt giao diện); grep id/class trước khi xóa vì `main.js` dùng chung cho mọi trang. — **Đã làm: xem §4.13.** |
| R20 | 🟠 TB | ✅ ĐÃ SỬA (PR #18; đợt 12/2026: PR #99). **Gói phụ thuộc gián tiếp có lỗ hổng đã công bố:** `System.Security.Cryptography.Pkcs` 9.0.11 (đường kéo vào: `IchiEShop.Infrastructure` → `Microsoft.EntityFrameworkCore.SqlServer` 10.0.11 → `Microsoft.Data.SqlClient` 6.1.6) — GHSA-846f-f764-76mx (mức cao) và GHSA-2fmv-rv2c-59x7 (mức trung bình). Build ra 16 cảnh báo NU1902/NU1903 ở Infrastructure, Services, WebApi, Test; code không đổi — do cơ sở dữ liệu lỗ hổng NuGet mới cập nhật. | Thêm `PackageReference` trực tiếp tới bản đã vá của `System.Security.Cryptography.Pkcs` vào `IchiEShop.Infrastructure.csproj` (hoặc nâng EF Core SqlServer/SqlClient khi có bản kéo theo bản vá), build lại về 0 cảnh báo, chạy đủ test. Kiểm bằng `dotnet list package --vulnerable --include-transitive`. Cỡ S. — **Đã làm: xem §4.13.** Tháng 12/2026 NuGet báo thêm `Microsoft.Bcl.Cryptography` và hai gói Identity: **đã sửa, xem §4.65.** |
| R21 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #18). **Trang `/Cart` và ngăn giỏ im lặng khi thao tác thất bại**, trang Giỏ không tự xin lại token CSRF như PR #16 đã làm cho nút "Thêm giỏ". | Dùng chung `window.ichiPostCart` + báo lỗi — **Đã làm: xem §4.13.** |
| R22 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #18). **Tab Hàng mới / Pre-order ở trang chủ không lọc** (hàm lọc cũ dựng từ dữ liệu giả). | Lọc thẻ server render sẵn theo `data-status` — **Đã làm: xem §4.13.** |
| R23 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #18). **Ảnh nền carousel Cộng đồng vỡ** (`//assets/...`) + 2 chỗ ghép `"~/" + url` sẽ vỡ với ảnh tải lên. | Dùng `ImageUrl.Resolve` — **Đã làm: xem §4.13.** |
| R24 | 🟠 TB | ✅ ĐÃ SỬA (PR #18). **Trang 404 của thiết kế chưa port**; trang lỗi 500 là template mặc định và tự ném `NullReferenceException`. | Port `404.html` + `UseStatusCodePagesWithReExecute` — **Đã làm: xem §4.13.** |
| R25 | 🟠 TB | ✅ ĐÃ SỬA (PR #18). **Đổi ảnh chính sang ảnh có Id nhỏ hơn → 500** (vi phạm index lọc duy nhất). | Tắt trước bật sau trong giao dịch + test tích hợp — **Đã làm: xem §4.13.** |
| R26 | 🟠 TB | ✅ ĐÃ SỬA (PR #19, 2026-10-15). **Địa chỉ chưa theo đơn vị hành chính mới** — chỉ có 4 tỉnh mẫu + ô Quận/Huyện, trong khi từ 01/07/2025 cả nước còn 34 tỉnh/thành và bỏ cấp huyện (chủ shop phát hiện khi test). | `Application/Common/VietnamProvinces` (34 tỉnh, một nguồn) + partial `Shared/_ProvinceOptions` dùng ở Thanh toán và Sổ địa chỉ; bỏ ô Quận/Huyện, Thanh toán thêm ô Phường/Xã (`CheckoutVm.Ward` → `ward` của đơn). Cột `District` giữ trong DB cho địa chỉ/đơn cũ (không migration); giá trị tỉnh cũ ngoài danh mục vẫn hiện làm 1 lựa chọn. Ô Phường/Xã chọn theo tỉnh (PR #20): `wwwroot/assets/data/vn-wards.json` — 34 tỉnh, 3.321 phường/xã, 64 KB, tạo một lần từ provinces.open-api.vn API v2 (?depth=2) ngày 15/10/2026, khóa = đúng tên trong `VietnamProvinces`; `main.js` `initWardSelects`/`window.ichiFillWards` (giá trị cũ ngoài danh mục vẫn giữ). Khi nhà nước điều chỉnh địa giới, tải lại file này. Đã kiểm: lưu địa chỉ Vĩnh Long/Phường Phước Hậu, chọn ở Thanh toán tự điền đúng; dọn dữ liệu thử. |
| R27 | 🟠 TB | ✅ ĐÃ SỬA (PR #32). **Áp mã giảm giá ở trang Thanh toán tải lại cả trang** (`window.location.reload()`) → mất phương thức vận chuyển và tỉnh/phường khách vừa chọn, tổng tiền hiện lại theo vận chuyển tiêu chuẩn. Phát hiện ở vòng kiểm thử hồi quy cuối (TC-GH-07). | Áp mã bằng AJAX, cập nhật giảm giá + hidden `CouponCode` + tổng tại chỗ (`window.ichiCheckoutRecalc` dùng chung với đổi vận chuyển); mã sai báo đỏ; Enter trong ô mã không gửi form đặt hàng. Đã kiểm: Hỏa tốc + HCM/Bến Thành → áp `GUNDAM15` → −564.000đ, tổng 3.251.000đ, vẫn giữ lựa chọn; đặt hàng ra đúng số trên server. |
| R28 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #37). **Giỏ hàng + mã đang áp nằm trong Session bộ nhớ của MVC** → khởi động lại MVC (hoặc recycle Application Pool) là khách mất giỏ. Đã gặp khi kiểm (bẫy #56). | Cookie `ichie_cart` mã hóa bằng Data Protection (HttpOnly, SameSite=Lax, Secure khi HTTPS, 30 ngày); cookie bị sửa → giỏ trống, không lỗi trang. §4.28. |
| R29 | 🟡 Thấp | **Sau khi triển khai bản có C3, mọi phiên cũ hết hiệu lực một lần** (token cũ không có `sstamp`). | Bình thường — báo trước người dùng; ghi ở `trien-khai.md` §9. |
| R30 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #34, PR #36). **Chưa có giới hạn tần suất** cho quên mật khẩu (chỉ 60 giây/tài khoản, bộ nhớ trong) và tra đơn theo mã + SĐT. MVC gọi API nên IP thấy ở API là IP của MVC. | Nếu cần: `AddRateLimiter` ở MVC (thấy IP thật) cho `/Auth/ForgotPassword` và tra đơn. |
| R31 | 🟡 Thấp | **Script sao lưu: thư mục Backup mặc định của SQL Server chỉ quản trị viên đọc/xóa được** → chạy bằng tài khoản thường thì phần xoay vòng `.bak` chỉ cảnh báo. | Chạy bằng tài khoản quản trị/SYSTEM (lịch Task Scheduler trong `trien-khai.md` §7.1) hoặc `-OutDir` sang thư mục cấp quyền cho dịch vụ SQL. |
| R32 | 🔴 Cao | ✅ ĐÃ SỬA (PR #34). **Open redirect sau đăng nhập khách**: `/Auth/Login?returnUrl=https://trang-gia.com` đưa khách sang trang ngoài sau khi đăng nhập; `returnUrl=javascript:…` còn được JS gán thẳng vào `location.href`. (Đăng nhập admin đã kiểm đúng từ trước.) | `Url.IsLocalUrl` + `LocalRedirect`. |
| R33 | 🟠 TB | ✅ ĐÃ SỬA (PR #34). **API tạo đơn với phương thức thanh toán/SĐT bất kỳ** (`"XYZ"`, `"1"`) — chỉ form MVC giới hạn. | `PaymentMethods.Normalize` + mẫu SĐT ở DTO. |
| R34 | 🟠 TB | ✅ ĐÃ SỬA (PR #34). **Chuỗi quá dài ở form công khai và đăng ký → lỗi 500** (DTO không giới hạn độ dài, CSDL chặn). | `[StringLength]` khớp cột ở DTO + view-model. |
| R35 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #34). **Giỏ hàng tràn số int** → số lượng và tạm tính âm; giỏ nhận số lượng tùy ý. | Kẹp 1–99/dòng, cộng dồn bằng `long`. |
| R36 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #34). **Xung đột RowVersion → 500 "lỗi hệ thống"** (2 người mua món cuối cùng lúc). Dữ liệu không hỏng (giao dịch rollback) nhưng thông báo sai. | 409 + thông báo thử lại; test tích hợp 6 đơn song song. |
| R37 | 🟠 TB | ✅ ĐÃ SỬA (PR #34). **Ảnh chỉ kiểm Content-Type do client khai** → file HTML/script đổi đuôi .png lưu được lên máy chủ; form ký gửi/gửi bài cho khách vãng lai tải file. | Kiểm magic bytes + `nosniff`. |
| R38 | 🟠 TB | ✅ ĐÃ SỬA (PR #34). **Dữ liệu giả còn chạy trên mọi trang**: chatbot tra đơn luôn "Đơn demo…", chat trả lời "chat demo", 2 link `.html` 404; form nhận tin báo thành công nhưng không lưu; toast "Đã gửi thành công" trước khi server trả lời. Trái nguyên tắc "không bịa dữ liệu". | Nối dữ liệu thật — §4.25. |
| R39 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #34). **Bấm thẻ Chợ 2nd / thẻ gợi ý ở Giỏ → `/detail.html`** (404 trắng): hàm đoán slug của bản tĩnh. Thẻ 2nd luôn ảnh trống dù có ảnh khách gửi. | `data-detail-href` + gỡ hàm đoán slug; `ConsignmentItemDto.ImageUrl`. |
| R40 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #34). **Điểm chưa chuẩn**: "Ghi nhớ tôi" không tác dụng; nút Google/Facebook không làm gì; nhãn trạng thái đơn lệch giữa các trang; nhãn thanh toán lặp; admin thấy mã "BANK" thay tên; "Sản phẩm demo" ở trang Giới thiệu; truy vấn nhiều collection không tách; gói chậm bản vá. | §4.25. |
| R41 | 🟡 Thấp | ✅ ĐÃ SỬA (PR #35). Footer: "Bảo mật thông tin" trỏ `/Auth/Login`, "Điều khoản dịch vụ" trỏ `/Home/Contact`… — chưa có trang chính sách. | Cột "Chính sách" đọc trang tĩnh đang bật; ô "đồng ý điều khoản" ở form đăng ký và FAQ đổi trả ở trang Giới thiệu link tới trang tương ứng. |
| R42 | 🟡 Thấp | 🔶 CÓ PHƯƠNG ÁN (PR #36). Gọi thẳng API công khai (`blog/submit-form`, `consignment/submit-form`, `contact`) không bị giới hạn tần suất — rate limit đặt ở MVC vì API chỉ thấy IP của MVC. | Cloudflare Tunnel chỉ mở `/uploads/*` của API + luật WAF chặn phần còn lại (`trien-khai.md` §11.3 bước 2, 4). **Quyết định 19/10/2026:** chủ shop chưa có tên miền/máy chủ, chọn chờ Cloudflare — không thêm khóa nội bộ MVC↔API trong code. Làm khi có hạ tầng (cần: tên miền, máy chủ cài được cloudflared, chủ shop tự đăng nhập Cloudflare). |
| R43 | 🟠 TB | ✅ ĐÃ SỬA (PR #36). **Sau Cloudflare mọi request mang IP Cloudflare** → giới hạn tần suất theo IP gộp toàn bộ khách làm một (vài người gửi form là cả shop bị chặn), log mất IP thật; cookie không bắt buộc HTTPS. | `ReverseProxy__Mode=Cloudflare`: đọc `CF-Connecting-IP` chỉ khi đến từ dải Cloudflare/localhost; cookie `Secure` ở bản chạy thật. |

---

## 6. Đối chiếu đề cương — trạng thái cuối (2026-10-15)

**Nguồn:** ĐATN = đề cương đồ án tốt nghiệp (FR-01…07, bắt buộc); CNPM = báo cáo đồ án Công nghệ phần mềm (FR-01…13, NFR-01…08). Bảng chi tiết từng mã ↔ route: `ichiE_Shop_API/docs/doi-chieu-de-cuong.md`.

| Yêu cầu | Trạng thái | Làm ở |
|---|---|---|
| ĐATN FR-01 / CNPM FR-04, FR-05 — Tài khoản, hồ sơ, địa chỉ | ✅ (+ 34 tỉnh, phường/xã theo tỉnh) | B1, PR #6, #19–#21 |
| ĐATN FR-02, FR-03 / CNPM FR-01, FR-02 — Duyệt, tìm kiếm, lọc | ✅ | B2, PR #14 |
| ĐATN FR-04 / CNPM FR-03 — Giỏ hàng | ✅ (theo biến thể + món 2nd) | PR #2, #16, #18, #25 |
| ĐATN FR-05 / CNPM FR-06 — Thanh toán | ✅ | B3, PR #32 (R27) |
| ĐATN FR-06 / CNPM FR-07 — Theo dõi, hủy đơn | ✅ | PR #6, A1 |
| ĐATN FR-07 — Quản trị (sản phẩm, ảnh, voucher, banner, đơn, khách hàng, báo cáo) | ✅ | B4–B7 |
| CNPM FR-08 — Wishlist, đánh giá đã mua, hỗ trợ | ✅ | PR #6, A2, C2 |
| CNPM FR-09 — Danh mục, thương hiệu, series, sản phẩm, **biến thể**, ảnh | ✅ | B4, C1, PR #25 |
| CNPM FR-10 — Kho, nhà phân phối | ✅ | PR #3, C4 |
| CNPM FR-11 — Đơn hàng | ✅ | PR #2, B6 |
| CNPM FR-12 — Banner, voucher, liên hệ, trang tĩnh, góc trưng bày | ✅ trang tĩnh (PR #35); góc trưng bày — chủ shop quyết định không làm | B5, PR #35 |
| CNPM FR-13 — Phân quyền nhân viên, thống kê | ✅ | PR #3, #4, B7, C3 |
| NFR-01…08 | ✅ 8/8 | A, C3, D3, D4, D6, PR #18 |
| Sản phẩm bàn giao ĐATN (website, admin, CSDL, ERD/UML, kịch bản kiểm thử, hướng dẫn triển khai) | ✅ | D1–D5 |

Phạm vi mở rộng mà đề cương **cho phép để sau** (ghi vào "hướng phát triển" của báo cáo): cổng thanh toán thật, đồng bộ đơn vị vận chuyển, email SMTP thật, trang tĩnh/góc trưng bày (FR-12), giỏ hàng lưu DB (R28), rate limit (R30), chạy nhiều máy chủ.

---

## 7. Phương án điều chỉnh — lộ trình để dự án đi đúng hướng

### 7.1 Nguyên tắc
1. **Đề cương là tiêu chí nghiệm thu.** Mọi việc mới phải gắn một mã FR/NFR ở §6. Không làm tính năng ngoài đề cương khi FR bắt buộc (ĐATN) còn thiếu.
2. **Bảo mật trước tính năng.** Xong Sprint A mới sang B.
3. **Definition of Done cho mỗi việc:** code + test (unit cho service, integration cho quyền) + kiểm trên trình duyệt + dọn dữ liệu test + **cập nhật README, `doi-chieu-de-cuong.md` và văn bản này** + PR vào `main`.
4. Giữ nguyên các quy tắc cũ: không bịa dữ liệu, 0 inline style, chỉ commit CSS bản `wwwroot`.
5. **Không tạo thiết kế mới, không sửa bản thiết kế.** `E:\ichiE_Shop` là **bản thiết kế** (HTML/CSS/JS tĩnh, chỉ đọc để tham chiếu); mọi việc code chạy thật chỉ làm trong `E:\ichiE_Shop\ichiE_Shop_API` (Web API + MVC). Phần lớn việc ở §7.2 **đã có giao diện trong thiết kế** — chỉ cần nối dữ liệu thật (xem cột "Giao diện"). Màn hình nào đề cương yêu cầu mà thiết kế chưa có (trang Banner, Thương hiệu/Series ở admin, ô lọc thương hiệu/series) thì **ghép từ component có sẵn** (`.admin-table`, modal CRUD, `.admin-upload`, `.filter-select`…) theo đúng cách đã làm cho Danh mục/Nhà phân phối — không vẽ bố cục mới.

### 7.2 Lộ trình (cỡ việc: S ≈ nửa ngày, M ≈ 1 ngày, L ≈ 2–3 ngày)

**Sprint A — Vá rủi ro & dọn (bắt buộc làm trước)**

| ID | Việc | Gắn với | Cỡ |
|---|---|---|---|
| A0 | ✅ Push nhánh tài khoản khách + dashboard, mở PR #6, merge | — | S — *PR #6 (`feature/admin-dashboard-design`) đã merge 2026-09-28* |
| A1 | ✅ Chặn lộ đơn theo mã (R1, R12) + integration test chủ/không chủ | NFR-01 | M |
| A2 | ✅ Đánh giá: bắt buộc đăng nhập + chỉ khách đã mua + 1 đánh giá/SP (R2) | CNPM FR-08 | M |
| A3 | ✅ JWT key sang user-secrets/biến môi trường, đổi khóa (R3) | NFR-01 | S |
| A4 | ✅ Đồng bộ hạn cookie–token, xử lý 401 trong `ApiClient` (R4) | NFR-01 | S |
| A5 | ✅ Xóa file rác `ichiE_Shop_API/0` (R9); thêm CSRF cho `POST /Auth/Logout` (R11) | NFR-01, NFR-05 | S |

**Sprint B — Đóng khoảng trống đề cương ĐATN (bắt buộc)**

| ID | Việc | Giao diện | Gắn với | Cỡ |
|---|---|---|---|---|
| B1 | ✅ Quên mật khẩu: Identity `GeneratePasswordResetTokenAsync`/`ResetPasswordAsync`; email **mô phỏng** ghi file vào `mail-outbox/` (SMTP thật để hướng phát triển) — xem §4.4 | ✅ dùng lại ô "Quên mật khẩu" của `auth.html` | ĐATN FR-01 | M |
| B2 | ✅ Lọc thương hiệu/series/trạng thái; chuyển lọc/sort/phân trang sang API (`brandId`, `seriesId`, `status`, `minPrice`, `maxPrice`) (R10) — xem §4.5 | ✅ đã làm: thêm ô thương hiệu/series dùng lại `.filter-select` | ĐATN FR-03 | M |
| B3 | ✅ Phí vận chuyển theo phương thức, tính server-side (R5) — xem §4.6 | ✅ có sẵn: 2 lựa chọn vận chuyển ở `checkout.html` (không phải 3 như ghi nhầm trước đây) | ĐATN FR-05 | S |
| B4 | ✅ Upload + quản lý ảnh sản phẩm (kiểm loại/kích thước, lưu `wwwroot/uploads/products`, đặt ảnh chính) — xem §4.7. **Form cộng đồng CHƯA nối** (R15) | ✅ đã làm: gallery + upload thật trong modal sản phẩm, dùng lại đúng class `.admin-upload` của thiết kế | ĐATN FR-07 | L |
| B5 | ✅ Banner: API + Admin/Banners (pattern modal CRUD) + trang chủ đọc banner đang bật — PR #22, §4.12 | ⚠️ thiết kế chưa có trang → ghép `.admin-table` + modal + `.admin-upload`; trang chủ giữ nguyên slider hiện có | ĐATN FR-07 | M |
| B6 | ✅ Xác nhận thanh toán + ghi `ChangedBy` vào lịch sử đơn (R7, R8) — PR #23 | ✅ trang chi tiết đơn admin đã có | ĐATN quản trị đơn | S |
| B7 | ✅ *(Dashboard, chuông thông báo, xuất file: xem §4.3)* PR #24: Revenue thêm **top sản phẩm bán chạy** + **danh sách sản phẩm tồn thấp** (dùng chung ngưỡng `LowStockThreshold`) | ✅ có sẵn: bảng `.admin-table` | ĐATN FR-07 "báo cáo" | S |

**Sprint C — Khớp báo cáo ĐA CNPM (nên có)**

| ID | Việc | Gắn với | Cỡ |
|---|---|---|---|
| C1 | ✅ (PR #26) CRUD Thương hiệu, Series ở admin (thiết kế chưa có trang → tái dùng nguyên pattern + component của Danh mục) | CNPM FR-09 | M |
| C2 | ✅ (PR #27) Kiểm duyệt đánh giá ở admin (ẩn/hiện) | CNPM FR-08, FR-12 | S |
| C3 | ✅ (PR #27) Chặn phiên của tài khoản bị khóa (R6) + thu hồi khi đổi mật khẩu/vai trò | NFR-01 | S |
| C4 | ✅ (PR #28) Kho: nhập, điều chỉnh có lịch sử (chủ dự án chọn "làm hết") | CNPM FR-10 | L |

**Sprint D — Chất lượng & minh chứng bảo vệ (GATE 6)**

| ID | Việc | Gắn với | Cỡ |
|---|---|---|---|
| D1 | ✅ (PR #32) Cập nhật `README.md` + `doi-chieu-de-cuong.md` theo mã FR của **cả 2** văn bản (hiện dừng ở 19/09, 36 test) | GATE 6 | M |
| D2 | ✅ (PR #32) Kịch bản kiểm thử thủ công + biên bản (bảng test case ↔ FR, kết quả, ảnh chụp) | Sản phẩm bàn giao ĐATN | M |
| D3 | ✅ (PR #30) Kiểm responsive 375/768/1280 cho trang chính + admin, sửa lỗi vỡ layout | NFR-03 | M |
| D4 | ✅ (PR #31) Hướng dẫn triển khai (IIS) + script sao lưu/khôi phục DB | Sản phẩm bàn giao, NFR-07 | S |
| D5 | ✅ (PR #32) Sơ đồ chương 3–4: use case tổng quát, activity đặt hàng/xử lý đơn, sequence đặt hàng; cập nhật ERD/UML theo code | Chương 3–4 báo cáo | M |
| D6 | ✅ Việt hóa lỗi Identity (`IdentityErrorDescriber`) — làm kèm B1 | NFR-08 | S |

Thứ tự khuyến nghị: **A0 → A1–A5 → B1–B7 → D1–D2 (làm song song dần) → C → D3–D6**. D1 nên cập nhật sau mỗi sprint thay vì dồn cuối.

**Trạng thái 2026-10-15: toàn bộ lộ trình A–D đã xong** (cộng thêm biến thể sản phẩm và địa chỉ mới theo yêu cầu chủ shop). Việc còn lại chỉ là "hướng phát triển" ở §6.

---

## 8. Cần chủ dự án quyết

1. **Lưu bản thiết kế hiện có vào git hay không** — *không phải làm thiết kế mới.* Trong `E:\ichiE_Shop` (bản thiết kế) có 47 file đã sửa/thêm nhưng chưa commit (`*.html`, `assets/`, `admin/`, `database/`, một phần `docs/`, `.gitignore`); bản trên GitHub (`main`, nhánh cũ `feature/static-ui-audit`) là bản thiết kế cũ hơn. Chọn: (a) commit nguyên trạng lên một nhánh riêng rồi PR để GitHub giữ đúng bản thiết kế đang dùng làm tham chiếu (đề xuất), hoặc (b) để nguyên ngoài git. Cả hai đều không ảnh hưởng web MVC.
2. ~~**Phạm vi FR báo cáo CNPM**~~ — **đã quyết (15/10/2026):** làm biến thể sản phẩm (PR #25) và kho (C4, PR #28). Ngày 16/10/2026 chủ shop chốt: **làm trang tĩnh** (PR #35), **không làm góc trưng bày**.
3. ~~**Quên mật khẩu — có cần SMTP thật không?**~~ — **đã làm:** SMTP thật (PR #50), Docker gửi Gmail của shop (PR #54), quên mật khẩu bằng mã OTP (PR #53, #55).
4. **Vai trò:** đề xuất ánh xạ actor "Quản lý cửa hàng" ↔ role `Admin` (xem doanh thu, quản lý tài khoản), "Quản trị viên" ↔ role `Staff`. Role `Warehouse` đang seed nhưng không dùng — bỏ, hoặc gán cho việc kho nếu làm C4.
5. **Nhánh remote `feature/khoa-ten-viec`** chưa rõ nội dung/chủ — kiểm với nhóm trước khi xóa hay merge.
6. **Đề xuất giao diện đang chờ chủ shop chọn** (nêu trong các buổi chỉnh giao diện 2026-10-12, chưa làm): (a) gộp thẻ sản phẩm thành 1 component dùng chung — cần chọn **một** kiểu thẻ vì các bản ở Home/Products/Cart đang hơi khác nhau (§4.9); (b) thu gọn phần đầu trang Sản phẩm; (c) đổi thứ tự "thương hiệu" và "cam kết/series" ở cuối trang chủ; (d) cho chọn **nhiều** giá trị trong một nhóm lọc (hiện mỗi nhóm một giá trị — cần API nhận danh sách).
7. ~~**Khi nào tạm dừng hỏi**~~ — chủ dự án đã yêu cầu "làm hết những việc còn lại" (15/10/2026); đã làm hết Sprint B–D. Đây là điểm dừng báo cáo cuối giai đoạn 2.

---

## 9. Bẫy đã gặp — đọc kỹ trước khi làm

1. **main.js ghi đè nội dung server-render.** Nhiều hàm init guard theo id/class rồi render data giả (rỗng vì MVC không nạp `products.js`) → xóa nội dung thật. Đã gặp: `#productGrid`, `#cartPageItems`, `#checkoutSubmit/#checkoutSubtotal…`, `#loginForm/#registerForm`, `#blogGrid/#usedGrid/#postArticle`. **Cách xử lý:** đọc hàm init → đổi **đúng** id phần nguy hiểm, **giữ** id phần an toàn (tab, toggle, carousel); grep CSS trước.
2. **Không feed `window.ICHIE` bằng data thật:** template main.js ghi thẳng `innerHTML` không escape → stored XSS.
3. **Browser cache main.js cũ:** kiểm `performance.getEntriesByType('resource')` (`transferSize:0` = cache). Đã fix gốc bằng `asp-append-version`.
4. **`@(...)` trong `<script>` bị HTML-encode** (`'` → `&#x27;`) → chuỗi JS dùng `@Html.Raw(JsonSerializer.Serialize(x))`.
5. **Thuộc tính `hidden` bị CSS đè** khi class có `display:flex` → dùng class/`.style.display`.
6. **`asp-for` + `value=` tay** trên cùng input có thể xung đột → hidden field dùng `name=` thuần.
7. **Tin server, không tin client:** tiền/phí luôn tính ở `OrderService`; UI chỉ hiển thị số server trả.
8. **0 inline style trong Razor** — cần style động thì render `data-*` rồi gán qua JS.
9. Console log tab cũ tồn đọng qua navigate → nghi lỗi đã fix vẫn hiện thì **mở tab mới**.
10. Sửa `.cshtml`/controller phải **dừng server** trước khi build (DLL bị khóa), rồi chạy lại.
11. **Endpoint AJAX của MVC không nên `[Authorize]`:** fetch đi theo redirect sang trang login và nhận HTML → parse JSON lỗi. Trả JSON `needLogin` thay vào (xem `WishlistController`).
12. **`ApiClient` nuốt lỗi** (trả `null`/rỗng khi 401/500) → trang trống mà không báo lỗi. Khi thấy trang trống, kiểm token hết hạn trước (R4).
13. **`PUT api/auth/me` ghi đè cả ngày sinh/giới tính** → form chỉ sửa họ tên/SĐT phải gửi lại giá trị hiện có (xem Admin/Profile).
14. **`UnitOfWork` không được đụng `DbContext` trong `Dispose`** (xem §4.3).
15. **Xóa user bằng `sqlcmd`** báo lỗi `QUOTED_IDENTIFIER` (bảng Identity có index lọc) → chạy `sqlcmd -I`.
16. **Seed đã có dữ liệu cho `khach`** (1 địa chỉ mặc định, 2 sản phẩm yêu thích, 2 đơn) → test đừng giả định rỗng; dọn dữ liệu test về đúng seed.
17. `asp-validation-summary`/`asp-validation-for` render class `-valid` khi không lỗi → không style class đó bằng `.admin-badge` (xem §4.3).
18. **`WebApplicationFactory` chỉ áp cấu hình ghi đè SAU khi builder chạy xong** → đọc `builder.Configuration["..."]` sớm trong `Program.cs` sẽ không thấy giá trị test (ví dụ khóa JWT: token ký bằng giá trị test nhưng kiểm bằng giá trị đọc sớm → 401 lạ). Đọc cấu hình lười (qua `Configure<IConfiguration>`/`app.Configuration` sau `Build()`).
19. **Git Bash đổi tham số bắt đầu bằng `/` thành đường dẫn Windows** (`/abc…` → `C:/Program Files/Git/abc…`): base64 ngẫu nhiên có thể bắt đầu bằng `/` nên khi truyền khóa vào `dotnet user-secrets set` hãy dùng hex (`randomBytes(48).toString('hex')`).
20. **Cờ bool trên query string (`?denied=1`) không bind được** vào tham số `bool` (chỉ hiểu `true/false`) → nhận `string?` rồi so sánh. (Lỗi này làm thông báo "không có quyền quản trị" ở `/Admin/Login` không hiện từ PR #5.)
21. **`JwtBearer` với token sai chữ ký trên endpoint công khai không trả 401** — request vẫn chạy như khách vãng lai. Vì vậy phiên hết hạn chỉ bị phát hiện ở endpoint cần đăng nhập (đã xử lý bằng `ExpiredSessionFilter`), không phải ở mọi lời gọi API.
22. **`AddIdentityCore` không tự thêm token provider** → `GeneratePasswordResetTokenAsync` ném lỗi "No IUserTwoFactorTokenProvider named 'Default'". Phải `.AddDefaultTokenProviders()`; hàm này (và `DataProtectionTokenProviderOptions`) nằm trong shared framework ASP.NET nên `IchiEShop.Services.csproj` có `<FrameworkReference Include="Microsoft.AspNetCore.App" />` (đã gỡ 2 `PackageReference` Extensions thừa vì sinh cảnh báo NU1510).
23. **Token đặt lại mật khẩu dựa vào Data Protection keys.** Mất/đổi khóa (chạy container không lưu keys, đổi máy, xóa `%LOCALAPPDATA%\ASP.NET\DataProtection-Keys`) thì mọi liên kết đã gửi thành vô hiệu — khách chỉ cần xin liên kết mới. Khi triển khai nên cấu hình `PersistKeysToFileSystem`.
24. **Test dựng `WebApplicationFactory` phải cùng `[Collection("Integration")]`.** `Program.cs` dùng Serilog bootstrap logger, chỉ "đóng băng" được một lần: hai host khởi động song song thỉnh thoảng nổ `The logger is already frozen` (test đỏ chập chờn). Từng gặp khi `JwtKeyStartupTests` chạy song song với `ApiIntegrationTests`.
25. **Trong cùng một tab, sau khi đăng nhập AJAX thì token CSRF của form cũ hết hiệu lực** (token gắn với danh tính) → khi thử bằng JS đừng POST lần hai bằng form cũ; tải lại trang hoặc gọi thẳng API bằng `curl`.
26. **Razor không có cú pháp rút gọn cho thuộc tính HTML boolean có điều kiện** (`disabled`, `checked`, `selected`) — viết `disabled="@(cond ? "disabled" : null)"` (giá trị `null` thì Razor **bỏ hẳn** thuộc tính, không in ra `disabled=""`); viết `@(cond ? "disabled" : "")` sẽ luôn in thuộc tính (dù rỗng), có thể vẫn kích hoạt tùy trình duyệt.
27. **Thay DOM bằng `outerHTML`-swap (không phải `innerHTML`) khi phần tử con có `id` mà code khác dùng `document.getElementById` để tìm** — `outerHTML` giữ nguyên `id` trên phần tử mới nên các lần gọi `getElementById` sau đó vẫn thấy đúng phần tử (nhưng listener gắn trực tiếp lên nó thì mất — phải ủy quyền sự kiện lên phần tử cha ổn định, xem §4.5).
28. **So khớp giá phải dùng "giá hiệu lực" (`SalePrice ?? Price`), không phải `Price`** — nếu không, sản phẩm đang giảm giá sẽ rơi vào sai khoảng lọc (giá hiển thị trên card là giá hiệu lực, lọc theo `Price` sẽ ra kết quả người dùng thấy vô lý).
29. **`WebMvc` tham chiếu thẳng `Application`** (không chỉ gọi API qua `ApiClient`) → hằng số/công thức nghiệp vụ đơn giản dùng chung cả hai phía (ví dụ `ShippingMethods`) nên đặt trong `Application/Common`, KHÔNG lặp lại công thức ở MVC — tránh lặp lại kiểu "Bám ĐÚNG công thức server thật" bằng comment nhắc nhở như đã làm với ngưỡng miễn ship trước Sprint B3.
30. **`ViewBag`/tổng tiền phải được set lại ở MỌI nhánh trả về cùng một View`** — `CheckoutController.Place` từng chỉ set `ViewBag.ShippingFee/Discount/Total` ở nhánh GET `Index`, quên set khi POST thất bại rồi `return View("Index", vm)`, khiến trang hiện "0đ" sai. Gộp logic dùng chung vào một hàm private là cách tránh lặp bẫy này.
31. **Script `<script>` chèn vào DOM qua `innerHTML` (kể cả qua `fetch().then(html => el.innerHTML = html)`) KHÔNG tự chạy** — trình duyệt không thực thi thẻ script được gắn theo cách này (khác với script có sẵn khi tải trang). Mọi tương tác của nội dung nạp qua modal AJAX (partial `_ProductForm`, …) phải xử lý bằng ủy quyền sự kiện đặt sẵn ở `_AdminLayout.cshtml` (nghe trên `#adminModalBody`), không đặt `<script>` trong chính partial.
32. **`<img src="~/@absoluteUrl">` (Razor tilde-slash) không nhận ra URL tuyệt đối** — `~/` chỉ thay bằng PathBase của ứng dụng rồi NỐI THẲNG phần còn lại, nên `~/http://host/x.jpg` ra `/http://host/x.jpg` (vỡ ảnh). Ảnh có thể ở origin khác (Web API, Sprint B4) phải qua helper chuẩn hóa (`ImageUrl.Resolve`) và bỏ hẳn `~/`, dùng `src="@resolved"` với đường dẫn `/`-tuyệt-đối hoặc URL đầy đủ.
33. **`<img>` hiển thị ảnh khác origin không cần CORS** (CORS chỉ áp dụng cho `fetch`/`XMLHttpRequest`/canvas readback) — không cần sửa `Cors:AllowedOrigins` chỉ vì thêm ảnh từ origin khác, dễ tưởng nhầm là phải cấu hình.
34. **Server dev tắt = "bấm không được".** Hai server chạy bằng preview/phiên Claude sẽ dừng khi phiên kết thúc → trình duyệt báo `ERR_CONNECTION_REFUSED` hoặc nút AJAX (thêm giỏ, yêu thích…) không phản hồi. Trước khi kết luận có lỗi, chạy lại `ichie-api` (:5100) rồi `ichie-mvc` (:5200) — MVC cần API để lấy dữ liệu.
35. **`main.js` tự gắn AOS (có `transform`) cho mọi `.main > section`** — phần tử có `transform` thành khung chứa của con `position:fixed` (ngăn trượt, lớp phủ…) → con bị lệch/không ẩn được. Khối bọc phần tử fixed dùng `<div>` (xem `#shopBrowse`, §4.10).
36. **`_Layout` phụ thuộc thứ tự anh em kề nhau:** header → `.rail-backdrop` → `.layout` (CSS `.brand-bar.is-scrolled + .rail-backdrop + .layout > .nav-rail`). Không chèn partial/phần tử nào vào giữa; phần tử mới đặt cuối `<body>` (như `_SearchOverlay`).
37. **CSS cũng bị cache như JS** (bẫy #3) — mọi `<link rel="stylesheet">` tới file trong `wwwroot` phải có `asp-append-version="true"`.
38. **Token CSRF in sẵn trên trang có thể cũ** khi người dùng đăng nhập/đăng xuất ở tab khác (token gắn với danh tính) → POST AJAX trả 400. Luồng AJAX quan trọng cần đường xin token mới (`GET /Cart/Token`) và thử lại một lần — không được bỏ `[ValidateAntiForgeryToken]`.
39. **Vá file bằng `String.replace` trong script:** chuỗi thay thế hiểu `$$` là một dấu `$`, `$&` là chuỗi khớp → code JS chứa `$$(...)` bị hỏng âm thầm. Dùng hàm thay thế `(m) => text` hoặc `split().join()`, rồi grep lại kết quả.
40. **Test không được phụ thuộc ngày hiện tại qua dữ liệu seed** (coupon seed có hạn dùng) — test tự tạo dữ liệu với hạn tính từ `DateTime.UtcNow`.
41. **Mục menu đang chọn phải so cả controller lẫn action** khi nhiều trang thuộc cùng controller (`HomeController` có Index/About/Contact) — xem `activeIf` trong `_NavRail.cshtml`.
42. **Trình duyệt ẩn (pane không hiển thị) không chạy transition CSS** → đo `getBoundingClientRect()` sau khi mở ngăn ra vị trí cũ. Tắt transition tạm khi đo, hoặc chụp ảnh khi pane đang hiển thị.
43. **"Build 0 cảnh báo" phải đo lại mỗi lần**: NuGet audit có thể thêm cảnh báo lỗ hổng (NU1902/NU1903) khi cơ sở dữ liệu lỗ hổng cập nhật dù code không đổi (R20). **Lệnh `--vulnerable` chỉ thấy gói NuGet, không thấy .NET nằm trong image Docker:** khi .NET ra bản vá thì dựng lại bằng `docker compose build --pull`, rồi kiểm bằng `docker run --rm ichie-identity --list-runtimes` (§4.65).
44. **Đừng bật `RequestLocalization` vi-VN chỉ để in tiền dấu chấm** — model binding sẽ đọc form theo vi-VN (dấu chấm là phân cách nghìn) nên ô số "12.5" thành 125 ở form admin. Truyền culture lúc định dạng: `x.ToString("N0", Money.Vi)` (`Application/Common/Money`).
45. **EF InMemory không kiểm index lọc duy nhất và bỏ qua giao dịch** → lỗi kiểu R25 chỉ lộ khi chạy SQL Server thật. Nghiệp vụ dính index duy nhất (ảnh chính, slug, mã coupon…) phải có test tích hợp (`ApiIntegrationTests` chạy trên `IchiEShopDb_IntegrationTest`).
46. **`Url.Content("~/" + x)` khi `x` đã bắt đầu bằng `/` → `//...`** = URL không giao thức, trình duyệt hiểu đoạn đầu là tên miền (`http://assets/...`). Ảnh đã qua `ImageUrl.Resolve` thì dùng thẳng, không bọc thêm `~/`/`Url.Content`.
47. **`UseStatusCodePagesWithReExecute` chạy cho MỌI phản hồi lỗi có body rỗng** — kể cả fetch/AJAX (400 CSRF, 404) và file tĩnh thiếu. Action đích phải trả rỗng cho các trường hợp đó (xem `HomeController.StatusCodePage`), nếu không JS sẽ nhận nguyên trang HTML thay cho phản hồi cũ.
48. **Trước khi xóa "code chết" trong `main.js`:** kiểm cả điều kiện dữ liệu (`window.ICHIE` rỗng → hàm `return` ngay dù phần tử tồn tại), id đã đổi có chủ đích (bẫy #1), class trang gắn qua `ViewData["MainClass"]`, 2 trang `Layout = null`; lập đồ thị ai-gọi-ai rồi mới xóa; xóa xong `node --check` + grep lại từng tên + smoke test tương tác.
49. **Lọc thẻ bằng thuộc tính `hidden`** phải kèm luật CSS `[hidden]{display:none}` đúng phạm vi vì `.product-card` có `display:flex` (cùng gốc bẫy #5); thẻ vừa hiện lại cần `AOS.refresh()` để không kẹt ở trạng thái mờ.
50. **Script `.ps1` có chữ tiếng Việt phải lưu UTF-8 có BOM** — Windows PowerShell 5.1 đọc file không BOM theo bảng mã ANSI; byte UTF-8 có thể thành ký tự ngoặc kép kiểu Word (`“ ”`) mà PowerShell coi là dấu nháy → lỗi cú pháp khó hiểu.
51. **`$PSScriptRoot` rỗng trong giá trị mặc định của `param`** ở script "advanced" (có `[Parameter(...)]`) trên PowerShell 5.1 → gán mặc định rỗng rồi tính sau khối `param` (xem `restore-db.ps1`).
52. **File `.bak` do tài khoản dịch vụ SQL Server ghi**, thư mục Backup mặc định thường chỉ quản trị viên đọc được → người dùng thường không liệt kê/xóa được; tìm bản sao lưu gần nhất qua `msdb.dbo.backupset` + `backupmediafamily` (R31).
53. **Đo bố cục khi trang có AOS:** phần tử `data-aos="fade-left/right"` đang dịch `transform` → bộ đo báo nhầm "bị cắt mép". Tắt bằng style tạm `[data-aos]{transform:none!important;transition:none!important;opacity:1!important}` trước khi đo. Cuộn bằng `scrollTo` không kích hoạt AOS → ảnh chụp trắng; cuộn bằng chuột (`computer scroll`) hoặc thêm class `aos-animate`.
54. **Đo "tràn ngang" bằng `scrollWidth` không bắt được nội dung bị khung `overflow:hidden` cắt mất** (vd nút trượt khối Sale) — phải đo thêm phần tử có cạnh vượt mép màn hình.
55. **View Razor được biên dịch lúc build** (không bật runtime compilation): sửa `.cshtml` phải dừng MVC → build → chạy lại; còn CSS/JS trong `wwwroot` chỉ cần tải lại trang.
56. ~~**Khởi động lại MVC làm mất giỏ hàng + mã đang áp**~~ — đã hết từ PR #37 (giỏ lưu cookie mã hóa). Nhưng **đổi/mất khóa Data Protection** (xóa `%LOCALAPPDATA%\ASP.NET\DataProtection-Keys`, chạy pool không Load User Profile) vẫn làm giỏ cũ thành trống và phải đăng nhập lại.
57. **`window.confirm()` trong trình duyệt tự động trả `false`** → nút có hộp xác nhận (hủy đơn…) trông như "bấm không ăn". Khi kiểm bằng script: `window.confirm = () => true` rồi gửi form.
58. **Tài khoản mẫu `admin`/`khach` được tạo lại khi thiếu** (`DbInitializer.EnsureUserAsync`) với mật khẩu mặc định → môi trường thật: đổi mật khẩu/khóa, đừng xóa.
59. **Đừng tải lại trang sau thao tác AJAX trên form còn đang nhập dở** (R27) — mọi lựa chọn chưa gửi (radio-button kiểu nút, select phụ thuộc) sẽ mất; cập nhật DOM tại chỗ từ JSON server trả.
60. **Service mới cần thêm phụ thuộc mà test cũ đã `new Service(uow)`**: thêm tham số tùy chọn `IFileStorage? storage = null` — DI vẫn chọn constructor đầy đủ nhất, test cũ không phải sửa (R15).
61. **Script đặt trong heredoc của Git Bash có thể mất dấu `\\`** (regex `\\(` thành `\(`) — viết script vào file bằng công cụ ghi file rồi mới chạy; chuỗi `\u0000` qua `node -e` còn ghi ra ký tự NUL thật vào file C# (git coi là file nhị phân).
62. **Integration test thay `IFileStorage` bằng `FakeFileStorage`** → mọi kiểm tra chỉ đặt trong `LocalFileStorage` sẽ không được test tích hợp chạm tới. Quy tắc nghiệp vụ (vd chữ ký ảnh) đặt ở tầng Service/Application.
63. **Bộ bò link chỉ thấy link trong HTML server render** — link do JS tạo lúc chạy (chatbot của `enhance.js`) phải grep riêng `\.html` trong JS.
64. **Admin/chủ đơn xem được đơn dù SĐT sai** (API cho Admin/Staff/chủ đơn) — khi thử chatbot tra đơn, phải đăng xuất mới kiểm được nhánh khách vãng lai.
65. **Rate limit đếm chung theo policy + IP**: thử tra đơn nhiều lần sẽ khóa luôn form liên hệ/gửi bài trong 1 phút (cùng `public-forms`) — chờ hết cửa sổ trước khi kiểm tiếp.
66. **Đặt sau proxy (Cloudflare) mà quên `ReverseProxy__Mode=Cloudflare`** → mọi khách cùng một IP (của Cloudflare): giới hạn tần suất chặn cả shop, log toàn IP Cloudflare. Ngược lại, đừng tin `CF-Connecting-IP`/`X-Forwarded-For` từ mọi nguồn — chỉ từ dải proxy thật, nếu không ai cũng tự gắn header để lách giới hạn.
67. **Microservice: Core API giờ ở cổng 5110, cổng 5100 là Gateway.** Chạy theo thứ tự Core → Gateway → MVC (`.claude/launch.json` có `ichie-api` :5110, `ichie-gateway` :5100). Thiếu Gateway thì MVC báo "Không kết nối được máy chủ" dù Core vẫn chạy. Đừng đổi `App:SelfUrl` của Core sang 5110 — URL ảnh phải đi qua Gateway.
68. **Route Gateway xét theo `Order`**: đường dẫn con thuộc service khác (vd `/api/products/{id}/reviews` là của Core) phải có `Order` nhỏ hơn route cha (`/api/products/**` của Catalog), và thêm ca vào `GatewayRoutingTests`.
69. **Test WebApplicationFactory đọc cấu hình sớm → dùng `builder.UseSetting(...)`**, không dùng `ConfigureAppConfiguration`: Program đọc `Jwt:SigningKey` / `Jwt:PublicKey` trước `builder.Build()`, lúc đó cấu hình thêm bằng ConfigureAppConfiguration chưa có hiệu lực.
70. **`harness.Consumed.Any(...)` / `Published.Any(...)` của MassTransit trả false NGAY khi bus đã "nhàn rỗi"** (dù có truyền CancellationToken) → test chạy riêng thì đạt, chạy cả lớp thì trượt. Tự chờ bằng vòng lặp `Select(...).Any()` + `Task.Delay` (xem `PublishAccountAsync`).
71. **Cài lại / chép CSDL Identity: chạy `migrate-identity.sql` TRƯỚC khi Identity khởi động lần đầu** (không thì Identity tự tạo admin với mật khẩu mẫu; script vẫn ghi đè được bằng tài khoản thật). `Identity` là từ khóa T-SQL — đừng dùng làm tên cột/bí danh.
72. **Core không còn bảng tài khoản trong mô hình EF** nhưng bảng `AspNet*` vẫn nằm trong CSDL Core (cố ý). Đừng tạo migration xóa chúng trước khi chắc dữ liệu đã chép sang Identity.
73. **Tồn kho: đừng sửa `CatalogProducts.StockQuantity` (trước G4: `Products.StockQuantity`) trực tiếp ở Core** — đó là bản sao, sẽ bị `ProductStockChanged` ghi đè. Đổi tồn qua Inventory (màn Kho hàng / API `/api/inventory`). Test Core muốn kiểm tồn thì gửi `ProductStockChanged` qua bus thử nghiệm.
74. **Sự kiện do consumer phát qua outbox KHÔNG hiện trong `harness.Published`** của bộ test MassTransit (sự kiện phát từ request HTTP thì có) → kiểm kết quả saga qua CSDL (vd bảng StockReservations). Chờ sự kiện dùng `BusWait` ở `test/IchiEShop.Testing`.
75. **Consumer đọc-rồi-ghi cùng một dòng → cần RowVersion + ReadCommitted** (đã đặt chung ở `IchiEShop.Messaging`). Thêm consumer mới chỉ THÊM dòng con (vd lịch sử) mà không sửa dòng cha thì thông điệp trùng xử lý song song sẽ ghi trùng — hãy chạm dòng cha có RowVersion.
76. **Sản phẩm ở Core là BẢN SAO (`CatalogProduct`), Id do Catalog cấp** (`ValueGeneratedNever`): test Core phải tự đặt Id (`TestIds.Next()`), đừng thêm sản phẩm ở Core — tạo qua Catalog (`/api/products`) hoặc phát `ProductCatalogChanged` trên bus thử nghiệm. Bảng `Products`/`Categories`… cũ vẫn còn trong CSDL Core nhưng **không còn được cập nhật** — đừng đọc chúng.
77. **Chép danh mục sang Catalog TRƯỚC khi Catalog chạy lần đầu** (`migrate-catalog.sql`): Catalog thấy CSDL trống sẽ tự nạp 40 sản phẩm mẫu và phát sự kiện ghi đè bản sao ở Core. Cột NOT NULL mới của Catalog phải có `HasDefaultValue` vì script seed SQL không ghi cột đó (đã gặp với `StockVersion`).
78. **Đừng bật lại cache trong tiến trình cho Catalog** — chạy nhiều bản (G5) mỗi bản giữ cache riêng → dữ liệu cũ sau khi admin sửa. Cần cache thì để ở Gateway/Cloudflare.
79. **Khóa phiên SQL (`sp_getapplock` với `@LockOwner = Session`) phải dùng kết nối KHÔNG pool** (`Pooling = false`): kết nối trả về pool thì phiên SQL vẫn sống → khóa không nhả, các bản khác chờ tới hết hạn (test nạp mẫu đồng thời bắt được lỗi này).
80. **Container chạy Linux — đường dẫn file phân biệt hoa/thường.** Thêm ảnh / css / js mới thì tên trong CSDL / view phải khớp đúng hoa/thường với file (Windows không báo lỗi, Docker thì 404).
81. **Không dựng nhiều host WebApplicationFactory song song trong một tiến trình test** — logger Serilog khởi động dùng chung ("The logger is already frozen"). Muốn giả nhiều bản: gọi hàm cần thử song song trên các scope riêng.
82. **ENTRYPOINT của container phải ở dạng exec (`["dotnet", …]`), đừng bọc `sh -c`**: shell Linux loại bỏ mọi biến môi trường có tên không hợp lệ với nó (chứa dấu gạch ngang, vd `Yarp__Clusters__catalog__Destinations__catalog-1__Address`) → ứng dụng im lặng dùng giá trị trong `appsettings.json`. Nghi ngờ thì soi `docker compose exec <svc> sh -c "tr '\0' '\n' < /proc/1/environ"`.
83. **Bộ đệm BuildKit dùng chung giữa nhiều image build song song phải có `sharing=locked`** — nếu không, chúng dọn file tạm của nhau và build hỏng ngẫu nhiên.
85. **Chạy migration lúc khởi động phải có thử lại.** SQL Server trả lời được trên `master` trước khi CSDL người dùng khôi phục xong → EF tưởng CSDL chưa có, phát `CREATE DATABASE` rồi chết với lỗi 1801. Dùng `MigrateWithRetryAsync`, đừng gọi thẳng `MigrateAsync`. Health check kiểu `SELECT 1` trên `master` KHÔNG bảo đảm CSDL của service đã dùng được.
86. **`docker compose up -d` không dựng lại image.** Sửa mã xong phải `docker compose build <service>` (hoặc `up -d --build`), nếu không container vẫn chạy mã cũ và bạn sẽ đi tìm lỗi ở chỗ không có lỗi.
87. **Đừng đánh giá tiếng Việt qua PowerShell 5.1** — nó hiện chữ rác (mojibake) dù dữ liệu hoàn toàn đúng. Mở bằng trình duyệt hoặc ghi ra file UTF-8 rồi xem.
84. **Sơ đồ Mermaid: tránh dấu `;` trong câu thoại của sequence** (Mermaid hiểu là hết câu → lỗi parse) và **đừng để `http://` trong nhãn** (bị hiểu thành link markdown, hiện chữ "Unsupported markdown: link" ngay trên hình). Sửa xong nên render thử thật, đừng chỉ nhìn code.
88. **`docker compose up -d mvc` dựng lại cả Core và Identity theo `.env`.** Đang cho Core gửi vào Mailpit bằng biến tạm (`SMTP_HOST=mailserver …`) mà gõ lệnh này không kèm các biến đó thì Core quay về Gmail thật. Chỉ thay một service thì thêm `--no-deps`; trước khi thử gửi thư thì xem `docker exec ichie-core-1 printenv Email__Smtp__Host`.
89. **Thay container Core/Identity xong, Gateway có thể gửi nhầm chỗ tối đa 5 phút.** YARP phân giải lại tên mỗi 10 giây; trúng lúc container đang bị thay thì báo "Failed to reload config" rồi 5 phút sau mới thử lại. Trong lúc đó Core và Identity có thể đổi IP cho nhau: API trả 404 hoặc 502, đăng nhập hỏng, dù mọi container đều `healthy`. **Đã sửa ở PR #86 (§4.60):** Gateway tự hồi phục trong vài giây, đừng quay lại dùng `AddDnsDestinationResolver`. Chỗ nào còn chạy image Gateway cũ thì xử lý bằng `docker compose restart gateway`.

---

## 10. Quy trình chuẩn mỗi việc

1. Xác định mã FR/NFR (§6) và việc trong lộ trình (§7).
2. Đọc trang tĩnh + hàm init tương ứng trong `main.js`/`enhance.js` (nếu có UI).
3. Kiểm DTO/API có đủ field; kiểm dữ liệu thật trong DB (`sqlcmd -I`) — tránh lọc ra rỗng.
4. Backend: DTO ở `Application/DTOs`, interface ở `Application/Interfaces/Services`, service ở `Services/Services`, đăng ký DI ở `Services/Extensions/ServiceCollectionExtensions.cs`; lỗi nghiệp vụ ném `BusinessException`; API luôn lọc theo `UserId` trong token khi là dữ liệu cá nhân.
5. View bám nguyên markup, đổi id nguy hiểm, JS riêng trong `@section Scripts`; grep `style="` = 0.
6. Dừng server → `dotnet build` (0 warning — riêng cảnh báo NuGet audit xem R20) → `dotnet test` (hiện 730/730: Core 454 + Identity 125 + Catalog 74 + Gateway 43 + Inventory 26 + Web MVC 8).
7. Chạy 2 app, kiểm bằng DOM/console + chụp ảnh; test luồng ghi thật rồi **dọn dữ liệu test**.
8. **Git:** tạo nhánh `feature/<việc>` từ `main` → commit phạm vi `ichiE_Shop_API/` + `docs/ban-giao-ui-mvc.md` (không kéo file thiết kế trong `ichiE_Shop_Design/`) → push → PR vào `main` → merge (merge commit) → kéo `main` → xóa nhánh local + remote.
9. Cập nhật README, `doi-chieu-de-cuong.md`, `kiem-thu-thu-cong.md` (nếu thêm/đổi chức năng), văn bản này (Definition of Done §7.1).

**Tài liệu kỹ thuật trong `ichiE_Shop_API/docs/`:** `doi-chieu-de-cuong.md` (FR/NFR ↔ route) · `trien-khai.md` (IIS, cấu hình, sao lưu) · `so-do.md` (sơ đồ) · `kiem-thu-thu-cong.md` (52 ca). Script: `ichiE_Shop_API/scripts/backup-db.ps1`, `restore-db.ps1`.

**Chạy dev:** `.claude/launch.json` → `ichie-api` (:5100, Swagger `/swagger`), `ichie-mvc` (:5200, admin `/Admin`). DB: `IchiEShopDb_Code` (tự migrate + seed khi API khởi động); test integration dùng `IchiEShopDb_IntegrationTest`.
**Tài khoản demo:** `admin`/`Admin@123` (Admin) · `khach`/`Khach@123` (Customer).

---
*Bàn giao bởi 01 · cập nhật lần cuối 2026-10-19 (sau PR #37 — giỏ hàng lưu cookie) · Hiến pháp ichiE Shop v1.0 — Mục 6/7/8/9.*
