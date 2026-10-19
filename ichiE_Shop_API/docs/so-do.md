# Sơ đồ phân tích & thiết kế — ichiE Shop

> Sprint D5. Các sơ đồ dùng cho chương 3–4 của báo cáo, **vẽ theo code hiện tại** (15/10/2026, sau PR #31).
> Viết bằng [Mermaid](https://mermaid.js.org/) — GitHub và VS Code (extension Markdown Preview Mermaid) tự vẽ.
> Cần ảnh cho Word: dán từng khối vào <https://mermaid.live> → *Actions → PNG/SVG*.

Mục lục: [1. Use case tổng quát](#1-use-case-tổng-quát) · [2. Activity — đặt hàng](#2-activity--khách-đặt-hàng) ·
[3. Activity — xử lý đơn](#3-activity--admin-xử-lý-đơn) · [4. Sequence — đặt hàng](#4-sequence--đặt-hàng) ·
[5. Sequence — đăng nhập & thu hồi phiên](#5-sequence--đăng-nhập--thu-hồi-phiên) · [6. ERD](#6-erd--cơ-sở-dữ-liệu) ·
[7. Trạng thái](#7-máy-trạng-thái)

---

## 1. Use case tổng quát

Tác nhân: **Khách vãng lai**, **Khách hàng** (kế thừa khách vãng lai), **Nhân viên** (role `Staff`),
**Quản lý cửa hàng** (role `Admin`, kế thừa nhân viên — thêm Doanh thu và Tài khoản).

```mermaid
flowchart LR
    G([Khách vãng lai])
    C([Khách hàng])
    S([Nhân viên - Staff])
    A([Quản lý - Admin])
    C -. kế thừa .-> G
    A -. kế thừa .-> S

    subgraph Shop["Website ichiE Shop"]
        UC1(Xem trang chủ, danh mục, chi tiết SP)
        UC2(Tìm kiếm và lọc sản phẩm)
        UC3(Quản lý giỏ hàng)
        UC4(Đăng ký / đăng nhập / quên mật khẩu)
        UC5(Đặt hàng + áp voucher)
        UC6(Gửi liên hệ hỗ trợ)
        UC7(Gửi bài viết / ký gửi đồ cũ kèm ảnh)
        UC8(Quản lý hồ sơ, sổ địa chỉ)
        UC9(Theo dõi / hủy đơn của tôi)
        UC10(Danh sách yêu thích)
        UC11(Đánh giá sản phẩm đã mua)
    end

    subgraph Admin["Khu quản trị /Admin"]
        AD1(Quản lý sản phẩm, ảnh, biến thể)
        AD2(Danh mục, thương hiệu, series, NCC)
        AD3(Kho: nhập, điều chỉnh, lịch sử)
        AD4(Xử lý đơn hàng, xác nhận thanh toán)
        AD5(Banner, trang tĩnh, voucher)
        AD6(Duyệt bài cộng đồng, định giá ký gửi)
        AD7(Kiểm duyệt đánh giá, xử lý liên hệ)
        AD8(Xem doanh thu, bán chạy, tồn thấp)
        AD9(Quản lý tài khoản, phân quyền)
    end

    G --- UC1 & UC2 & UC3 & UC4 & UC5 & UC6 & UC7
    C --- UC8 & UC9 & UC10 & UC11
    S --- AD1 & AD2 & AD3 & AD4 & AD5 & AD6 & AD7
    A --- AD8 & AD9
```

*Ghi chú*: khách vãng lai đặt hàng được (không bắt buộc đăng nhập); đơn khi đó không gắn tài khoản và chỉ tra được bằng
mã đơn + SĐT nhận hàng.

---

## 2. Activity — khách đặt hàng

```mermaid
flowchart TD
    start([Bắt đầu]) --> browse[Xem chi tiết sản phẩm]
    browse --> hasVar{Sản phẩm có biến thể?}
    hasVar -- Có --> pick[Chọn màu / phiên bản<br/>hoặc tình trạng Cũ = món 2nd]
    hasVar -- Không --> add
    pick --> add[Thêm vào giỏ]
    add --> more{Mua tiếp?}
    more -- Có --> browse
    more -- Không --> cart[Mở giỏ: sửa số lượng, áp voucher]
    cart --> checkout[Trang Thanh toán]
    checkout --> logged{Đã đăng nhập?}
    logged -- Có --> addr[Chọn địa chỉ từ sổ<br/>hoặc nhập mới]
    logged -- Không --> manual[Nhập họ tên, SĐT,<br/>tỉnh/thành, phường/xã, địa chỉ]
    addr --> ship
    manual --> ship[Chọn vận chuyển:<br/>Tiêu chuẩn / Hỏa tốc]
    ship --> pay[Chọn thanh toán:<br/>COD / chuyển khoản / ví]
    pay --> submit[Bấm Đặt hàng]
    submit --> valid{Server kiểm: tồn kho,<br/>biến thể, món 2nd, voucher}
    valid -- Lỗi --> err[Hiện lỗi, giữ nguyên form] --> checkout
    valid -- Hợp lệ --> create[Tạo đơn trong transaction:<br/>trừ kho, khóa món 2nd,<br/>tăng lượt voucher, ghi lịch sử Pending]
    create --> success[Trang Đặt hàng thành công<br/>+ xóa giỏ]
    success --> stop([Kết thúc])
```

---

## 3. Activity — admin xử lý đơn

```mermaid
flowchart TD
    start([Đơn mới - Pending]) --> notify[Chuông thông báo + Dashboard]
    notify --> open[Admin mở chi tiết đơn]
    open --> ok{Còn hàng,<br/>thông tin hợp lệ?}
    ok -- Không --> cancel[Đổi sang Cancelled<br/>tự hoàn kho / mở bán lại món 2nd]
    cancel --> hist
    ok -- Có --> confirm[Confirmed:<br/>xác nhận & đóng gói]
    confirm --> deliver[Delivering:<br/>giao cho đơn vị vận chuyển]
    deliver --> done[Completed:<br/>khách đã nhận]
    done --> paid{Đã thu tiền?}
    paid -- Chưa --> markPaid[Xác nhận thanh toán<br/>kèm ghi chú]
    paid -- Rồi --> hist
    markPaid --> hist[Mỗi bước ghi OrderStatusHistory<br/>kèm người thao tác]
    hist --> stop([Kết thúc])
```

Khách tự hủy được khi đơn còn `Pending` (trang Đơn hàng của tôi) — cũng hoàn kho và ghi lịch sử "Khách hàng".

Hệ thống **không ép** admin đi đúng thứ tự trên (để sửa được thao tác nhầm); quy tắc cứng duy nhất: đơn đã `Cancelled` không mở lại được (kho đã hoàn), muốn bán lại phải tạo đơn mới.

---

## 4. Sequence — đặt hàng

```mermaid
sequenceDiagram
    autonumber
    actor K as Khách
    participant MVC as Web MVC<br/>CheckoutController
    participant AC as ApiClient
    participant API as Web API<br/>OrdersController
    participant OS as OrderService
    participant DB as SQL Server

    K->>MVC: POST /Checkout/Place (form + CSRF token)
    MVC->>MVC: Kiểm ModelState, dựng dòng hàng từ giỏ (cookie mã hóa)
    MVC->>AC: PostAsync("api/orders", body)
    AC->>API: POST api/orders [Bearer JWT nếu đã đăng nhập]
    API->>API: UserId lấy từ token (bỏ qua giá trị client gửi)
    API->>OS: CreateAsync(dto, userId)
    OS->>DB: BEGIN TRANSACTION
    loop Mỗi dòng hàng
        OS->>DB: Đọc Product / ProductVariant / ConsignmentItem
        alt Không đủ hàng, biến thể sai, món 2nd đã bán
            OS-->>API: BusinessException
            API-->>AC: 400 { success:false, message }
            AC-->>MVC: (ok=false, error)
            MVC-->>K: Hiện lỗi trên form
        end
        OS->>DB: Trừ tồn biến thể + sản phẩm / đánh dấu món 2nd Sold
    end
    OS->>DB: Kiểm voucher, tăng UsedCount
    OS->>OS: Phí ship = ShippingMethods.CalculateFee(method, subtotal)
    OS->>DB: INSERT Order, OrderItems (snapshot tên/giá/SKU), OrderStatusHistory(Pending)
    OS->>DB: COMMIT
    OS-->>API: OrderDto
    API-->>AC: 200 { success:true, data }
    AC-->>MVC: (ok=true, OrderDto)
    MVC->>MVC: Lưu "mã đơn|SĐT" vào Session, xóa giỏ
    MVC-->>K: 302 → /Checkout/Success?code=ICE…
```

---

## 5. Sequence — đăng nhập & thu hồi phiên

```mermaid
sequenceDiagram
    autonumber
    actor U as Người dùng
    participant MVC as Web MVC
    participant API as Web API
    participant ID as ASP.NET Identity
    actor AD as Admin

    U->>MVC: POST /Auth/Login
    MVC->>API: POST api/auth/login
    API->>ID: CheckPasswordSignIn (lockout khi sai nhiều lần)
    API-->>MVC: JWT (sub, roles, sstamp = SecurityStamp), hạn 120'
    MVC-->>U: Cookie đăng nhập (hết hạn cùng JWT)

    AD->>API: Khóa tài khoản / đổi vai trò
    API->>ID: UpdateSecurityStamp(user)

    U->>MVC: Mở trang Tài khoản
    MVC->>API: GET api/orders/mine [Bearer JWT cũ]
    API->>ID: OnTokenValidated: so sstamp với DB
    API-->>MVC: 401 (stamp đã đổi)
    MVC->>MVC: ExpiredSessionFilter: đăng xuất cookie
    MVC-->>U: 302 → /Auth/Login?expired=1
```

---

## 6. ERD — cơ sở dữ liệu

24 bảng nghiệp vụ (tính cả `AspNetUsers`; chưa tính các bảng `AspNet*` khác của Identity). Kiểu dữ liệu rút gọn; cột audit
(`CreatedAt/UpdatedAt`) chỉ ghi ở bảng cần cho nghiệp vụ.

```mermaid
erDiagram
    AspNetUsers ||--o{ Addresses : "có"
    AspNetUsers ||--o{ Orders : "đặt"
    AspNetUsers ||--o{ Reviews : "viết"
    AspNetUsers ||--o{ Wishlists : "thích"
    AspNetUsers |o--o{ ContactRequests : "phụ trách"

    Categories ||--o{ Categories : "cha-con"
    Categories ||--o{ Products : "chứa"
    Brands |o--o{ Products : "sản xuất"
    Series |o--o{ Products : "thuộc"
    Suppliers |o--o{ Products : "cung cấp"

    Products ||--o{ ProductImages : "có ảnh"
    Products ||--o{ ProductVariants : "có biến thể"
    Products ||--o{ Reviews : "được đánh giá"
    Products ||--o{ Wishlists : "nằm trong"
    Products |o--o{ OrderItems : "được mua"
    Products ||--o{ StockMovements : "biến động"
    Suppliers |o--o{ StockMovements : "nhập từ"

    Coupons |o--o{ Orders : "áp cho"
    Orders ||--|{ OrderItems : "gồm"
    Orders ||--o{ OrderStatusHistories : "lịch sử"

    BlogCategories ||--o{ BlogPosts : "chứa"
    BlogPosts ||--o{ BlogPostImages : "có ảnh"
    ConsignmentItems ||--o{ ConsignmentImages : "có ảnh"

    AspNetUsers {
        string Id PK
        string UserName
        string Email
        string FullName
        string Status "Active | Locked"
        string SecurityStamp
    }
    Addresses {
        int Id PK
        string UserId FK
        string RecipientName
        string Phone
        string Province "34 tỉnh/thành"
        string Ward
        string AddressLine
        bool IsDefault
    }
    Categories {
        int Id PK
        int ParentId FK
        string Title
        string Slug UK
        int Position
        bool IsActive
    }
    Brands {
        int Id PK
        string Name
        string Slug UK
        bool IsActive
    }
    Series {
        int Id PK
        string Name
        string Slug UK
        bool IsActive
    }
    Suppliers {
        int Id PK
        string Name
        string Phone
        string Status
    }
    Products {
        int Id PK
        int CategoryId FK
        int BrandId FK
        int SeriesId FK
        int SupplierId FK
        string Name
        string Slug UK
        string SKU UK
        decimal Price "CHECK >= 0"
        decimal SalePrice
        int StockQuantity "= tổng biến thể nếu có"
        string ProductStatus
        decimal Rating "CHECK 0..5"
        bool IsDeleted "xóa mềm"
        bytes RowVersion "concurrency"
    }
    ProductImages {
        int Id PK
        int ProductId FK
        string ImageUrl
        bool IsPrimary "unique lọc: 1 ảnh chính/SP"
        int Position
    }
    ProductVariants {
        int Id PK
        int ProductId FK
        string Color
        string Edition "Standard | Limited"
        string SKU
        decimal Price "null = giá sản phẩm"
        int StockQuantity "CHECK >= 0"
        bool IsActive
    }
    StockMovements {
        int Id PK
        int ProductId FK
        int VariantId
        string Type "Import | Adjust"
        int Quantity
        int StockBefore
        int StockAfter
        int SupplierId FK
        decimal UnitCost
        string CreatedBy
    }
    Reviews {
        int Id PK
        int ProductId FK
        string UserId FK
        int Rating "CHECK 1..5"
        string Status "Approved | Hidden"
    }
    Wishlists {
        string UserId PK,FK
        int ProductId PK,FK
    }
    Coupons {
        int Id PK
        string Code UK
        string DiscountType "Amount | Percent"
        decimal DiscountValue
        decimal MinOrderAmount
        int UsageLimit
        int UsedCount
        datetime ExpiryDate
        string Status
    }
    Orders {
        int Id PK
        string OrderCode UK
        string UserId FK "null = khách vãng lai"
        int CouponId FK
        string RecipientPhone
        string ShippingMethod
        decimal Subtotal
        decimal ShippingFee
        decimal DiscountAmount
        decimal GrandTotal "CHECK = Subtotal + Ship - Discount"
        string PaymentStatus "Unpaid | Paid"
        string OrderStatus
    }
    OrderItems {
        int Id PK
        int OrderId FK
        int ProductId FK
        int VariantId
        int ConsignmentItemId
        string ProductName "snapshot"
        decimal UnitPrice "snapshot"
        int Quantity
        decimal LineTotal "computed"
    }
    OrderStatusHistories {
        int Id PK
        int OrderId FK
        string Status
        string ChangedBy "người thao tác"
        datetime ChangedAt
    }
    StaticPages {
        int Id PK
        string Slug UK
        string Title
        string Content "văn bản thuần, không HTML"
        bool IsPublished
        bool ShowInFooter
        int Position
        string UpdatedBy
    }
    Banners {
        int Id PK
        string ImageUrl
        string LinkUrl
        int Position
        bool IsActive
    }
    BlogCategories {
        int Id PK
        string Title
        string Slug UK
    }
    BlogPosts {
        int Id PK
        int BlogCategoryId FK
        string Title
        string Slug UK
        string Source "Team | Community"
        string Status "Draft | Pending | Published | Rejected"
    }
    BlogPostImages {
        int Id PK
        int BlogPostId FK
        string ImageUrl
        int Position
    }
    ConsignmentItems {
        int Id PK
        string Name
        string Condition "like-new | good | painted | missing"
        decimal UsedPrice "giá admin định"
        string BaseProductSlug "gắn SP gốc -> mục Hàng cũ"
        string Status "PendingPricing | Selling | Sold | Rejected"
    }
    ConsignmentImages {
        int Id PK
        int ConsignmentItemId FK
        string ImageUrl
        int Position
    }
    ContactRequests {
        int Id PK
        string Code "LH-xxxxxx"
        string FullName
        string Message
        string Status "New | Processing | Resolved"
        string AssignedTo FK
        datetime ResolvedAt
    }
```

Quan hệ không có khóa ngoại cứng (cố ý, để giữ lịch sử khi bản ghi gốc bị xóa): `OrderItems.VariantId`,
`OrderItems.ConsignmentItemId`, `StockMovements.VariantId`, `ConsignmentItems.BaseProductSlug` (theo slug).

---

## 7. Máy trạng thái

```mermaid
stateDiagram-v2
    direction LR
    state "Đơn hàng" as O {
        [*] --> Pending: khách đặt
        Pending --> Confirmed: admin xác nhận & đóng gói
        Pending --> Cancelled: khách / admin hủy (hoàn kho)
        Confirmed --> Delivering: giao vận chuyển
        Confirmed --> Cancelled: admin hủy (hoàn kho)
        Delivering --> Cancelled: admin hủy (hoàn kho)
        Delivering --> Completed: khách nhận
        Completed --> [*]
        Cancelled --> [*]
    }
```

Luồng thường gặp; admin có thể chọn trạng thái khác để sửa nhầm, trừ việc mở lại đơn đã hủy.

```mermaid
stateDiagram-v2
    direction LR
    state "Món ký gửi" as K {
        [*] --> PendingPricing: khách gửi (kèm ảnh)
        PendingPricing --> Selling: admin định giá
        PendingPricing --> Rejected: admin từ chối
        Selling --> Sold: có đơn mua
        Sold --> Selling: đơn bị hủy
        Selling --> Rejected
    }
```
