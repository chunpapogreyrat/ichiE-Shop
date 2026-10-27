/*
  Microservice G3 — chép tồn kho, nhà cung cấp, lịch sử kho từ CSDL cũ (Core) sang CSDL của Inventory service. Chạy MỘT LẦN
  khi nâng cấp hệ thống đang có dữ liệu thật; cài mới từ đầu thì không cần (Core tự phát danh mục + tồn ban đầu cho
  Inventory khi nạp dữ liệu mẫu; Inventory tự nạp 4 nhà cung cấp mẫu).

  Thứ tự:
    1. Tạo bảng cho CSDL Inventory:
         dotnet ef database update --project src/Services/Inventory/IchiEShop.Inventory.Infrastructure \
                                   --startup-project src/Services/Inventory/IchiEShop.Inventory.Api
    2. Chạy script này (hai CSDL nằm cùng một SQL Server; Core đã chạy migration MicroserviceG3_StockReplica):
         sqlcmd -S . -I -b -v SourceDb=IchiEShopDb_Code TargetDb=IchiE_Inventory -i scripts/microservice/migrate-inventory.sql
    3. Khởi động Inventory service.

  Giữ nguyên Id sản phẩm / biến thể / nhà cung cấp. Tồn lấy từ Products.StockQuantity (sản phẩm không biến thể) và
  ProductVariants.StockQuantity. Chạy lại được: dòng đã có thì cập nhật tên/SKU/nhà cung cấp, KHÔNG đổi tồn đã có ở kho.
  Cuối script in bảng đối chiếu tồn hai bên.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- Nhà cung cấp (giữ Id)
SET IDENTITY_INSERT [$(TargetDb)].dbo.Suppliers ON;
INSERT INTO [$(TargetDb)].dbo.Suppliers (Id, Name, ContactGroup, Address, Email, Phone, Country, ContractExpiry, Status)
SELECT s.Id, s.Name, s.ContactGroup, s.Address, s.Email, s.Phone, s.Country, s.ContractExpiry, s.Status
FROM [$(SourceDb)].dbo.Suppliers s
WHERE NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.Suppliers t WHERE t.Id = s.Id);
SET IDENTITY_INSERT [$(TargetDb)].dbo.Suppliers OFF;
UPDATE t SET t.Name = s.Name, t.ContactGroup = s.ContactGroup, t.Address = s.Address, t.Email = s.Email, t.Phone = s.Phone,
             t.Country = s.Country, t.ContractExpiry = s.ContractExpiry, t.Status = s.Status
FROM [$(TargetDb)].dbo.Suppliers t JOIN [$(SourceDb)].dbo.Suppliers s ON s.Id = t.Id;

-- Sản phẩm (kể cả đã xóa mềm — đơn cũ / lịch sử vẫn cần tên). Sản phẩm có biến thể: tồn nằm ở biến thể.
INSERT INTO [$(TargetDb)].dbo.StockProducts (ProductId, Name, Sku, SupplierId, IsDeleted, Quantity, Version)
SELECT p.Id, p.Name, p.SKU, p.SupplierId, p.IsDeleted,
       CASE WHEN EXISTS (SELECT 1 FROM [$(SourceDb)].dbo.ProductVariants v WHERE v.ProductId = p.Id) THEN 0 ELSE p.StockQuantity END,
       0
FROM [$(SourceDb)].dbo.Products p
WHERE NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.StockProducts t WHERE t.ProductId = p.Id);
UPDATE t SET t.Name = p.Name, t.Sku = p.SKU, t.SupplierId = p.SupplierId, t.IsDeleted = p.IsDeleted
FROM [$(TargetDb)].dbo.StockProducts t JOIN [$(SourceDb)].dbo.Products p ON p.Id = t.ProductId;

-- Biến thể: nhãn giống VariantPricing.Label ("Phiên bản · Màu")
INSERT INTO [$(TargetDb)].dbo.StockVariants (VariantId, ProductId, Label, Sku, IsActive, Quantity)
SELECT v.Id, v.ProductId,
       CASE WHEN NULLIF(LTRIM(RTRIM(v.Edition)), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM(v.Color)), N'') IS NOT NULL
            THEN LTRIM(RTRIM(v.Edition)) + N' · ' + LTRIM(RTRIM(v.Color))
            ELSE COALESCE(NULLIF(LTRIM(RTRIM(v.Edition)), N''), NULLIF(LTRIM(RTRIM(v.Color)), N''), N'Biến thể #' + CAST(v.Id AS nvarchar(20))) END,
       v.SKU, v.IsActive, v.StockQuantity
FROM [$(SourceDb)].dbo.ProductVariants v
WHERE NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.StockVariants t WHERE t.VariantId = v.Id);

-- Lịch sử kho (phiếu nhập / điều chỉnh) — chỉ chép khi bên Inventory chưa có lịch sử nào của sản phẩm đó
INSERT INTO [$(TargetDb)].dbo.StockMovements (ProductId, VariantId, Type, Quantity, StockBefore, StockAfter, SupplierId, UnitCost, Note, CreatedBy, CreatedAt)
SELECT m.ProductId, m.VariantId, m.Type, m.Quantity, m.StockBefore, m.StockAfter, m.SupplierId, m.UnitCost, m.Note, m.CreatedBy, m.CreatedAt
FROM [$(SourceDb)].dbo.StockMovements m
WHERE NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.StockMovements t WHERE t.ProductId = m.ProductId);

COMMIT TRANSACTION;

-- Đối chiếu: số dòng + tổng tồn (Core giữ bản sao tồn nên hai bên phải bằng nhau ngay sau khi chép)
SELECT N'Nhà cung cấp' AS Muc, (SELECT COUNT(*) FROM [$(SourceDb)].dbo.Suppliers) AS CsdlCu, (SELECT COUNT(*) FROM [$(TargetDb)].dbo.Suppliers) AS Inventory
UNION ALL SELECT N'Sản phẩm', (SELECT COUNT(*) FROM [$(SourceDb)].dbo.Products), (SELECT COUNT(*) FROM [$(TargetDb)].dbo.StockProducts)
UNION ALL SELECT N'Biến thể', (SELECT COUNT(*) FROM [$(SourceDb)].dbo.ProductVariants), (SELECT COUNT(*) FROM [$(TargetDb)].dbo.StockVariants)
UNION ALL SELECT N'Phiếu kho', (SELECT COUNT(*) FROM [$(SourceDb)].dbo.StockMovements), (SELECT COUNT(*) FROM [$(TargetDb)].dbo.StockMovements)
UNION ALL SELECT N'Tổng tồn (sp không biến thể)',
       (SELECT ISNULL(SUM(p.StockQuantity), 0) FROM [$(SourceDb)].dbo.Products p WHERE NOT EXISTS (SELECT 1 FROM [$(SourceDb)].dbo.ProductVariants v WHERE v.ProductId = p.Id)),
       (SELECT ISNULL(SUM(t.Quantity), 0) FROM [$(TargetDb)].dbo.StockProducts t WHERE NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.StockVariants v WHERE v.ProductId = t.ProductId))
UNION ALL SELECT N'Tổng tồn biến thể',
       (SELECT ISNULL(SUM(StockQuantity), 0) FROM [$(SourceDb)].dbo.ProductVariants),
       (SELECT ISNULL(SUM(Quantity), 0) FROM [$(TargetDb)].dbo.StockVariants);
