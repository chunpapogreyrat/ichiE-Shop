using IchiEShop.Contracts.Catalog;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Entity.Models;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

/// <summary>
/// Bản sao danh mục ở Core (microservice G4) — nhận sự kiện, không bao giờ sửa theo yêu cầu của người dùng:
/// <list type="bullet">
/// <item><c>ProductCatalogChanged</c> (Catalog): thông tin, giá, ảnh chính, biến thể. Sản phẩm / biến thể mới lấy tồn ban
/// đầu, lượt bán, điểm đánh giá từ sự kiện; đã có thì GIỮ tồn (Inventory báo riêng) và lượt bán / điểm (Core tự cập nhật).</item>
/// <item><c>CategoryCatalogChanged</c> (Catalog): tên / thứ tự danh mục cho dashboard.</item>
/// <item><c>ProductStockChanged</c> (Inventory): tồn — chỉ áp phiên bản mới hơn.</item>
/// </list>
/// Sự kiện cũ hơn bản đang có (đến trễ / giao lặp) bị bỏ qua theo <c>ChangedAt</c> / <c>Version</c>.
/// </summary>
public class CatalogReplicaService
{
    private readonly IchiEShopDbContext _db;
    public CatalogReplicaService(IchiEShopDbContext db) => _db = db;

    public async Task ApplyProductAsync(ProductCatalogChanged e)
    {
        var p = await _db.CatalogProducts.IgnoreQueryFilters().Include(x => x.Variants).FirstOrDefaultAsync(x => x.Id == e.ProductId);
        if (p is null)
        {
            p = new CatalogProduct
            {
                Id = e.ProductId,
                StockQuantity = e.Variants.Count == 0 ? e.InitialStock : e.Variants.Where(v => v.IsActive).Sum(v => v.InitialStock),
                Rating = e.Rating,
                ReviewCount = e.ReviewCount,
                SoldCount = e.SoldCount
            };
            _db.CatalogProducts.Add(p);
        }
        else if (e.ChangedAt < p.UpdatedAt)
        {
            return;   // sự kiện cũ đến trễ
        }

        p.Name = e.Name;
        p.Slug = e.Slug;
        p.SKU = e.Sku;
        p.CategoryId = e.CategoryId;
        p.BrandId = e.BrandId;
        p.SeriesId = e.SeriesId;
        p.SupplierId = e.SupplierId;
        p.ShortDescription = e.ShortDescription;
        p.Grade = e.Grade;
        p.Scale = e.Scale;
        p.Price = e.Price;
        p.SalePrice = e.SalePrice;
        p.OldPrice = e.OldPrice;
        p.DiscountPercent = e.DiscountPercent;
        p.ProductStatus = e.ProductStatus;
        p.IsFeatured = e.IsFeatured;
        p.IsPreOrder = e.IsPreOrder;
        p.PrimaryImageUrl = e.PrimaryImageUrl;
        p.IsDeleted = e.IsDeleted;
        p.UpdatedAt = e.ChangedAt;

        var incoming = e.Variants.Select(v => v.VariantId).ToHashSet();
        foreach (var v in e.Variants)
        {
            var existing = p.Variants.FirstOrDefault(x => x.Id == v.VariantId);
            if (existing is null)
            {
                existing = new IchiEShop.Entity.Models.CatalogVariant { Id = v.VariantId, StockQuantity = v.InitialStock };
                p.Variants.Add(existing);
            }
            existing.Edition = v.Edition;
            existing.Color = v.Color;
            existing.SKU = v.Sku;
            existing.Price = v.Price;
            existing.SalePrice = v.SalePrice;
            existing.ImageUrl = v.ImageUrl;
            existing.IsActive = v.IsActive;
            existing.Position = v.Position;
        }
        // Biến thể bị xóa ở Catalog: bỏ khỏi bản sao (đơn cũ đã chụp lại tên biến thể, không cần giữ).
        foreach (var removed in p.Variants.Where(x => !incoming.Contains(x.Id)).ToList())
            _db.CatalogVariants.Remove(removed);

        await _db.SaveChangesAsync();
    }

    public async Task ApplyCategoryAsync(CategoryCatalogChanged e)
    {
        var c = await _db.CatalogCategories.FirstOrDefaultAsync(x => x.Id == e.CategoryId);
        if (e.IsDeleted)
        {
            if (c is not null) _db.CatalogCategories.Remove(c);
            await _db.SaveChangesAsync();
            return;
        }
        if (c is null)
        {
            c = new CatalogCategory { Id = e.CategoryId };
            _db.CatalogCategories.Add(c);
        }
        else if (e.ChangedAt < c.UpdatedAt)
        {
            return;
        }
        c.Title = e.Title;
        c.Slug = e.Slug;
        c.Position = e.Position;
        c.IsActive = e.IsActive;
        c.UpdatedAt = e.ChangedAt;
        await _db.SaveChangesAsync();
    }

    public async Task ApplyStockAsync(int productId, int quantity, IReadOnlyDictionary<int, int> variantQuantities, long version)
    {
        var p = await _db.CatalogProducts.IgnoreQueryFilters().Include(x => x.Variants).FirstOrDefaultAsync(x => x.Id == productId);
        if (p is null || version <= p.StockVersion) return;   // chưa có sản phẩm (sự kiện danh mục tới sau) / sự kiện cũ
        p.StockQuantity = quantity;
        foreach (var v in p.Variants)
            if (variantQuantities.TryGetValue(v.Id, out var q)) v.StockQuantity = q;
        p.StockVersion = version;
        await _db.SaveChangesAsync();
    }
}
