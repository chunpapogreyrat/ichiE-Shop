using System.Linq.Expressions;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Caching;
using IchiEShop.Caching.Common;
using IchiEShop.Entity.Models;
using IchiEShop.Services.BaseServices;
using IchiEShop.Services.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class ProductService : DataServiceBase<Product>, IProductService
{
    private readonly IDataCached _cache;
    private readonly IFileStorage _storage;

    public ProductService(IUnitOfWork unitOfWork, IDataCached cache, IFileStorage storage) : base(unitOfWork)
    {
        _cache = cache;
        _storage = storage;
    }

    private IRepository<Product> Repo => UnitOfWork.Repository<Product>();
    private IRepository<ProductImage> ImageRepo => UnitOfWork.Repository<ProductImage>();

    private static string CacheKey(int id) => string.Format(CachingDefaults.CacheKey, nameof(Product), id);

    // ---- IDataService<Product> ----
    public override async Task<IList<Product>> GetAllAsync()
        => await Repo.Entities.AsNoTracking().ToListAsync();

    public override async Task<IEnumerable<Product>> GetAllAsync(Expression<Func<Product, bool>> predicate)
        => await Repo.Entities.AsNoTracking().Where(predicate).ToListAsync();

    public override async Task<Product> GetOneAsync(int? id)
    {
        if (id is null) return null!;
        int pid = id.Value;
        var key = CacheKey(pid);
        if (_cache.IsSet(key))
        {
            var cached = _cache.Get<Product>(key);
            if (cached is not null) return cached;
        }
        var product = await Repo.Entities.AsNoTracking().FirstOrDefaultAsync(p => p.Id == pid);
        if (product is not null) _cache.Set(key, product, CachingDefaults.CacheTime);
        return product!;
    }

    public override async Task AddAsync(Product entity)
    {
        try
        {
            await UnitOfWork.BeginTransactionAsync();
            await Repo.InsertAsync(entity, saveChanges: false);
            await UnitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await UnitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    public override async Task UpdateAsync(Product entity)
    {
        await Repo.UpdateAsync(entity);
        _cache.Remove(CacheKey(entity.Id));
    }

    public override async Task DeleteAsync(int? id)
    {
        if (id is null) return;
        var product = await Repo.FindAsync(id.Value);
        if (product is null) return;
        await DeleteAsync(product);
    }

    public override async Task DeleteAsync(Product entity)
    {
        entity.IsDeleted = true; // soft-delete (query filter sẽ ẩn)
        await Repo.UpdateAsync(entity);
        _cache.Remove(CacheKey(entity.Id));
    }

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
            var s = query.Search.Trim();
            q = q.Where(p => p.Name.Contains(s) || p.SKU.Contains(s));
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
            .FirstOrDefaultAsync(p => p.Id == id);
        return product?.ToDetailDto();
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto dto)
    {
        if (await Repo.Entities.AnyAsync(p => p.Slug == dto.Slug))
            throw new BusinessException("Slug đã tồn tại.");

        if (await Repo.Entities.AnyAsync(p => p.SKU == dto.SKU))
            throw new BusinessException("Mã SKU đã tồn tại.");

        var entity = dto.ToEntity();
        entity.CreatedAt = DateTime.UtcNow;

        await AddAsync(entity);

        return entity.ToDto();
    }

    public async Task<ProductDto?> UpdateAsync(int id, UpdateProductDto dto)
    {
        var entity = await Repo.Entities.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id);
        if (entity is null) return null;

        if (await Repo.Entities.AnyAsync(p => p.Slug == dto.Slug && p.Id != id))
            throw new BusinessException("Slug đã tồn tại.");

        if (await Repo.Entities.AnyAsync(p => p.SKU == dto.SKU && p.Id != id))
            throw new BusinessException("Mã SKU đã tồn tại.");

        dto.ApplyTo(entity);
        entity.UpdatedAt = DateTime.UtcNow;

        await Repo.UpdateAsync(entity);
        _cache.Remove(CacheKey(id));

        return entity.ToDto();
    }

    public async Task<bool> SoftDeleteAsync(int id)
    {
        var entity = await Repo.Entities.FirstOrDefaultAsync(p => p.Id == id);
        if (entity is null) return false;

        entity.IsDeleted = true;
        await Repo.UpdateAsync(entity);
        _cache.Remove(CacheKey(id));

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
        _cache.Remove(CacheKey(productId));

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
        _cache.Remove(CacheKey(productId));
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
        _cache.Remove(CacheKey(productId));
    }
}
