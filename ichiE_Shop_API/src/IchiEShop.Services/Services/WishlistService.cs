using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class WishlistService : IWishlistService
{
    private readonly IUnitOfWork _uow;
    public WishlistService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync(string userId)
    {
        // Sắp theo thời điểm thêm (mới nhất trước). Product có bộ lọc xóa mềm nên sản phẩm đã xóa tự bị loại.
        var rows = await _uow.Repository<Wishlist>().Entities.AsNoTracking()
            .Where(w => w.UserId == userId)
            .OrderByDescending(w => w.CreatedAt)
            .Select(w => w.ProductId)
            .ToListAsync();
        if (rows.Count == 0) return new List<ProductDto>();

        // Bản sao danh mục (microservice G4) — đủ thông tin cho thẻ sản phẩm, không phải gọi Catalog service.
        var products = await _uow.Repository<CatalogProduct>().Entities.AsNoTracking()
            .Where(p => rows.Contains(p.Id))
            .ToListAsync();

        return rows.Select(id => products.FirstOrDefault(p => p.Id == id))
            .Where(p => p is not null)
            .Select(p => p!.ToDto())
            .ToList();
    }

    public async Task<IReadOnlyList<int>> GetProductIdsAsync(string userId)
    {
        var ids = await _uow.Repository<Wishlist>().Entities.AsNoTracking()
            .Where(w => w.UserId == userId).Select(w => w.ProductId).ToListAsync();
        if (ids.Count == 0) return ids;

        // Chỉ trả id của sản phẩm còn tồn tại (chưa xóa mềm) để trạng thái trái tim khớp danh sách hiển thị.
        return await _uow.Repository<CatalogProduct>().Entities.AsNoTracking()
            .Where(p => ids.Contains(p.Id)).Select(p => p.Id).ToListAsync();
    }

    public async Task AddAsync(string userId, int productId)
    {
        if (!await _uow.Repository<CatalogProduct>().Entities.AnyAsync(p => p.Id == productId))
            throw new BusinessException("Sản phẩm không tồn tại.");

        var repo = _uow.Repository<Wishlist>();
        if (await repo.Entities.AnyAsync(w => w.UserId == userId && w.ProductId == productId)) return;

        await repo.InsertAsync(new Wishlist { UserId = userId, ProductId = productId, CreatedAt = DateTime.UtcNow });
    }

    public async Task<bool> RemoveAsync(string userId, int productId)
    {
        var repo = _uow.Repository<Wishlist>();
        var entity = await repo.Entities.FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == productId);
        if (entity is null) return false;

        await repo.DeleteAsync(entity);
        return true;
    }
}
