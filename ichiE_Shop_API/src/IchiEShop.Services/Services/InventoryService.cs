using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Caching;
using IchiEShop.Caching.Common;
using IchiEShop.Entity.Models;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

/// <summary>
/// Kho (Sprint C4, CNPM FR-10). Mọi thay đổi tồn kho thủ công đi qua đây để có lịch sử (ai, khi nào, trước/sau bao nhiêu).
/// Sản phẩm có biến thể: thao tác trên từng biến thể, tồn kho sản phẩm = tổng tồn các biến thể đang bán.
/// </summary>
public class InventoryService : IInventoryService
{
    public const string Import = "Import";
    public const string Adjust = "Adjust";

    private readonly IUnitOfWork _uow;
    private readonly IDataCached _cache;

    public InventoryService(IUnitOfWork uow, IDataCached cache)
    {
        _uow = uow;
        _cache = cache;
    }

    public async Task<PagedResult<StockMovementDto>> GetMovementsAsync(StockMovementQuery query)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var q = _uow.Repository<StockMovement>().Entities.AsNoTracking().AsQueryable();
        if (query.ProductId.HasValue) q = q.Where(m => m.ProductId == query.ProductId);
        if (!string.IsNullOrWhiteSpace(query.Type)) q = q.Where(m => m.Type == query.Type);

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
            .Skip((page - 1) * size).Take(size)
            .Select(m => new
            {
                m,
                ProductName = m.Product.Name,
                SupplierName = m.Supplier != null ? m.Supplier.Name : null
            }).ToListAsync();

        var variantIds = rows.Where(r => r.m.VariantId.HasValue).Select(r => r.m.VariantId!.Value).Distinct().ToList();
        var variants = await _uow.Repository<ProductVariant>().Entities.AsNoTracking()
            .Where(v => variantIds.Contains(v.Id)).ToDictionaryAsync(v => v.Id, v => VariantPricing.Label(v.Edition, v.Color));

        var items = rows.Select(r => ToDto(r.m, r.ProductName, r.SupplierName,
            r.m.VariantId.HasValue ? variants.GetValueOrDefault(r.m.VariantId.Value) : null)).ToList();
        return new PagedResult<StockMovementDto> { Items = items, Page = page, PageSize = size, TotalItems = total };
    }

    public Task<StockMovementDto> ImportAsync(StockImportDto dto, string? actor)
    {
        if (dto.Quantity < 1) throw new BusinessException("Số lượng nhập phải lớn hơn 0.");
        return ApplyAsync(dto.ProductId, dto.VariantId, Import, current => current + dto.Quantity, dto.SupplierId, dto.UnitCost, dto.Note, actor);
    }

    public Task<StockMovementDto> AdjustAsync(StockAdjustDto dto, string? actor)
    {
        if (dto.NewQuantity < 0) throw new BusinessException("Tồn kho thực tế không được âm.");
        if (string.IsNullOrWhiteSpace(dto.Reason)) throw new BusinessException("Ghi lý do điều chỉnh.");
        return ApplyAsync(dto.ProductId, dto.VariantId, Adjust, _ => dto.NewQuantity, null, null, dto.Reason, actor);
    }

    private async Task<StockMovementDto> ApplyAsync(int productId, int? variantId, string type, Func<int, int> next,
        int? supplierId, decimal? unitCost, string? note, string? actor)
    {
        var product = await _uow.Repository<Product>().Entities.Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == productId)
            ?? throw new BusinessException("Sản phẩm không tồn tại.");

        Supplier? supplier = null;
        if (supplierId.HasValue)
            supplier = await _uow.Repository<Supplier>().Entities.FirstOrDefaultAsync(s => s.Id == supplierId)
                ?? throw new BusinessException("Nhà phân phối không tồn tại.");

        ProductVariant? variant = null;
        if (variantId.HasValue)
            variant = product.Variants.FirstOrDefault(v => v.Id == variantId.Value)
                ?? throw new BusinessException("Biến thể không thuộc sản phẩm này.");
        else if (product.Variants.Any(v => v.IsActive))
            throw new BusinessException("Sản phẩm có biến thể — chọn biến thể cần nhập/điều chỉnh.");

        var before = variant?.StockQuantity ?? product.StockQuantity;
        var after = next(before);
        if (after == before && type == Adjust)
            throw new BusinessException("Tồn kho thực tế bằng tồn kho hiện tại — không cần điều chỉnh.");

        if (variant is not null)
        {
            variant.StockQuantity = after;
            product.StockQuantity = product.Variants.Where(v => v.IsActive).Sum(v => v.StockQuantity);
        }
        else
        {
            product.StockQuantity = after;
        }
        product.UpdatedAt = DateTime.UtcNow;

        var movement = new StockMovement
        {
            ProductId = product.Id,
            VariantId = variant?.Id,
            Type = type,
            Quantity = after - before,
            StockBefore = before,
            StockAfter = after,
            SupplierId = supplier?.Id,
            UnitCost = unitCost,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            CreatedBy = string.IsNullOrWhiteSpace(actor) ? "Hệ thống" : actor,
            CreatedAt = DateTime.UtcNow
        };
        await _uow.Repository<StockMovement>().InsertAsync(movement, saveChanges: false);
        await _uow.SaveChangesAsync();
        _cache.Remove(string.Format(CachingDefaults.CacheKey, nameof(Product), product.Id));

        return ToDto(movement, product.Name, supplier?.Name, variant is null ? null : VariantPricing.Label(variant.Edition, variant.Color));
    }

    private static StockMovementDto ToDto(StockMovement m, string productName, string? supplierName, string? variantName) => new()
    {
        Id = m.Id,
        ProductId = m.ProductId,
        ProductName = productName,
        VariantId = m.VariantId,
        VariantName = variantName,
        Type = m.Type,
        Quantity = m.Quantity,
        StockBefore = m.StockBefore,
        StockAfter = m.StockAfter,
        SupplierName = supplierName,
        UnitCost = m.UnitCost,
        Note = m.Note,
        CreatedBy = m.CreatedBy,
        CreatedAt = m.CreatedAt
    };
}
