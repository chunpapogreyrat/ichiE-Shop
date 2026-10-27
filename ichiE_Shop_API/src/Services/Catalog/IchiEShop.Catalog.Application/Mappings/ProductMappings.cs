using IchiEShop.Catalog.Application.Common;
using IchiEShop.Catalog.Application.DTOs;
using IchiEShop.Catalog.Domain;

namespace IchiEShop.Catalog.Application.Mappings;

public static class ProductMappings
{
    private static string? PrimaryImage(Product p)
        => p.Images.FirstOrDefault(i => i.IsPrimary)?.ImageUrl ?? p.Images.FirstOrDefault()?.ImageUrl;

    public static ProductDto ToDto(this Product p) => new()
    {
        Id = p.Id,
        CategoryId = p.CategoryId,
        BrandId = p.BrandId,
        SeriesId = p.SeriesId,
        SupplierId = p.SupplierId,
        Name = p.Name,
        Slug = p.Slug,
        SKU = p.SKU,
        ShortDescription = p.ShortDescription,
        Grade = p.Grade,
        Scale = p.Scale,
        Price = p.Price,
        SalePrice = p.SalePrice,
        OldPrice = p.OldPrice,
        DiscountPercent = p.DiscountPercent,
        StockQuantity = p.StockQuantity,
        ProductStatus = p.ProductStatus,
        IsFeatured = p.IsFeatured,
        IsPreOrder = p.IsPreOrder,
        Rating = p.Rating,
        ReviewCount = p.ReviewCount,
        SoldCount = p.SoldCount,
        PrimaryImageUrl = PrimaryImage(p)
    };

    public static ProductVariantDto ToDto(this ProductVariant v, Product p) => new()
    {
        Id = v.Id,
        ProductId = v.ProductId,
        Edition = v.Edition,
        Color = v.Color,
        Label = VariantPricing.Label(v.Edition, v.Color),
        SKU = v.SKU,
        Price = v.Price,
        SalePrice = v.SalePrice,
        EffectivePrice = VariantPricing.Effective(v.Price, v.SalePrice, p.Price, p.SalePrice),
        OldPrice = VariantPricing.Old(v.Price, v.SalePrice, p.Price, p.SalePrice),
        StockQuantity = v.StockQuantity,
        ImageUrl = v.ImageUrl,
        IsActive = v.IsActive,
        Position = v.Position
    };

    public static ProductDetailDto ToDetailDto(this Product p) => new()
    {
        Id = p.Id,
        CategoryId = p.CategoryId,
        BrandId = p.BrandId,
        SeriesId = p.SeriesId,
        SupplierId = p.SupplierId,
        Name = p.Name,
        Slug = p.Slug,
        SKU = p.SKU,
        ShortDescription = p.ShortDescription,
        Grade = p.Grade,
        Scale = p.Scale,
        Price = p.Price,
        SalePrice = p.SalePrice,
        OldPrice = p.OldPrice,
        DiscountPercent = p.DiscountPercent,
        StockQuantity = p.StockQuantity,
        ProductStatus = p.ProductStatus,
        IsFeatured = p.IsFeatured,
        IsPreOrder = p.IsPreOrder,
        Rating = p.Rating,
        ReviewCount = p.ReviewCount,
        SoldCount = p.SoldCount,
        PrimaryImageUrl = PrimaryImage(p),
        Description = p.Description,
        Material = p.Material,
        Images = p.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.Position).Select(i => i.ImageUrl).ToList()
    };

    public static Product ToEntity(this CreateProductDto d) => new()
    {
        CategoryId = d.CategoryId,
        BrandId = d.BrandId,
        SeriesId = d.SeriesId,
        SupplierId = d.SupplierId,
        Name = d.Name,
        Slug = d.Slug,
        SKU = d.SKU,
        ShortDescription = d.ShortDescription,
        Description = d.Description,
        Grade = d.Grade,
        Scale = d.Scale,
        Material = d.Material,
        Price = d.Price,
        SalePrice = d.SalePrice,
        OldPrice = d.OldPrice,
        DiscountPercent = d.DiscountPercent,
        StockQuantity = d.StockQuantity,
        ProductStatus = string.IsNullOrWhiteSpace(d.ProductStatus) ? "Available" : d.ProductStatus,
        IsFeatured = d.IsFeatured,
        IsPreOrder = d.IsPreOrder
    };

    public static void ApplyTo(this UpdateProductDto d, Product p)
    {
        p.CategoryId = d.CategoryId;
        p.BrandId = d.BrandId;
        p.SeriesId = d.SeriesId;
        p.SupplierId = d.SupplierId;
        p.Name = d.Name;
        p.Slug = d.Slug;
        p.SKU = d.SKU;
        p.ShortDescription = d.ShortDescription;
        p.Description = d.Description;
        p.Grade = d.Grade;
        p.Scale = d.Scale;
        p.Material = d.Material;
        p.Price = d.Price;
        p.SalePrice = d.SalePrice;
        p.OldPrice = d.OldPrice;
        p.DiscountPercent = d.DiscountPercent;
        // StockQuantity KHÔNG đổi khi sửa sản phẩm: tồn do Inventory service quản lý (nhập / điều chỉnh ở màn Kho hàng).
        p.ProductStatus = string.IsNullOrWhiteSpace(d.ProductStatus) ? "Available" : d.ProductStatus;
        p.IsFeatured = d.IsFeatured;
        p.IsPreOrder = d.IsPreOrder;
    }
}
