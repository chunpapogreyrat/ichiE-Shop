using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;

namespace IchiEShop.Services.Mappings;

/// <summary>Thẻ sản phẩm (trang yêu thích…) dựng từ bản sao danh mục — cùng hình dạng ProductDto mà Catalog service trả.</summary>
public static class CatalogReplicaMappings
{
    public static ProductDto ToDto(this CatalogProduct p) => new()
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
        PrimaryImageUrl = p.PrimaryImageUrl
    };
}
