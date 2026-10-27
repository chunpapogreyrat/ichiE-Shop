using IchiEShop.Catalog.Application.Common;
using IchiEShop.Catalog.Domain;
using IchiEShop.Contracts.Catalog;

namespace IchiEShop.Catalog.Application.Services;

/// <summary>Dựng sự kiện danh mục từ entity (sản phẩm phải đã nạp Variants + Images).</summary>
public static class CatalogEvents
{
    public static ProductCatalogChanged From(Product p) => new()
    {
        ProductId = p.Id,
        Name = p.Name,
        Sku = p.SKU,
        SupplierId = p.SupplierId,
        IsDeleted = p.IsDeleted,
        // Tồn hiện tại chỉ được bên nhận dùng khi CHƯA có sản phẩm/biến thể này (tồn ban đầu); có rồi thì bỏ qua.
        InitialStock = p.Variants.Count == 0 ? p.StockQuantity : 0,
        Variants = p.Variants.OrderBy(v => v.Position).ThenBy(v => v.Id).Select(v => new CatalogVariant
        {
            VariantId = v.Id,
            Label = VariantPricing.Label(v.Edition, v.Color),
            Sku = v.SKU,
            IsActive = v.IsActive,
            InitialStock = v.StockQuantity,
            Edition = v.Edition,
            Color = v.Color,
            Price = v.Price,
            SalePrice = v.SalePrice,
            ImageUrl = v.ImageUrl,
            Position = v.Position
        }).ToList(),
        ChangedAt = DateTime.UtcNow,
        Slug = p.Slug,
        CategoryId = p.CategoryId,
        BrandId = p.BrandId,
        SeriesId = p.SeriesId,
        ShortDescription = p.ShortDescription,
        Grade = p.Grade,
        Scale = p.Scale,
        Price = p.Price,
        SalePrice = p.SalePrice,
        OldPrice = p.OldPrice,
        DiscountPercent = p.DiscountPercent,
        ProductStatus = p.ProductStatus,
        IsFeatured = p.IsFeatured,
        IsPreOrder = p.IsPreOrder,
        Rating = p.Rating,
        ReviewCount = p.ReviewCount,
        SoldCount = p.SoldCount,
        PrimaryImageUrl = p.Images.FirstOrDefault(i => i.IsPrimary)?.ImageUrl ?? p.Images.OrderBy(i => i.Position).FirstOrDefault()?.ImageUrl
    };

    public static CategoryCatalogChanged From(Category c, bool deleted = false) => new()
    {
        CategoryId = c.Id,
        Title = c.Title,
        Slug = c.Slug,
        Position = c.Position,
        IsActive = c.IsActive,
        IsDeleted = deleted,
        ChangedAt = DateTime.UtcNow
    };
}
