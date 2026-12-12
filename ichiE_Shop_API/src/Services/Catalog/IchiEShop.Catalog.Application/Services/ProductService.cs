using IchiEShop.Catalog.Application.Common;
using IchiEShop.Catalog.Application.DTOs;
using IchiEShop.Catalog.Application.Interfaces;
using IchiEShop.Catalog.Domain;
using IchiEShop.Catalog.Application.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Catalog.Application.Services;

/// <summary>
/// Sản phẩm, ảnh, biến thể — Catalog service (microservice G4). Mỗi thay đổi phát <c>ProductCatalogChanged</c> (outbox) cho
/// Inventory (thông tin kho) và Core (bản sao danh mục). Tồn / lượt bán / điểm đánh giá là bản sao từ sự kiện của Inventory
/// và Core. Hàng 2nd (Chợ 2nd) thuộc Core — trang chi tiết ghép ở Web MVC.
/// </summary>
public class ProductService : IProductService
{
    private readonly IUnitOfWork UnitOfWork;
    private readonly IFileStorage _storage;
    private readonly IIntegrationEvents _events;

    public ProductService(IUnitOfWork unitOfWork, IFileStorage storage, IIntegrationEvents events)
    {
        UnitOfWork = unitOfWork;
        _storage = storage;
        _events = events;
    }

    /// <summary>Báo service khác thông tin mới của sản phẩm (ghi outbox — gọi trước SaveChanges). Nạp Variants + Images nếu chưa.</summary>
    private async Task PublishCatalogAsync(Product product)
    {
        var entry = UnitOfWork.Repository<Product>().Entities.Entry(product);
        if (entry.State != EntityState.Detached && entry.State != EntityState.Added)
        {
            if (!entry.Collection(p => p.Variants).IsLoaded) await entry.Collection(p => p.Variants).LoadAsync();
            if (!entry.Collection(p => p.Images).IsLoaded) await entry.Collection(p => p.Images).LoadAsync();
        }
        await _events.PublishAsync(CatalogEvents.From(product));
    }

    private IRepository<Product> Repo => UnitOfWork.Repository<Product>();
    private IRepository<ProductImage> ImageRepo => UnitOfWork.Repository<ProductImage>();
    private IRepository<ProductVariant> VariantRepo => UnitOfWork.Repository<ProductVariant>();

    // ---- DTO / paging ----
    public async Task<PagedResult<ProductDto>> GetPagedAsync(ProductQueryParams query)
    {
        IQueryable<Product> q = Repo.Entities.AsNoTracking().Include(p => p.Images);

        if (query.CategoryId is int cat)
            q = q.Where(p => p.CategoryId == cat);
        if (query.BrandId is int brand)
            q = q.Where(p => p.BrandId == brand);
        if (query.SeriesId is int series)
            q = q.Where(p => p.SeriesId == series);
        if (!string.IsNullOrWhiteSpace(query.Status))
            q = q.Where(p => p.ProductStatus == query.Status);
        if (!string.IsNullOrWhiteSpace(query.Grade))
        {
            var grade = query.Grade.Trim();
            q = q.Where(p => p.Grade != null && p.Grade.ToUpper() == grade.ToUpper());
        }
        if (!string.IsNullOrWhiteSpace(query.Scale))
        {
            var scale = query.Scale.Trim();
            q = q.Where(p => p.Scale != null && p.Scale.ToUpper() == scale.ToUpper());
        }
        if (query.MinPrice is decimal min)
            q = q.Where(p => (p.SalePrice ?? p.Price) >= min);
        if (query.MaxPrice is decimal max)
            q = q.Where(p => (p.SalePrice ?? p.Price) <= max);
        if (query.MinRating is decimal minRating)
            q = q.Where(p => p.Rating >= minRating);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // Mỗi từ phải khớp tên, SKU, series, thương hiệu hoặc danh mục — "Gundam SEED" ra hàng thuộc series Gundam SEED
            // dù tên sản phẩm không có chữ "SEED".
            foreach (var s in query.Search.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct().Take(8))
                q = q.Where(p => p.Name.Contains(s) || p.SKU.Contains(s)
                    || (p.Series != null && p.Series.Name.Contains(s))
                    || (p.Brand != null && p.Brand.Name.Contains(s))
                    || p.Category.Title.Contains(s));
        }

        q = query.Sort switch
        {
            "price_asc"  => q.OrderBy(p => p.SalePrice ?? p.Price),
            "price_desc" => q.OrderByDescending(p => p.SalePrice ?? p.Price),
            "rating"     => q.OrderByDescending(p => p.Rating).ThenByDescending(p => p.ReviewCount),
            "bestseller" => q.OrderByDescending(p => p.SoldCount).ThenByDescending(p => p.Id),
            "newest"     => q.OrderByDescending(p => p.Id),
            _            => q.OrderBy(p => p.Id)
        };

        var total = await q.CountAsync();
        var page = query.Page < 1 ? 1 : query.Page;
        var size = query.PageSize is < 1 or > 100 ? 12 : query.PageSize;

        var entities = await q.Skip((page - 1) * size).Take(size).ToListAsync();
        var items = entities.Select(e => e.ToDto()).ToList();

        return new PagedResult<ProductDto>
        {
            Items = items,
            Page = page,
            PageSize = size,
            TotalItems = total
        };
    }

    // Dựng dropdown Grade/Scale từ TOÀN BỘ danh mục (không phải chỉ trang hiện tại) — xem R10, Sprint B2.
    public async Task<ProductFacetsDto> GetFacetsAsync()
    {
        var grades = await Repo.Entities.AsNoTracking()
            .Where(p => p.Grade != null && p.Grade != "")
            .Select(p => p.Grade!)
            .Distinct()
            .OrderBy(g => g)
            .ToListAsync();
        var scales = await Repo.Entities.AsNoTracking()
            .Where(p => p.Scale != null && p.Scale != "")
            .Select(p => p.Scale!)
            .Distinct()
            .OrderBy(s => s)
            .ToListAsync();
        return new ProductFacetsDto { Grades = grades, Scales = scales };
    }

    public async Task<ProductDetailDto?> GetDetailAsync(int id)
    {
        var product = await Repo.Entities.AsNoTracking()
            .Include(p => p.Images)
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return null;

        var dto = product.ToDetailDto();
        dto.Variants = product.Variants.Where(v => v.IsActive)
            .OrderBy(v => v.Position).ThenBy(v => v.Id)
            .Select(v => v.ToDto(product)).ToList();
        // Hàng 2nd (UsedOptions) thuộc Core (Chợ 2nd) — Web MVC lấy riêng từ /api/consignment/used-options và ghép vào.
        return dto;
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto dto)
    {
        if (await Repo.Entities.AnyAsync(p => p.Slug == dto.Slug))
            throw new BusinessException("Slug đã tồn tại.");

        if (await Repo.Entities.AnyAsync(p => p.SKU == dto.SKU))
            throw new BusinessException("Mã SKU đã tồn tại.");

        var entity = dto.ToEntity();
        entity.CreatedAt = DateTime.UtcNow;

        // Ô "Số lượng tồn kho" lúc tạo = tồn ban đầu: Inventory nhận qua sự kiện và tạo phiếu "Nhập ban đầu".
        try
        {
            await UnitOfWork.BeginTransactionAsync();
            await Repo.InsertAsync(entity, saveChanges: false);
            await UnitOfWork.SaveChangesAsync();
            await PublishCatalogAsync(entity);
            await UnitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await UnitOfWork.RollbackTransactionAsync();
            throw;
        }

        return entity.ToDto();
    }

    public async Task<ProductDto?> UpdateAsync(int id, UpdateProductDto dto)
    {
        var entity = await Repo.Entities.Include(p => p.Images).Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == id);
        if (entity is null) return null;

        if (await Repo.Entities.AnyAsync(p => p.Slug == dto.Slug && p.Id != id))
            throw new BusinessException("Slug đã tồn tại.");

        if (await Repo.Entities.AnyAsync(p => p.SKU == dto.SKU && p.Id != id))
            throw new BusinessException("Mã SKU đã tồn tại.");

        dto.ApplyTo(entity);   // không đổi tồn kho — xem ProductMappings.ApplyTo
        entity.UpdatedAt = DateTime.UtcNow;

        await PublishCatalogAsync(entity);
        await Repo.UpdateAsync(entity);

        return entity.ToDto();
    }

    public async Task<bool> SoftDeleteAsync(int id)
    {
        var entity = await Repo.Entities.Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == id);
        if (entity is null) return false;

        entity.IsDeleted = true;
        await PublishCatalogAsync(entity);   // Inventory ngừng nhận giữ hàng cho sản phẩm này
        await Repo.UpdateAsync(entity);

        return true;
    }

    // ---- Ảnh sản phẩm (Sprint B4, vá "ảnh sản phẩm không quản lý được ở admin") ----

    private static ProductImageDto ToImageDto(ProductImage i) =>
        new() { Id = i.Id, ImageUrl = i.ImageUrl, IsPrimary = i.IsPrimary, Position = i.Position };

    public async Task<IReadOnlyList<ProductImageDto>> GetImagesAsync(int productId)
    {
        var images = await ImageRepo.Entities.AsNoTracking()
            .Where(i => i.ProductId == productId)
            .OrderByDescending(i => i.IsPrimary).ThenBy(i => i.Position)
            .ToListAsync();
        return images.Select(ToImageDto).ToList();
    }

    public async Task<ProductImageDto> AddImageAsync(int productId, Stream content, string contentType, long sizeBytes)
    {
        if (!await Repo.Entities.AnyAsync(p => p.Id == productId))
            throw new BusinessException("Sản phẩm không tồn tại.");

        ImageUploadPolicy.Validate(contentType, sizeBytes);
        ImageUploadPolicy.ValidateContent(content, contentType);

        var existing = await ImageRepo.Entities.Where(i => i.ProductId == productId).ToListAsync();
        var url = await _storage.SaveImageAsync(content, contentType, "products", productId);

        var image = new ProductImage
        {
            ProductId = productId,
            ImageUrl = url,
            IsPrimary = existing.Count == 0,   // ảnh đầu tiên của sản phẩm tự động là ảnh chính
            Position = existing.Count == 0 ? 0 : existing.Max(i => i.Position) + 1
        };
        await ImageRepo.InsertAsync(image);

        return ToImageDto(image);
    }

    public async Task DeleteImageAsync(int productId, int imageId)
    {
        var image = await ImageRepo.Entities.FirstOrDefaultAsync(i => i.Id == imageId && i.ProductId == productId);
        if (image is null) throw new BusinessException("Ảnh không tồn tại.");

        var wasPrimary = image.IsPrimary;
        await ImageRepo.DeleteAsync(image);
        _storage.Delete(image.ImageUrl);   // xóa file sau khi xóa DB thành công — lỡ có ảnh mồ côi trên đĩa còn dễ dọn hơn record trỏ tới file đã mất

        if (wasPrimary)
        {
            // Còn ảnh khác thì đôn ảnh theo Position nhỏ nhất lên làm ảnh chính, không được để sản phẩm còn ảnh mà không có ảnh chính.
            var next = await ImageRepo.Entities.Where(i => i.ProductId == productId).OrderBy(i => i.Position).FirstOrDefaultAsync();
            if (next is not null)
            {
                next.IsPrimary = true;
                await ImageRepo.UpdateAsync(next);
            }
        }
    }

    // ---- Biến thể hàng mới (Phiên bản × Màu) ----

    public async Task<IReadOnlyList<ProductVariantDto>> GetVariantsAsync(int productId, bool includeInactive)
    {
        var product = await Repo.Entities.AsNoTracking().Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null) return Array.Empty<ProductVariantDto>();
        return product.Variants.Where(v => includeInactive || v.IsActive)
            .OrderBy(v => v.Position).ThenBy(v => v.Id)
            .Select(v => v.ToDto(product)).ToList();
    }

    public async Task<ProductVariantDto> AddVariantAsync(int productId, UpsertProductVariantDto dto)
    {
        var product = await Repo.Entities.Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == productId)
            ?? throw new BusinessException("Sản phẩm không tồn tại.");
        ValidateVariant(product, dto, exceptId: null);

        var variant = new ProductVariant { ProductId = productId };
        ApplyVariant(variant, dto);
        variant.StockQuantity = dto.StockQuantity;   // tồn ban đầu của biến thể mới → Inventory tạo phiếu "Nhập ban đầu"
        if (variant.Position == 0 && product.Variants.Count > 0) variant.Position = product.Variants.Max(v => v.Position) + 1;
        product.Variants.Add(variant);
        product.StockQuantity = product.Variants.Where(v => v.IsActive).Sum(v => v.StockQuantity);
        product.UpdatedAt = DateTime.UtcNow;
        try
        {
            await UnitOfWork.BeginTransactionAsync();
            await UnitOfWork.SaveChangesAsync();   // cần Id biến thể cho sự kiện
            await PublishCatalogAsync(product);
            await UnitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await UnitOfWork.RollbackTransactionAsync();
            throw;
        }
        return variant.ToDto(product);
    }

    public async Task<ProductVariantDto?> UpdateVariantAsync(int productId, int variantId, UpsertProductVariantDto dto)
    {
        var product = await Repo.Entities.Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == productId);
        var variant = product?.Variants.FirstOrDefault(v => v.Id == variantId);
        if (product is null || variant is null) return null;
        ValidateVariant(product, dto, exceptId: variantId);

        ApplyVariant(variant, dto);   // không đổi tồn — tồn biến thể đổi ở màn Kho hàng
        product.StockQuantity = product.Variants.Where(v => v.IsActive).Sum(v => v.StockQuantity);
        product.UpdatedAt = DateTime.UtcNow;
        await PublishCatalogAsync(product);
        await UnitOfWork.SaveChangesAsync();
        return variant.ToDto(product);
    }

    public async Task<bool> DeleteVariantAsync(int productId, int variantId)
    {
        var product = await Repo.Entities.Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == productId);
        var variant = product?.Variants.FirstOrDefault(v => v.Id == variantId);
        if (product is null || variant is null) return false;

        // Đơn cũ không mất thông tin: OrderItem đã chụp lại tên biến thể (VariantName), không có khóa ngoại tới bảng này.
        product.Variants.Remove(variant);
        await VariantRepo.DeleteAsync(variant, saveChanges: false);
        if (product.Variants.Count > 0)
            product.StockQuantity = product.Variants.Where(v => v.IsActive).Sum(v => v.StockQuantity);
        product.UpdatedAt = DateTime.UtcNow;
        await PublishCatalogAsync(product);   // biến thể vắng mặt → Inventory tắt biến thể đó
        await UnitOfWork.SaveChangesAsync();
        return true;
    }

    private static void ValidateVariant(Product product, UpsertProductVariantDto dto, int? exceptId)
    {
        var label = VariantPricing.Label(dto.Edition, dto.Color);
        if (label.Length == 0)
            throw new BusinessException("Nhập ít nhất Phiên bản hoặc Màu cho biến thể.");
        if (product.Variants.Any(v => v.Id != exceptId && string.Equals(VariantPricing.Label(v.Edition, v.Color), label, StringComparison.OrdinalIgnoreCase)))
            throw new BusinessException($"Biến thể \"{label}\" đã có.");
        var basePrice = dto.Price ?? product.Price;
        if (dto.SalePrice.HasValue && dto.SalePrice.Value >= basePrice)
            throw new BusinessException("Giá khuyến mãi của biến thể phải nhỏ hơn giá gốc.");
    }

    private static void ApplyVariant(ProductVariant v, UpsertProductVariantDto dto)
    {
        static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        v.Edition = Clean(dto.Edition);
        v.Color = Clean(dto.Color);
        v.SKU = Clean(dto.SKU);
        v.Price = dto.Price;
        v.SalePrice = dto.SalePrice;
        v.ImageUrl = Clean(dto.ImageUrl);
        v.IsActive = dto.IsActive;
        v.Position = dto.Position;
    }

    // ---- Tồn kho: bản sao từ Inventory service (microservice G3) ----

    public async Task ApplyStockAsync(int productId, int quantity, IReadOnlyDictionary<int, int> variantQuantities, long version)
    {
        var product = await Repo.Entities.IgnoreQueryFilters().Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null || version <= product.StockVersion) return;   // sự kiện cũ / lặp
        product.StockQuantity = quantity;
        foreach (var v in product.Variants)
            if (variantQuantities.TryGetValue(v.Id, out var q)) v.StockQuantity = q;
        product.StockVersion = version;
        await UnitOfWork.SaveChangesAsync();
    }

    public async Task ApplySalesAsync(IReadOnlyDictionary<int, int> quantityDeltaByProduct)
    {
        var ids = quantityDeltaByProduct.Keys.ToList();
        var products = await Repo.Entities.IgnoreQueryFilters().Where(p => ids.Contains(p.Id)).ToListAsync();
        foreach (var p in products)
            p.SoldCount = Math.Max(0, p.SoldCount + quantityDeltaByProduct[p.Id]);
        await UnitOfWork.SaveChangesAsync();
    }

    /// <summary>
    /// Cộng dồn theo từng đánh giá Core báo sang (bản ghi đánh giá nằm ở Core). Sản phẩm chưa có đánh giá là 0 điểm, 0 lượt.
    /// </summary>
    public async Task ApplyRatingAsync(int productId, int rating, int countDelta)
    {
        var p = await Repo.Entities.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == productId);
        if (p is null) return;
        var count = p.ReviewCount + countDelta;
        if (count <= 0)
        {
            p.ReviewCount = 0;
            p.Rating = 0;
        }
        else
        {
            var total = p.Rating * p.ReviewCount + rating * countDelta;
            p.ReviewCount = count;
            p.Rating = Math.Clamp(Math.Round(total / count, 2), 0m, 5m);
        }
        await UnitOfWork.SaveChangesAsync();
    }

    public async Task<int> PublishCatalogSnapshotAsync()
    {
        var products = await Repo.Entities.IgnoreQueryFilters().Include(p => p.Variants).Include(p => p.Images).AsNoTracking().ToListAsync();
        foreach (var product in products) await PublishCatalogAsync(product);
        await UnitOfWork.SaveChangesAsync();   // lưu các bản ghi outbox
        return products.Count;
    }

    public async Task SetPrimaryImageAsync(int productId, int imageId)
    {
        var images = await ImageRepo.Entities.Where(i => i.ProductId == productId).ToListAsync();
        var target = images.FirstOrDefault(i => i.Id == imageId)
            ?? throw new BusinessException("Ảnh không tồn tại.");
        if (target.IsPrimary) return;

        // Index lọc duy nhất "mỗi sản phẩm 1 ảnh chính" (IX_ProductImages_ProductId, [IsPrimary] = 1) được SQL Server kiểm
        // theo TỪNG câu lệnh → phải tắt ảnh chính cũ (lưu xong) rồi mới bật ảnh mới, gói trong giao dịch để lỗi giữa chừng
        // không làm sản phẩm mất ảnh chính. Trước đây cập nhật theo thứ tự đọc ra: chuyển sang ảnh có Id nhỏ hơn ảnh chính
        // hiện tại (vd quay lại ảnh seed sau khi đã đặt ảnh tải lên làm chính) → bật trước, tắt sau → lỗi 500.
        try
        {
            await UnitOfWork.BeginTransactionAsync();
            foreach (var old in images.Where(i => i.IsPrimary))
            {
                old.IsPrimary = false;
                await ImageRepo.UpdateAsync(old);
            }
            target.IsPrimary = true;
            await ImageRepo.UpdateAsync(target);
            await UnitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await UnitOfWork.RollbackTransactionAsync();
            throw;
        }
    }
}
