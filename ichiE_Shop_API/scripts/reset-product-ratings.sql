/*
  Tính lại điểm sao và số lượt đánh giá của sản phẩm từ các đánh giá THẬT (bảng Reviews của Core).
  Dùng cho hệ thống đã cài trước 12/12/2026: dữ liệu mẫu cũ ghi sẵn điểm (vd 4,5 sao, 74 lượt) dù chưa ai đánh giá.
  Chạy lại bao nhiêu lần cũng được. Cần hai CSDL trên cùng một SQL Server:
    sqlcmd -S <server> -U sa -I -b -i scripts/reset-product-ratings.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
BEGIN TRANSACTION;

SELECT ProductId, CAST(AVG(CAST(Rating AS decimal(9,4))) AS decimal(3,2)) AS Rating, COUNT(*) AS ReviewCount
INTO #r FROM IchiEShopDb.dbo.Reviews WHERE Status = 'Approved' GROUP BY ProductId;

UPDATE p SET Rating = ISNULL(r.Rating, 0), ReviewCount = ISNULL(r.ReviewCount, 0)
FROM IchiE_Catalog.dbo.Products p LEFT JOIN #r r ON r.ProductId = p.Id;

UPDATE p SET Rating = ISNULL(r.Rating, 0), ReviewCount = ISNULL(r.ReviewCount, 0)
FROM IchiEShopDb.dbo.CatalogProducts p LEFT JOIN #r r ON r.ProductId = p.Id;

COMMIT;
SELECT (SELECT COUNT(*) FROM #r) AS SanPhamCoDanhGia,
       (SELECT COUNT(*) FROM IchiE_Catalog.dbo.Products WHERE ReviewCount > 0) AS Catalog_CoDiem,
       (SELECT COUNT(*) FROM IchiEShopDb.dbo.CatalogProducts WHERE ReviewCount > 0) AS Core_CoDiem;
