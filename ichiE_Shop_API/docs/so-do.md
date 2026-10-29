# Sơ đồ phân tích & thiết kế — ichiE Shop

> Các sơ đồ dùng cho chương 3–4 của báo cáo, **vẽ theo code hiện tại** (30/10/2026, sau PR #44 — đã tách microservice).
> Viết bằng [Mermaid](https://mermaid.js.org/) — GitHub và VS Code (extension Markdown Preview Mermaid) tự vẽ.
> Cần ảnh cho Word: dán từng khối vào <https://mermaid.live> → *Actions → PNG/SVG*.

Mục lục: [1. Use case tổng quát](#1-use-case-tổng-quát) · [2. Activity — đặt hàng](#2-activity--khách-đặt-hàng) ·
[3. Activity — xử lý đơn](#3-activity--admin-xử-lý-đơn) · [4. Sequence — đặt hàng (saga)](#4-sequence--đặt-hàng-saga-qua-sự-kiện) ·
[5. Sequence — đăng nhập & thu hồi phiên](#5-sequence--đăng-nhập--thu-hồi-phiên) · [6. ERD](#6-erd--cơ-sở-dữ-liệu) ·
[7. Trạng thái](#7-máy-trạng-thái) · [8. Triển khai](#8-sơ-đồ-triển-khai-deployment) ·
[9. Trước / sau khi tách](#9-kiến-trúc-trước-và-sau-khi-tách)

> **Sơ đồ nào dùng cho phần nào của báo cáo:** §1–§3 và §7 mô tả nghiệp vụ (không đổi khi tách microservice);
> §4–§6 là phần kiến trúc microservice (saga, JWT/JWKS, ranh giới dữ liệu); §8–§9 dùng cho chương triển khai và
> phần kết luận "tối ưu mở rộng".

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

## 4. Sequence — đặt hàng (saga qua sự kiện)

Từ microservice G3, đặt hàng **không còn nằm trong một giao dịch duy nhất**. Core tạo đơn và ghi sự kiện `OrderPlaced`
trong **cùng một giao dịch** (Transactional Outbox) rồi trả kết quả ngay cho khách; Inventory giữ hàng sau đó và báo lại.
Khách không phải chờ kho, và kho tắt thì đơn vẫn nhận được.

```mermaid
sequenceDiagram
    autonumber
    actor K as Khách
    participant MVC as Web MVC<br/>CheckoutController
    participant GW as API Gateway<br/>(YARP :5100)
    participant CO as Core :5110<br/>OrderService
    participant DBC as CSDL Core
    participant MQ as RabbitMQ
    participant IV as Inventory :5113
    participant CA as Catalog :5112

    K->>MVC: POST /Checkout/Place (form + CSRF token)
    MVC->>GW: POST /api/orders [Bearer JWT nếu đã đăng nhập]
    GW->>CO: chuyển tiếp (route catch-all)
    CO->>CO: UserId lấy từ token (bỏ qua giá trị client gửi)
    CO->>DBC: BEGIN TRANSACTION
    loop Mỗi dòng hàng
        CO->>DBC: Đọc BẢN SAO danh mục (CatalogProducts/Variants) + ConsignmentItems
        alt Hết hàng theo bản sao, biến thể sai, món 2nd đã bán
            CO-->>MVC: 400 { success:false, message }
            MVC-->>K: Hiện lỗi trên form
        end
    end
    CO->>DBC: Kiểm voucher, tăng UsedCount, cộng SoldCount trên bản sao
    CO->>DBC: INSERT Order + OrderItems (chụp lại tên/giá/SKU) + lịch sử Đã đặt hàng
    CO->>DBC: Ghi OrderPlaced + ProductSalesChanged vào OUTBOX (cùng giao dịch)
    CO->>DBC: COMMIT
    CO-->>MVC: 201 { success:true, data: OrderDto }
    MVC-->>K: 302 → /Checkout/Success?code=ICE… (không chờ kho)

    Note over DBC,MQ: Outbox gửi sự kiện sau khi giao dịch commit — đơn đã lưu thì sự kiện chắc chắn được gửi
    DBC->>MQ: OrderPlaced
    MQ->>IV: hàng đợi inventory-order-placed
    IV->>IV: Giữ hàng cho CẢ đơn hoặc không gì (RowVersion, ghi StockReservations)
    alt Đủ hàng
        IV-->>MQ: StockReserved + ProductStockChanged
        MQ->>CO: Core ghi lịch sử "Kho đã giữ hàng"
        MQ->>CA: Catalog + Core cập nhật tồn bản sao
    else Thiếu hàng
        IV-->>MQ: StockReservationFailed (kèm lý do)
        MQ->>CO: Core tự hủy đơn, ghi "Hết hàng — đơn tự hủy",<br/>hoàn voucher / lượt bán / món 2nd
    end
    MQ->>CA: ProductSalesChanged → Catalog cập nhật lượt bán
```

**Hủy đơn** đi ngược lại: Core phát `OrderCancelled` → Inventory trả đúng phần đã giữ (phiếu "Trả hàng") →
`ProductStockChanged` về Core và Catalog; Core phát thêm `ProductSalesChanged` với số âm.

---

## 5. Sequence — đăng nhập & thu hồi phiên

Từ microservice G2, **chỉ Identity service ký được token** (RSA RS256, khóa riêng nằm ngoài mã nguồn). Các service khác
không giữ khóa: chúng tải **khóa công khai** qua JWKS và chỉ kiểm chữ ký. Mỗi service giữ **bản sao tài khoản**
(`UserDirectory`) cập nhật bằng sự kiện, nên khóa tài khoản vẫn đẩy được phiên cũ ra ngoài mà không phải gọi chéo service.

```mermaid
sequenceDiagram
    autonumber
    actor U as Người dùng
    participant MVC as Web MVC
    participant GW as API Gateway
    participant ID as Identity :5111
    participant MQ as RabbitMQ
    participant CO as Core :5110
    actor AD as Admin

    U->>MVC: POST /Auth/Login
    MVC->>GW: POST /api/auth/login
    GW->>ID: chuyển tiếp (route identity)
    ID->>ID: CheckPasswordSignIn (khóa tạm khi sai nhiều lần)
    ID-->>MVC: JWT ký RS256 (sub, roles, sstamp), hạn 120'
    MVC-->>U: Cookie đăng nhập (hết hạn cùng JWT)

    Note over CO,ID: Lần đầu kiểm token, Core tải khóa CÔNG KHAI<br/>từ /.well-known/jwks.json rồi nhớ lại
    CO->>ID: GET /.well-known/jwks.json

    AD->>ID: Khóa tài khoản / đổi vai trò
    ID->>ID: UpdateSecurityStamp(user)
    ID-->>MQ: UserAccountChanged (stamp mới, trạng thái)
    MQ->>CO: Core cập nhật bản sao UserDirectory

    U->>MVC: Mở trang Tài khoản
    MVC->>GW: GET /api/orders/mine [Bearer JWT cũ]
    GW->>CO: chuyển tiếp
    CO->>CO: Kiểm chữ ký bằng khóa công khai → so sstamp với UserDirectory
    CO-->>MVC: 401 (stamp đã đổi)
    MVC->>MVC: ExpiredSessionFilter: đăng xuất cookie
    MVC-->>U: 302 → /Auth/Login?expired=1
```

Đánh đổi: việc đẩy phiên cũ ra ngoài chậm hơn monolith đúng bằng thời gian truyền sự kiện (thường dưới một giây), vì
Core đọc bản sao chứ không đọc thẳng bảng tài khoản của Identity.

---

## 6. ERD — cơ sở dữ liệu

### 6.1 Ranh giới dữ liệu sau khi tách (4 CSDL riêng)

Mỗi service **sở hữu riêng** CSDL của mình; service khác không đọc thẳng mà nhận **bản sao** qua sự kiện. Nhờ vậy mỗi
service đổi cấu trúc bảng mà không làm hỏng service khác — đây là điều kiện để nhân bản và triển khai độc lập.

```mermaid
flowchart TB
    subgraph ID["IchiE_Identity — Identity service"]
        I1["AspNetUsers, AspNetRoles,<br/>AspNetUserRoles…"]
    end
    subgraph CA["IchiE_Catalog — Catalog service"]
        C1["Products, ProductImages, ProductVariants,<br/>Categories, Brands, Series"]
        C2["UserDirectory (bản sao)"]
    end
    subgraph IV["IchiE_Inventory — Inventory service"]
        V1["StockProducts, StockVariants, StockMovements,<br/>Suppliers, StockReservations"]
        V2["UserDirectory (bản sao)"]
    end
    subgraph CO["IchiEShopDb — Core service"]
        O1["Orders, OrderItems, OrderStatusHistories,<br/>Coupons, Addresses, Wishlists, Reviews,<br/>BlogPosts, ConsignmentItems, Banners, StaticPages…"]
        O2["CatalogProducts / CatalogVariants /<br/>CatalogCategories (bản sao)"]
        O3["UserDirectory (bản sao)"]
    end

    I1 -- "UserAccountChanged" --> O3
    I1 -- "UserAccountChanged" --> C2
    I1 -- "UserAccountChanged" --> V2
    C1 -- "ProductCatalogChanged<br/>CategoryCatalogChanged" --> O2
    C1 -- "ProductCatalogChanged" --> V1
    V1 -- "ProductStockChanged" --> O2
    V1 -- "ProductStockChanged" --> C1
    O1 -- "ProductSalesChanged<br/>ProductRatingAdjusted" --> C1
```

Bảng nào là **bản gốc**, bảng nào là **bản sao chỉ-đọc**:

| Dữ liệu | Bản gốc ở | Bản sao ở | Cập nhật bằng |
|---|---|---|---|
| Tài khoản, vai trò, mật khẩu | Identity | Core, Catalog, Inventory (`UserDirectory`) | `UserAccountChanged` |
| Sản phẩm, danh mục, ảnh, biến thể | Catalog | Core (`CatalogProducts`…), Inventory (`StockProducts`…) | `ProductCatalogChanged`, `CategoryCatalogChanged` |
| Tồn kho | Inventory | Core, Catalog (cột `StockQuantity`) | `ProductStockChanged` (có số phiên bản) |
| Đơn hàng, đánh giá, lượt bán | Core | Catalog (`SoldCount`, `Rating`) | `ProductSalesChanged`, `ProductRatingAdjusted` |

### 6.2 ERD nghiệp vụ chi tiết

Sơ đồ dưới vẽ **toàn bộ quan hệ nghiệp vụ** như người dùng nhìn thấy, không phân biệt service. Lưu ý khi đọc: sau khi
tách, các quan hệ **đi xuyên qua ranh giới service** không còn khóa ngoại trong CSDL nữa — chỉ còn lưu Id và được nối
bằng sự kiện (xem bảng ở §6.1). Cụ thể: `Orders.UserId`, `Reviews.UserId`, `Wishlists.UserId`, `Addresses.UserId` trỏ
sang Identity; `OrderItems.ProductId`, `Reviews.ProductId`, `Wishlists.ProductId` trỏ sang Catalog; `Products.SupplierId`
trỏ sang Inventory. Kiểu dữ liệu rút gọn; cột audit (`CreatedAt/UpdatedAt`) chỉ ghi ở bảng cần cho nghiệp vụ.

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
`OrderItems.ConsignmentItemId`, `StockMovements.VariantId`, `ConsignmentItems.BaseProductSlug` (theo slug) — cộng thêm
mọi quan hệ đi xuyên service đã nêu ở đầu §6.2. Đơn hàng còn **chụp lại** tên / giá / SKU tại thời điểm mua
(`OrderItems`), nên sản phẩm sau này đổi giá hay bị xóa thì hóa đơn cũ vẫn đọc đúng — đây cũng là lý do các quan hệ đó
bỏ được khóa ngoại.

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

---

## 8. Sơ đồ triển khai (deployment)

### 8.1 Chạy bằng Docker Compose — bản demo trên một máy

`docker compose up -d` dựng toàn bộ cụm; `--scale catalog=3` thêm bản Catalog mà không phải sửa cấu hình gì.

```mermaid
flowchart TB
    B["Trình duyệt"]

    subgraph HOST["Máy chạy demo (Docker Desktop)"]
        subgraph NET["Mạng nội bộ của Compose — tên service = tên máy"]
            MVC["mvc<br/>:5200 → 8080"]
            GW["gateway (YARP)<br/>:5100 → 8080"]
            ID["identity"]
            CA1["catalog #1"]
            CA2["catalog #2"]
            CA3["catalog #3"]
            IV["inventory"]
            CO["core"]
            SQL[("sqlserver<br/>:14333 → 1433<br/>4 CSDL")]
            MQ(["rabbitmq<br/>:15672 trang quản lý"])
        end
    end

    B -->|"HTTP :5200"| MVC
    B -->|"ảnh /uploads :5100"| GW
    MVC -->|"ApiBaseUrl → gateway:8080"| GW
    GW --> ID
    GW -->|"RoundRobin,<br/>tìm bản qua DNS"| CA1
    GW --> CA2
    GW --> CA3
    GW --> IV
    GW --> CO
    ID --- SQL
    CA1 --- SQL
    IV --- SQL
    CO --- SQL
    ID -.-> MQ
    CA1 -.-> MQ
    IV -.-> MQ
    CO -.-> MQ
```

Chỉ **Gateway (5100)** và **Web MVC (5200)** mở ra ngoài; 4 service nằm trong mạng nội bộ nên mọi lời gọi từ ngoài bắt
buộc đi qua Gateway. Cổng 14333 (SQL Server) và 15672 (trang quản lý RabbitMQ) chỉ mở để quan sát khi demo.

### 8.2 Triển khai thật trên một máy chủ Windows + IIS

```mermaid
flowchart LR
    U["Khách"] -->|HTTPS| CF["Cloudflare<br/>(tùy chọn — R42)"]
    CF -->|HTTPS| S1["Site 1: ichie.vn<br/>Web MVC"]
    CF -->|"HTTPS (ảnh /uploads)"| S2["Site 2: api.ichie.vn<br/>API Gateway"]
    S1 -->|HTTP nội bộ| S2
    S2 --> S3["identity :5111"]
    S2 --> S4["catalog :5112"]
    S2 --> S5["inventory :5113"]
    S2 --> S6["core :5110"]
    S3 --> DB[("SQL Server<br/>IchiE_Identity · IchiE_Catalog<br/>IchiE_Inventory · IchiEShopDb")]
    S4 --> DB
    S5 --> DB
    S6 --> DB
    S3 -.-> MQ(["RabbitMQ"])
    S4 -.-> MQ
    S5 -.-> MQ
    S6 -.-> MQ
```

Các bước dựng site, biến môi trường, sao lưu: `trien-khai.md`.

---

## 9. Kiến trúc trước và sau khi tách

```mermaid
flowchart LR
    subgraph TRUOC["TRƯỚC (phân lớp, 1 tiến trình, 1 CSDL)"]
        direction TB
        T1["Web MVC :5200"] --> T2["Web API :5000<br/>21 controller"]
        T2 --> T3["Services (Order, Product,<br/>Inventory, Review…)"]
        T3 --> T4[("IchiEShopDb<br/>23 bảng")]
    end

    subgraph SAU["SAU (microservice, 6 tiến trình, 4 CSDL)"]
        direction TB
        S1["Web MVC :5200"] --> S2["API Gateway :5100"]
        S2 --> S3["Identity :5111"]
        S2 --> S4["Catalog :5112 (nhân bản)"]
        S2 --> S5["Inventory :5113"]
        S2 --> S6["Core :5110"]
        S3 --> D1[("IchiE_Identity")]
        S4 --> D2[("IchiE_Catalog")]
        S5 --> D3[("IchiE_Inventory")]
        S6 --> D4[("IchiEShopDb")]
        S3 -.-> MQ(["RabbitMQ<br/>sự kiện"])
        S4 -.-> MQ
        S5 -.-> MQ
        S6 -.-> MQ
    end
```

Bảng so sánh và các đánh đổi: `kien-truc-microservice.md` §9.
