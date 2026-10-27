using IchiEShop.Inventory.Application.DTOs;
using IchiEShop.Inventory.Application.Interfaces;
using IchiEShop.Inventory.Domain;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Inventory.Application.Services;

/// <summary>
/// Màn Kho hàng của admin (Sprint C4, CNPM FR-10; từ microservice G3 chạy trong Inventory service): lịch sử thay đổi tồn,
/// nhập kho, điều chỉnh theo kiểm kê. Mọi thay đổi tồn có phiếu (ai, khi nào, trước/sau bao nhiêu) và phát
/// <c>ProductStockChanged</c> để Core cập nhật bản sao tồn.
/// Sản phẩm có biến thể: thao tác trên từng biến thể, tồn sản phẩm = tổng tồn các biến thể đang bán.
/// </summary>
public class StockService
{
    private readonly IInventoryDbContext _db;
    private readonly IStockNotifier _notifier;

    public StockService(IInventoryDbContext db, IStockNotifier notifier)
    {
        _db = db;
        _notifier = notifier;
    }

    public async Task<PagedResult<StockMovementDto>> GetMovementsAsync(StockMovementQuery query)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var q = _db.Movements.AsNoTracking().AsQueryable();
        if (query.ProductId.HasValue) q = q.Where(m => m.ProductId == query.ProductId);
        if (!string.IsNullOrWhiteSpace(query.Type)) q = q.Where(m => m.Type == query.Type);

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
            .Skip((page - 1) * size).Take(size).ToListAsync();

        var productIds = rows.Select(r => r.ProductId).Distinct().ToList();
        var names = await _db.Products.AsNoTracking().Where(p => productIds.Contains(p.ProductId))
            .ToDictionaryAsync(p => p.ProductId, p => p.Name);
        var variantIds = rows.Where(r => r.VariantId.HasValue).Select(r => r.VariantId!.Value).Distinct().ToList();
        var labels = await _db.Variants.AsNoTracking().Where(v => variantIds.Contains(v.VariantId))
            .ToDictionaryAsync(v => v.VariantId, v => v.Label);
        var supplierIds = rows.Where(r => r.SupplierId.HasValue).Select(r => r.SupplierId!.Value).Distinct().ToList();
        var suppliers = await _db.Suppliers.AsNoTracking().Where(s => supplierIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Name);

        var items = rows.Select(m => ToDto(m,
            names.GetValueOrDefault(m.ProductId) ?? $"Sản phẩm #{m.ProductId}",
            m.SupplierId.HasValue ? suppliers.GetValueOrDefault(m.SupplierId.Value) : null,
            m.VariantId.HasValue ? labels.GetValueOrDefault(m.VariantId.Value) : null)).ToList();
        return new PagedResult<StockMovementDto> { Items = items, Page = page, PageSize = size, TotalItems = total };
    }

    public Task<StockMovementDto> ImportAsync(StockImportDto dto, string? actor)
    {
        if (dto.Quantity < 1) throw new BusinessException("Số lượng nhập phải lớn hơn 0.");
        return ApplyAsync(dto.ProductId, dto.VariantId, MovementTypes.Import, current => current + dto.Quantity,
            dto.SupplierId, dto.UnitCost, dto.Note, actor);
    }

    public Task<StockMovementDto> AdjustAsync(StockAdjustDto dto, string? actor)
    {
        if (dto.NewQuantity < 0) throw new BusinessException("Tồn kho thực tế không được âm.");
        if (string.IsNullOrWhiteSpace(dto.Reason)) throw new BusinessException("Ghi lý do điều chỉnh.");
        return ApplyAsync(dto.ProductId, dto.VariantId, MovementTypes.Adjust, _ => dto.NewQuantity, null, null, dto.Reason, actor);
    }

    private async Task<StockMovementDto> ApplyAsync(int productId, int? variantId, string type, Func<int, int> next,
        int? supplierId, decimal? unitCost, string? note, string? actor)
    {
        var product = await _db.Products.Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.ProductId == productId && !p.IsDeleted)
            ?? throw new BusinessException("Sản phẩm không tồn tại.");

        Supplier? supplier = null;
        if (supplierId.HasValue)
            supplier = await _db.Suppliers.FirstOrDefaultAsync(s => s.Id == supplierId)
                ?? throw new BusinessException("Nhà phân phối không tồn tại.");

        InventoryVariant? variant = null;
        if (variantId.HasValue)
            variant = product.Variants.FirstOrDefault(v => v.VariantId == variantId.Value)
                ?? throw new BusinessException("Biến thể không thuộc sản phẩm này.");
        else if (product.Variants.Any(v => v.IsActive))
            throw new BusinessException("Sản phẩm có biến thể — chọn biến thể cần nhập/điều chỉnh.");

        var before = variant?.Quantity ?? product.Quantity;
        var after = next(before);
        if (after == before && type == MovementTypes.Adjust)
            throw new BusinessException("Tồn kho thực tế bằng tồn kho hiện tại — không cần điều chỉnh.");

        if (variant is not null) variant.Quantity = after;
        else product.Quantity = after;
        product.Touch();

        var movement = new StockMovement
        {
            ProductId = product.ProductId,
            VariantId = variant?.VariantId,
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
        _db.Movements.Add(movement);
        await _notifier.StockChangedAsync(product);
        await _db.SaveChangesAsync();

        return ToDto(movement, product.Name, supplier?.Name, variant?.Label);
    }

    internal static StockMovementDto ToDto(StockMovement m, string productName, string? supplierName, string? variantName) => new()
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
