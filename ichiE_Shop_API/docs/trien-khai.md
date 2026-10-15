# Hướng dẫn triển khai & sao lưu — ichiE Shop

> Sprint D4. Tài liệu cho người đưa hệ thống lên một máy chủ Windows (IIS + SQL Server) và vận hành sao lưu/khôi phục.
> Chạy trên máy dev thì xem `README.md` §6 — tài liệu này chỉ nói phần **khác** khi triển khai thật.

---

## 1. Mô hình triển khai

```
 Trình duyệt ──HTTPS──► ichiE Web MVC (site 1, vd https://ichie.vn)
     │                        │ HTTP nội bộ (ApiClient, server-to-server)
     │                        ▼
     └──HTTPS (ảnh /uploads)─► ichiE Web API (site 2, vd https://api.ichie.vn) ──► SQL Server
```

- **Hai ứng dụng độc lập**: Web MVC (giao diện khách + Admin) và Web API. MVC **không** chạm DB, mọi dữ liệu đi qua API.
- **Trình duyệt có gọi thẳng API ở một chỗ**: tải ảnh người dùng tải lên (`/uploads/...` — ảnh sản phẩm, banner,
  bài viết, ký gửi). Vì vậy API phải có **địa chỉ công khai** (`App:SelfUrl`), không thể chỉ để trong mạng nội bộ.
- Một máy chủ duy nhất. Muốn chạy nhiều máy (web farm) thì phải làm thêm, xem §8.

## 2. Chuẩn bị máy chủ

| Thành phần | Phiên bản | Ghi chú |
|---|---|---|
| Windows Server + IIS | 2019/2022 | Bật vai trò Web Server (IIS) |
| ASP.NET Core Hosting Bundle | **.NET 10** | Cài **sau** IIS, rồi chạy `iisreset` |
| SQL Server | 2019 / 2022 (Express được) | Collation mặc định; DB tự tạo khi API chạy lần đầu |
| sqlcmd | bất kỳ | Cho script sao lưu (`SQL Server Command Line Utilities`) |

## 3. Đóng gói (publish)

Trên máy build (cần .NET 10 SDK), từ thư mục `ichiE_Shop_API`:

```bash
dotnet test IchiEShop.slnx
dotnet publish src/IchiEShop.WebApi -c Release -o publish/api
dotnet publish src/IchiEShop.WebMvc -c Release -o publish/mvc
```

Chép `publish/api` → `D:\sites\ichie-api`, `publish/mvc` → `D:\sites\ichie-mvc` trên máy chủ.

> Không chép `appsettings.Development.json`, `mail-outbox/`, `logs/`, `wwwroot/uploads/` từ máy dev.

## 4. Cấu hình

Đặt bằng **biến môi trường** (dấu `:` đổi thành `__`), không sửa `appsettings.json` trong gói — vừa tránh lộ bí mật,
vừa không bị ghi đè khi cập nhật phiên bản.

### 4.1. Web API

| Khóa | Bắt buộc | Ví dụ | Ý nghĩa |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | ✅ | `Production` | Tắt Swagger, bật HSTS, ẩn chi tiết lỗi |
| `ConnectionStrings__IchiEShopDb` | ✅ | `Server=.;Database=IchiEShopDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True` | Chuỗi kết nối SQL |
| `Jwt__Key` | ✅ | chuỗi ngẫu nhiên ≥ 32 ký tự | Khóa ký JWT. Thiếu / ngắn / trùng khóa từng lộ → API **từ chối khởi động** (`JwtKey.Require`). Đổi khóa = mọi người phải đăng nhập lại |
| `App__SelfUrl` | ✅ | `https://api.ichie.vn` | Dựng URL tuyệt đối cho ảnh tải lên |
| `App__PublicUrl` | ✅ | `https://ichie.vn` | Dựng liên kết trong thư "quên mật khẩu" |
| `Cors__AllowedOrigins__0` | nên | `https://ichie.vn` | Nguồn được phép gọi API từ trình duyệt |
| `Jwt__ExpireMinutes` | không | `120` | Thời hạn phiên đăng nhập (cookie MVC hết hạn cùng lúc) |
| `Email__OutboxPath` | không | `D:\ichie-data\mail-outbox` | Xem giới hạn email ở §8 |

Tạo khóa JWT: `node -e "console.log(require('crypto').randomBytes(48).toString('hex'))"`
hoặc PowerShell `-join ((1..48) | % { '{0:x2}' -f (Get-Random -Max 256) })`.

### 4.2. Web MVC

| Khóa | Bắt buộc | Ví dụ |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | ✅ | `Production` |
| `ApiBaseUrl` | ✅ | `http://localhost:5100` (gọi nội bộ cùng máy) hoặc `https://api.ichie.vn` |

### 4.3. Đặt biến môi trường trong IIS

Cách gọn nhất: thêm vào `web.config` (do publish sinh ra) của từng site, trong thẻ `<aspNetCore>`:

```xml
<aspNetCore processPath="dotnet" arguments=".\IchiEShop.WebApi.dll" hostingModel="inprocess">
  <environmentVariables>
    <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" />
    <environmentVariable name="App__SelfUrl" value="https://api.ichie.vn" />
    <!-- ... -->
  </environmentVariables>
</aspNetCore>
```

Riêng `Jwt__Key` và chuỗi kết nối có mật khẩu: nên đặt ở **Application Pool** (không nằm trong file):

```bat
%windir%\system32\inetsrv\appcmd.exe set config -section:system.applicationHost/applicationPools /+"[name='ichie-api'].environmentVariables.[name='Jwt__Key',value='<khóa>']" /commit:apphost
```

## 5. Dựng site trong IIS

1. Tạo 2 Application Pool `ichie-api`, `ichie-mvc`: **.NET CLR version = No Managed Code**, Identity = ApplicationPoolIdentity,
   **Load User Profile = True** (để ASP.NET Core lưu khóa Data Protection bền vững — nếu không, mỗi lần pool khởi động lại
   cookie đăng nhập và giỏ hàng cũ đều mất hiệu lực).
2. Tạo 2 site trỏ vào `D:\sites\ichie-api`, `D:\sites\ichie-mvc`, gắn binding HTTPS + chứng chỉ.
3. **Quyền ghi thư mục** cho `IIS AppPool\ichie-api`: `wwwroot\uploads`, `logs`, thư mục `Email__OutboxPath`.
   ```bat
   icacls D:\sites\ichie-api\wwwroot\uploads /grant "IIS AppPool\ichie-api":(OI)(CI)M
   icacls D:\sites\ichie-api\logs /grant "IIS AppPool\ichie-api":(OI)(CI)M
   ```
4. **Quyền SQL** cho tài khoản pool API (nếu dùng Windows auth):
   ```sql
   CREATE LOGIN [IIS APPPOOL\ichie-api] FROM WINDOWS;
   -- Lần chạy đầu API tự tạo DB + chạy migration nên cần quyền tạo DB:
   ALTER SERVER ROLE dbcreator ADD MEMBER [IIS APPPOOL\ichie-api];
   -- Sau khi DB đã có: thu hẹp lại
   USE IchiEShopDb; CREATE USER [IIS APPPOOL\ichie-api] FOR LOGIN [IIS APPPOOL\ichie-api];
   ALTER ROLE db_owner ADD MEMBER [IIS APPPOOL\ichie-api];   -- migration ở các bản sau cần quyền DDL
   ALTER SERVER ROLE dbcreator DROP MEMBER [IIS APPPOOL\ichie-api];
   ```
5. Khởi động site API trước, mở `https://api.ichie.vn/api/products?pageSize=1` → phải trả JSON. Rồi mở site MVC.

## 6. Lần chạy đầu & việc phải làm ngay

Khi API khởi động lần đầu, `DbInitializer` tự: áp mọi migration → tạo vai trò → tạo tài khoản mẫu → nạp danh mục mẫu
(`seed-catalog.sql`, chỉ khi bảng sản phẩm còn trống).

**Ngay sau đó:**

1. Đăng nhập `admin` / `Admin@123` → **Hồ sơ admin → đổi mật khẩu**.
   Đừng xóa tài khoản `admin`: tài khoản mẫu bị xóa sẽ được **tạo lại với mật khẩu mặc định** ở lần khởi động sau.
2. Tài khoản demo `khach`: **Admin → Tài khoản → Sửa → Trạng thái: Đã khóa** (không xóa, cùng lý do trên).
3. Xóa/sửa dữ liệu mẫu không dùng (sản phẩm, coupon `GUNDAM15`…, banner, bài viết) qua trang Admin.
4. Chạy sao lưu đầu tiên (§7) và đặt lịch.

## 7. Sao lưu & khôi phục

Hai script PowerShell ở `ichiE_Shop_API/scripts/` (lưu UTF-8 có BOM để chạy được trên Windows PowerShell 5.1):

| Script | Làm gì |
|---|---|
| `backup-db.ps1` | `BACKUP DATABASE … WITH CHECKSUM` → `RESTORE VERIFYONLY` (chắc chắn đọc lại được) → nén `wwwroot/uploads` thành `.zip` → giữ `-Keep` bản mới nhất |
| `restore-db.ps1` | Kiểm bản sao lưu → khôi phục (sang tên mới, hoặc đè khi có `-Force`) → giải nén ảnh nếu truyền `-UploadsZip` |

**Phải sao lưu cả ảnh**: ảnh người dùng tải lên nằm trên đĩa của API, không nằm trong DB. Khôi phục DB mà thiếu ảnh
thì sản phẩm/bài viết sẽ trỏ tới ảnh không tồn tại.

### 7.1. Sao lưu

```powershell
cd D:\sites\scripts
.\backup-db.ps1 -Database IchiEShopDb -UploadsDir D:\sites\ichie-api\wwwroot\uploads -UploadsOutDir D:\ichie-backup -Keep 14
```

- File `.bak` do **dịch vụ SQL Server** ghi → mặc định vào thư mục Backup của instance. Muốn ghi chỗ khác (nên là ổ khác /
  ổ mạng): `-OutDir D:\ichie-backup` và cấp quyền ghi cho tài khoản dịch vụ SQL (`NT SERVICE\MSSQLSERVER`).
- Thư mục Backup mặc định thường chỉ quản trị viên mới đọc/xóa được → chạy script bằng tài khoản thường thì phần
  xoay vòng `.bak` chỉ cảnh báo, không xóa. Chạy bằng tài khoản quản trị (hoặc dùng `-OutDir`) để xoay vòng chạy đủ.
- Tìm bản sao lưu gần nhất mà không cần quyền đọc thư mục:
  ```sql
  SELECT TOP 5 b.backup_finish_date, m.physical_device_name
  FROM msdb.dbo.backupset b JOIN msdb.dbo.backupmediafamily m ON m.media_set_id = b.media_set_id
  WHERE b.database_name = 'IchiEShopDb' ORDER BY b.backup_finish_date DESC;
  ```

**Đặt lịch hằng đêm (2:00)** bằng Task Scheduler, chạy với tài khoản quản trị:

```bat
schtasks /Create /TN "ichiE backup" /SC DAILY /ST 02:00 /RU SYSTEM /TR "powershell -NoProfile -ExecutionPolicy Bypass -File D:\sites\scripts\backup-db.ps1 -Database IchiEShopDb -UploadsDir D:\sites\ichie-api\wwwroot\uploads -UploadsOutDir D:\ichie-backup -Keep 14"
```

Mất tối đa 1 ngày dữ liệu nếu máy hỏng (sao lưu đầy đủ mỗi ngày). Muốn ít hơn: chuyển DB sang `FULL` recovery và
thêm sao lưu log định kỳ — chưa làm trong phạm vi đồ án.

### 7.2. Khôi phục

**Kiểm tra một bản sao lưu** (không đụng DB thật — nên làm định kỳ):

```powershell
.\restore-db.ps1 -BackupFile "D:\ichie-backup\IchiEShopDb-20261015-020000.bak" -Database IchiEShopDb_KiemTra
```

**Khôi phục thật** sau sự cố:

1. Dừng site API (IIS Manager → Stop, hoặc đặt file `app_offline.htm` vào thư mục site).
2. ```powershell
   .\restore-db.ps1 -BackupFile "D:\ichie-backup\IchiEShopDb-….bak" -Database IchiEShopDb -Force `
                    -UploadsZip "D:\ichie-backup\uploads-….zip" -UploadsDir D:\sites\ichie-api\wwwroot\uploads
   ```
   `-Force` ngắt mọi kết nối đang mở (`SINGLE_USER WITH ROLLBACK IMMEDIATE`) rồi khôi phục đè.
3. Bật lại site API. Nếu bản sao lưu cũ hơn phiên bản code đang chạy, migration còn thiếu tự áp dụng khi API khởi động.
4. Người dùng đăng nhập sau thời điểm sao lưu có thể phải đăng nhập lại (dấu bảo mật trong DB đã quay về cũ).

Script đã được chạy thử trên máy dev (15/10/2026): sao lưu `IchiEShopDb_Code` → khôi phục sang tên mới → số sản phẩm/đơn/
tài khoản khớp bản gốc; file vật lý được đổi tên, không giẫm lên DB gốc; chạy lại không `-Force` bị chặn; file ảnh xóa đi
được khôi phục từ `.zip`.

## 8. Giới hạn đã biết khi triển khai

| Vấn đề | Ảnh hưởng | Hướng làm nếu cần |
|---|---|---|
| Email "quên mật khẩu" chỉ ghi file HTML vào `mail-outbox` | Khách không nhận thư thật | Viết bản cài đặt `IMailSender` gửi SMTP (Gmail/SendGrid…) thay `FileMailSender` |
| Giỏ hàng nằm trong Session bộ nhớ của MVC | Khởi động lại pool MVC → giỏ đang có của khách mất | Lưu giỏ vào DB theo tài khoản, hoặc `AddDistributedSqlServerCache` |
| Ảnh tải lên lưu trên đĩa API | Không chạy được nhiều máy API | Đổi `IFileStorage` sang Azure Blob/S3 |
| Khóa Data Protection theo profile pool | Nhiều máy MVC không dùng chung cookie | `AddDataProtection().PersistKeysTo…` vào thư mục/Redis dùng chung |
| Thanh toán MoMo/VNPay chỉ ghi nhận tay | Admin xác nhận "đã thanh toán" ở chi tiết đơn | Tích hợp cổng thanh toán (IPN) |
| Giới hạn tần suất (rate limit) đặt ở MVC — gọi thẳng `/api/...` công khai không bị giới hạn | Có thể bị spam form ký gửi/gửi bài/liên hệ bằng cách gọi thẳng API | Chỉ mở công khai `https://api.ichie.vn/uploads/*` (ảnh); chặn `/api/*` từ Internet bằng IIS IP and Domain Restrictions / URL Rewrite, chỉ cho máy MVC gọi (`ApiBaseUrl` dùng địa chỉ nội bộ) |

## 9. Cập nhật phiên bản mới

1. Chạy `backup-db.ps1` (bắt buộc trước mỗi lần cập nhật).
2. Đặt `app_offline.htm` vào cả hai thư mục site (IIS tự dừng ứng dụng, khách thấy trang bảo trì).
3. Chép đè nội dung publish mới — **giữ nguyên** `wwwroot\uploads`, `logs`, `web.config` (nếu đã chỉnh biến môi trường).
4. Xóa `app_offline.htm` của API trước → API khởi động, tự áp migration mới → kiểm `api/products?pageSize=1`.
5. Xóa `app_offline.htm` của MVC.
6. Nếu bản cập nhật có thay đổi đăng nhập/bảo mật (vd Sprint C3 thêm dấu bảo mật vào token): mọi người phải đăng nhập lại một lần — bình thường.

## 10. Danh sách kiểm sau triển khai

- [ ] `https://api.ichie.vn/swagger` trả **404** (Production tắt Swagger).
- [ ] Trang chủ, danh sách, chi tiết sản phẩm hiện đủ ảnh (ảnh seed + ảnh tải lên).
- [ ] Đăng nhập admin bằng **mật khẩu mới**; `admin/Admin@123` không còn vào được.
- [ ] Tài khoản `khach` đã khóa.
- [ ] Đặt thử 1 đơn → Admin thấy đơn, đổi trạng thái được → hủy đơn thử → tồn kho trả lại.
- [ ] Tải 1 ảnh sản phẩm ở Admin → hiện đúng ở trang khách → xóa ảnh thử.
- [ ] `logs\ichie-YYYYMMDD.log` có ghi; không có lỗi `Fatal`.
- [ ] Chạy tay `backup-db.ps1` một lần, thấy `.bak` + `.zip`; tác vụ lịch đã tạo.
