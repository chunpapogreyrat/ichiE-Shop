namespace IchiEShop.Infrastructure.Seed;

/// <summary>
/// Đổ bản sao danh mục (CatalogProducts / CatalogVariants / CatalogCategories) từ các bảng danh mục CŨ còn giữ trong CSDL Core
/// (Products, ProductVariants, ProductImages, Categories) — dùng một lần khi nâng cấp lên microservice G4 (migration) và sau khi
/// nạp dữ liệu mẫu vào CSDL mới. Chỉ thêm dòng chưa có nên chạy lại vô hại.
/// <c>UpdatedAt</c> để mốc rất cũ: sự kiện thật đầu tiên từ Catalog service luôn ghi đè thông tin (giữ tồn / lượt bán / điểm).
/// </summary>
public static class CatalogReplicaFill
{
    public const string Sql = """
        INSERT INTO [CatalogCategories] ([Id], [Title], [Slug], [Position], [IsActive], [UpdatedAt])
        SELECT c.[Id], c.[Title], c.[Slug], c.[Position], c.[IsActive], '2000-01-01'
        FROM [Categories] c
        WHERE NOT EXISTS (SELECT 1 FROM [CatalogCategories] x WHERE x.[Id] = c.[Id]);

        INSERT INTO [CatalogProducts] ([Id], [CategoryId], [BrandId], [SeriesId], [SupplierId], [Name], [Slug], [SKU],
            [ShortDescription], [Grade], [Scale], [Price], [SalePrice], [OldPrice], [DiscountPercent], [StockQuantity],
            [StockVersion], [ProductStatus], [IsFeatured], [IsPreOrder], [Rating], [ReviewCount], [SoldCount],
            [PrimaryImageUrl], [IsDeleted], [UpdatedAt])
        SELECT p.[Id], p.[CategoryId], p.[BrandId], p.[SeriesId], p.[SupplierId], p.[Name], p.[Slug], p.[SKU],
            p.[ShortDescription], p.[Grade], p.[Scale], p.[Price], p.[SalePrice], p.[OldPrice], p.[DiscountPercent], p.[StockQuantity],
            p.[StockVersion], p.[ProductStatus], p.[IsFeatured], p.[IsPreOrder], p.[Rating], p.[ReviewCount], p.[SoldCount],
            (SELECT TOP 1 i.[ImageUrl] FROM [ProductImages] i WHERE i.[ProductId] = p.[Id] ORDER BY i.[IsPrimary] DESC, i.[Position], i.[Id]),
            p.[IsDeleted], '2000-01-01'
        FROM [Products] p
        WHERE NOT EXISTS (SELECT 1 FROM [CatalogProducts] x WHERE x.[Id] = p.[Id]);

        INSERT INTO [CatalogVariants] ([Id], [ProductId], [Edition], [Color], [SKU], [Price], [SalePrice], [StockQuantity],
            [ImageUrl], [IsActive], [Position])
        SELECT v.[Id], v.[ProductId], v.[Edition], v.[Color], v.[SKU], v.[Price], v.[SalePrice], v.[StockQuantity],
            v.[ImageUrl], v.[IsActive], v.[Position]
        FROM [ProductVariants] v
        WHERE EXISTS (SELECT 1 FROM [CatalogProducts] x WHERE x.[Id] = v.[ProductId])
          AND NOT EXISTS (SELECT 1 FROM [CatalogVariants] x WHERE x.[Id] = v.[Id]);
        """;
}
