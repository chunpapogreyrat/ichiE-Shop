/*
  Microservice G4 — chép danh mục (danh mục, thương hiệu, series, sản phẩm, ảnh, biến thể) từ CSDL cũ (Core) sang CSDL của
  Catalog service. Chạy MỘT LẦN khi nâng cấp hệ thống đang có dữ liệu thật; cài mới từ đầu thì không cần (Catalog tự nạp
  danh mục mẫu cùng Id với Core rồi phát sự kiện cho Core / Inventory).

  Thứ tự:
    1. Core chạy migration MicroserviceG4_CatalogReplica (tự đổ bảng bản sao CatalogProducts / CatalogVariants /
       CatalogCategories từ các bảng cũ — các bảng cũ được GIỮ LẠI để làm nguồn cho script này).
    2. Tạo bảng cho CSDL Catalog:
         dotnet ef database update --project src/Services/Catalog/IchiEShop.Catalog.Infrastructure \
                                   --startup-project src/Services/Catalog/IchiEShop.Catalog.Api
    3. Chạy script này TRƯỚC khi khởi động Catalog lần đầu (Catalog thấy CSDL trống sẽ tự nạp dữ liệu mẫu):
         sqlcmd -S . -I -b -v SourceDb=IchiEShopDb_Code TargetDb=IchiE_Catalog -i scripts/microservice/migrate-catalog.sql
    4. Chép ảnh đã tải lên: src/IchiEShop.WebApi/wwwroot/uploads/products/  →  src/Services/Catalog/IchiEShop.Catalog.Api/wwwroot/uploads/products/
       (URL ảnh trong CSDL vẫn là http://localhost:5100/uploads/products/... — Gateway chuyển đường dẫn đó sang Catalog).
    5. Khởi động Catalog service.

  Giữ nguyên mọi Id (đơn hàng, đánh giá, yêu thích ở Core và tồn ở Inventory đều tham chiếu theo Id). Chạy lại được: chỉ thêm
  dòng chưa có, không ghi đè dữ liệu đã sửa bên Catalog. Cuối script in bảng đối chiếu số dòng hai bên.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- Danh mục (cha trước con nhờ sắp theo ParentId: NULL đứng trước)
SET IDENTITY_INSERT [$(TargetDb)].dbo.Categories ON;
INSERT INTO [$(TargetDb)].dbo.Categories (Id, Title, Slug, Code, ParentId, Icon, Description, Position, IsActive)
SELECT c.Id, c.Title, c.Slug, c.Code, c.ParentId, c.Icon, c.Description, c.Position, c.IsActive
FROM [$(SourceDb)].dbo.Categories c
WHERE NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.Categories t WHERE t.Id = c.Id)
ORDER BY CASE WHEN c.ParentId IS NULL THEN 0 ELSE 1 END, c.Id;
SET IDENTITY_INSERT [$(TargetDb)].dbo.Categories OFF;

SET IDENTITY_INSERT [$(TargetDb)].dbo.Brands ON;
INSERT INTO [$(TargetDb)].dbo.Brands (Id, Name, Slug, Logo, Position, IsActive)
SELECT b.Id, b.Name, b.Slug, b.Logo, b.Position, b.IsActive
FROM [$(SourceDb)].dbo.Brands b
WHERE NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.Brands t WHERE t.Id = b.Id);
SET IDENTITY_INSERT [$(TargetDb)].dbo.Brands OFF;

SET IDENTITY_INSERT [$(TargetDb)].dbo.Series ON;
INSERT INTO [$(TargetDb)].dbo.Series (Id, Name, Slug, Icon, IsActive)
SELECT s.Id, s.Name, s.Slug, s.Icon, s.IsActive
FROM [$(SourceDb)].dbo.Series s
WHERE NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.Series t WHERE t.Id = s.Id);
SET IDENTITY_INSERT [$(TargetDb)].dbo.Series OFF;

-- Sản phẩm (kể cả đã xóa mềm). Tồn + StockVersion là bản sao từ Inventory — chép nguyên để khớp ngay.
SET IDENTITY_INSERT [$(TargetDb)].dbo.Products ON;
INSERT INTO [$(TargetDb)].dbo.Products (Id, CategoryId, BrandId, SeriesId, SupplierId, Name, Slug, SKU, ShortDescription,
    Description, Grade, Scale, Material, Price, SalePrice, OldPrice, DiscountPercent, StockQuantity, StockVersion, ProductStatus,
    IsFeatured, IsPreOrder, Rating, ReviewCount, ViewCount, SoldCount, CreatedAt, UpdatedAt, CreatedBy, UpdatedBy, IsDeleted)
SELECT p.Id, p.CategoryId, p.BrandId, p.SeriesId, p.SupplierId, p.Name, p.Slug, p.SKU, p.ShortDescription,
    p.Description, p.Grade, p.Scale, p.Material, p.Price, p.SalePrice, p.OldPrice, p.DiscountPercent, p.StockQuantity, p.StockVersion, p.ProductStatus,
    p.IsFeatured, p.IsPreOrder, p.Rating, p.ReviewCount, p.ViewCount, p.SoldCount, p.CreatedAt, p.UpdatedAt, p.CreatedBy, p.UpdatedBy, p.IsDeleted
FROM [$(SourceDb)].dbo.Products p
WHERE NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.Products t WHERE t.Id = p.Id);
SET IDENTITY_INSERT [$(TargetDb)].dbo.Products OFF;

SET IDENTITY_INSERT [$(TargetDb)].dbo.ProductImages ON;
INSERT INTO [$(TargetDb)].dbo.ProductImages (Id, ProductId, ImageUrl, IsPrimary, Position)
SELECT i.Id, i.ProductId, i.ImageUrl, i.IsPrimary, i.Position
FROM [$(SourceDb)].dbo.ProductImages i
WHERE NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.ProductImages t WHERE t.Id = i.Id);
SET IDENTITY_INSERT [$(TargetDb)].dbo.ProductImages OFF;

SET IDENTITY_INSERT [$(TargetDb)].dbo.ProductVariants ON;
INSERT INTO [$(TargetDb)].dbo.ProductVariants (Id, ProductId, Edition, Color, SKU, Price, SalePrice, StockQuantity, ImageUrl, IsActive, Position)
SELECT v.Id, v.ProductId, v.Edition, v.Color, v.SKU, v.Price, v.SalePrice, v.StockQuantity, v.ImageUrl, v.IsActive, v.Position
FROM [$(SourceDb)].dbo.ProductVariants v
WHERE NOT EXISTS (SELECT 1 FROM [$(TargetDb)].dbo.ProductVariants t WHERE t.Id = v.Id);
SET IDENTITY_INSERT [$(TargetDb)].dbo.ProductVariants OFF;

COMMIT TRANSACTION;

-- Đối chiếu số dòng: CSDL cũ ↔ Catalog ↔ bản sao ở Core (bản sao chỉ giữ sản phẩm / biến thể / danh mục)
SELECT N'Danh mục' AS Muc, (SELECT COUNT(*) FROM [$(SourceDb)].dbo.Categories) AS CsdlCu,
       (SELECT COUNT(*) FROM [$(TargetDb)].dbo.Categories) AS Catalog, (SELECT COUNT(*) FROM [$(SourceDb)].dbo.CatalogCategories) AS BanSaoCore
UNION ALL SELECT N'Thương hiệu', (SELECT COUNT(*) FROM [$(SourceDb)].dbo.Brands), (SELECT COUNT(*) FROM [$(TargetDb)].dbo.Brands), NULL
UNION ALL SELECT N'Series', (SELECT COUNT(*) FROM [$(SourceDb)].dbo.Series), (SELECT COUNT(*) FROM [$(TargetDb)].dbo.Series), NULL
UNION ALL SELECT N'Sản phẩm', (SELECT COUNT(*) FROM [$(SourceDb)].dbo.Products), (SELECT COUNT(*) FROM [$(TargetDb)].dbo.Products),
       (SELECT COUNT(*) FROM [$(SourceDb)].dbo.CatalogProducts)
UNION ALL SELECT N'Ảnh sản phẩm', (SELECT COUNT(*) FROM [$(SourceDb)].dbo.ProductImages), (SELECT COUNT(*) FROM [$(TargetDb)].dbo.ProductImages), NULL
UNION ALL SELECT N'Biến thể', (SELECT COUNT(*) FROM [$(SourceDb)].dbo.ProductVariants), (SELECT COUNT(*) FROM [$(TargetDb)].dbo.ProductVariants),
       (SELECT COUNT(*) FROM [$(SourceDb)].dbo.CatalogVariants);
