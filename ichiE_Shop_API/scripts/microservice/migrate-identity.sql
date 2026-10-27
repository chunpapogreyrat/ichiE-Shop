/*
  Microservice G2 — chép tài khoản từ CSDL cũ (Core) sang CSDL của Identity service. Chạy MỘT LẦN khi nâng cấp hệ
  thống đang có dữ liệu thật; cài mới từ đầu thì không cần (Identity tự tạo vai trò + tài khoản mẫu).

  Thứ tự:
    1. Tạo bảng cho CSDL Identity (chưa chạy Identity lần nào thì càng tốt):
         dotnet ef database update --project src/Services/Identity/IchiEShop.Identity.Infrastructure \
                                   --startup-project src/Services/Identity/IchiEShop.Identity.Api
    2. Chạy script này (hai CSDL nằm cùng một SQL Server):
         sqlcmd -S . -I -b -v SourceDb=IchiEShopDb_Code TargetDb=IchiE_Identity -i scripts/microservice/migrate-identity.sql
    3. Khởi động Identity service. Tài khoản đã có (admin, khach…) thì không tạo lại.

  Giữ nguyên Id, mật khẩu (PasswordHash), dấu bảo mật, trạng thái khóa → người dùng đăng nhập bằng mật khẩu cũ.
  Chạy lại được nhiều lần: tài khoản đã có ở Identity được cập nhật theo bản ở CSDL cũ (vd Identity lỡ chạy trước và tự
  tạo admin mặc định với mật khẩu mẫu → bị thay bằng tài khoản thật).
  Cuối script in số dòng hai bên để đối chiếu.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- Vai trò (Id cố định role-admin, role-staff… ở cả hai bên)
INSERT INTO [$(TargetDb)].dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
SELECT r.Id, r.Name, r.NormalizedName, r.ConcurrencyStamp
FROM [$(SourceDb)].dbo.AspNetRoles r
WHERE NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.AspNetRoles t WHERE t.Id = r.Id OR t.NormalizedName = r.NormalizedName);

-- Tài khoản đã có ở Identity (cùng Id hoặc cùng tên đăng nhập) → cập nhật theo CSDL cũ
UPDATE t SET
    t.UserName = s.UserName, t.NormalizedUserName = s.NormalizedUserName, t.Email = s.Email, t.NormalizedEmail = s.NormalizedEmail,
    t.EmailConfirmed = s.EmailConfirmed, t.PasswordHash = s.PasswordHash, t.SecurityStamp = s.SecurityStamp,
    t.ConcurrencyStamp = s.ConcurrencyStamp, t.PhoneNumber = s.PhoneNumber, t.PhoneNumberConfirmed = s.PhoneNumberConfirmed,
    t.TwoFactorEnabled = s.TwoFactorEnabled, t.LockoutEnd = s.LockoutEnd, t.LockoutEnabled = s.LockoutEnabled,
    t.AccessFailedCount = s.AccessFailedCount, t.FullName = s.FullName, t.Avatar = s.Avatar, t.Gender = s.Gender,
    t.DateOfBirth = s.DateOfBirth, t.Status = s.Status, t.CreatedAt = s.CreatedAt, t.UpdatedAt = s.UpdatedAt,
    t.SecurityStampChangedAt = SYSUTCDATETIME()
FROM [$(TargetDb)].dbo.AspNetUsers t
JOIN [$(SourceDb)].dbo.AspNetUsers s ON s.Id = t.Id;

INSERT INTO [$(TargetDb)].dbo.AspNetUsers
    (Id, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp,
     PhoneNumber, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnd, LockoutEnabled, AccessFailedCount,
     FullName, Avatar, Gender, DateOfBirth, Status, CreatedAt, UpdatedAt, SecurityStampChangedAt)
SELECT s.Id, s.UserName, s.NormalizedUserName, s.Email, s.NormalizedEmail, s.EmailConfirmed, s.PasswordHash, s.SecurityStamp,
       s.ConcurrencyStamp, s.PhoneNumber, s.PhoneNumberConfirmed, s.TwoFactorEnabled, s.LockoutEnd, s.LockoutEnabled,
       s.AccessFailedCount, s.FullName, s.Avatar, s.Gender, s.DateOfBirth, s.Status, s.CreatedAt, s.UpdatedAt, SYSUTCDATETIME()
FROM [$(SourceDb)].dbo.AspNetUsers s
WHERE NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.AspNetUsers t WHERE t.Id = s.Id OR t.NormalizedUserName = s.NormalizedUserName);

-- Vai trò của từng tài khoản: lấy đúng theo CSDL cũ
DELETE ur FROM [$(TargetDb)].dbo.AspNetUserRoles ur
WHERE ur.UserId IN (SELECT Id FROM [$(SourceDb)].dbo.AspNetUsers);
INSERT INTO [$(TargetDb)].dbo.AspNetUserRoles (UserId, RoleId)
SELECT ur.UserId, ur.RoleId FROM [$(SourceDb)].dbo.AspNetUserRoles ur
WHERE EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.AspNetUsers t WHERE t.Id = ur.UserId);

-- Bảng phụ (hiện chưa dùng, chép cho đủ)
INSERT INTO [$(TargetDb)].dbo.AspNetUserClaims (UserId, ClaimType, ClaimValue)
SELECT c.UserId, c.ClaimType, c.ClaimValue FROM [$(SourceDb)].dbo.AspNetUserClaims c
WHERE EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.AspNetUsers t WHERE t.Id = c.UserId)
  AND NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.AspNetUserClaims x
                  WHERE x.UserId = c.UserId AND x.ClaimType = c.ClaimType AND x.ClaimValue = c.ClaimValue);
INSERT INTO [$(TargetDb)].dbo.AspNetUserLogins (LoginProvider, ProviderKey, ProviderDisplayName, UserId)
SELECT l.LoginProvider, l.ProviderKey, l.ProviderDisplayName, l.UserId FROM [$(SourceDb)].dbo.AspNetUserLogins l
WHERE NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.AspNetUserLogins x WHERE x.LoginProvider = l.LoginProvider AND x.ProviderKey = l.ProviderKey);

COMMIT TRANSACTION;

-- Đối chiếu
SELECT N'AspNetUsers' AS Bang,
       (SELECT COUNT(*) FROM [$(SourceDb)].dbo.AspNetUsers) AS CsdlCu,
       (SELECT COUNT(*) FROM [$(TargetDb)].dbo.AspNetUsers) AS [Identity]
UNION ALL
SELECT N'AspNetUserRoles', (SELECT COUNT(*) FROM [$(SourceDb)].dbo.AspNetUserRoles), (SELECT COUNT(*) FROM [$(TargetDb)].dbo.AspNetUserRoles)
UNION ALL
SELECT N'Tài khoản lệch mật khẩu/trạng thái',
       0,
       (SELECT COUNT(*) FROM [$(SourceDb)].dbo.AspNetUsers s JOIN [$(TargetDb)].dbo.AspNetUsers t ON t.Id = s.Id
        WHERE ISNULL(t.PasswordHash, '') <> ISNULL(s.PasswordHash, '') OR t.Status <> s.Status);
