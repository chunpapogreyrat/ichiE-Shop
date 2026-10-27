using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class ConsignmentService : IConsignmentService
{
    private static readonly string[] AllowedConditions = { "like-new", "good", "painted", "missing" };
    private static readonly string[] AllowedStatuses = { "PendingPricing", "Selling", "Sold", "Rejected" };
    private readonly IUnitOfWork _uow;
    private readonly IFileStorage? _storage;

    public ConsignmentService(IUnitOfWork uow, IFileStorage? storage = null)
    {
        _uow = uow;
        _storage = storage;
    }

    public async Task<IReadOnlyList<ConsignmentItemDto>> GetSellingAsync()
    {
        var list = await _uow.Repository<ConsignmentItem>().Entities.AsNoTracking().Include(c => c.Images)
            .Where(c => c.Status == "Selling").OrderByDescending(c => c.Id).ToListAsync();
        return list.Select(c => c.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<UsedOptionDto>> GetUsedOptionsAsync(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug)) return Array.Empty<UsedOptionDto>();
        // Hàng cũ = món Chợ 2nd đang bán gắn với sản phẩm qua BaseProductSlug (mỗi món 1 chiếc, giá riêng). Trước G4 nằm trong
        // chi tiết sản phẩm; sản phẩm đã sang Catalog service nên MVC gọi thêm endpoint này rồi ghép vào.
        var used = await _uow.Repository<ConsignmentItem>().Entities.AsNoTracking()
            .Include(c => c.Images)
            .Where(c => c.Status == "Selling" && c.UsedPrice != null && c.BaseProductSlug == slug)
            .OrderBy(c => c.UsedPrice).ThenBy(c => c.Id)
            .ToListAsync();
        return used.Select(c => new UsedOptionDto
        {
            ConsignmentItemId = c.Id,
            Condition = c.Condition,
            ConditionLabel = string.IsNullOrWhiteSpace(c.ConditionLabel) ? c.Condition : c.ConditionLabel,
            Price = c.UsedPrice!.Value,
            OriginalPrice = c.OriginalPrice,
            Note = c.Description,
            ImageUrl = c.Images.OrderBy(i => i.Position).Select(i => i.ImageUrl).FirstOrDefault()
        }).ToList();
    }

    public async Task<ConsignmentItemDto> SubmitAsync(SubmitConsignmentDto dto, IReadOnlyCollection<UploadedImage>? images = null)
    {
        SubmissionImages.ValidateAll(images);
        var condition = AllowedConditions.Contains(dto.Condition) ? dto.Condition : "good";
        var item = new ConsignmentItem
        {
            Name = dto.Name,
            CategoryCode = dto.CategoryCode,
            Condition = condition,
            ConditionLabel = dto.ConditionLabel,
            OriginalPrice = dto.OriginalPrice,
            UsedPrice = null,
            SellerName = dto.SellerName,
            SellerContact = dto.SellerContact,
            Description = dto.Description,
            BaseProductSlug = dto.BaseProductSlug,
            Status = "PendingPricing",
            CreatedAt = DateTime.UtcNow
        };
        await _uow.Repository<ConsignmentItem>().InsertAsync(item);

        // Ảnh món đồ khách gửi kèm (R15): lưu vào uploads/consignments/{id}/ — admin xem khi định giá, ảnh đầu tiên hiện ở Chợ 2nd.
        if (images is { Count: > 0 } && _storage is not null)
        {
            var saved = new List<string>();
            try
            {
                var position = 0;
                foreach (var img in images)
                {
                    var url = await _storage.SaveImageAsync(img.Content, img.ContentType, "consignments", item.Id);
                    saved.Add(url);
                    item.Images.Add(new ConsignmentImage { ConsignmentItemId = item.Id, ImageUrl = url, Position = position++ });
                }
                await _uow.SaveChangesAsync();
            }
            catch
            {
                // Lỗi ghi file giữa chừng: dọn file đã lưu và món vừa tạo, khách gửi lại từ đầu.
                foreach (var url in saved) _storage.Delete(url);
                item.Images.Clear();
                await _uow.Repository<ConsignmentItem>().DeleteAsync(item);
                throw;
            }
        }
        return item.ToDto();
    }

    public async Task<PagedResult<ConsignmentAdminDto>> GetPagedAdminAsync(ConsignmentQueryParams query)
    {
        var q = _uow.Repository<ConsignmentItem>().Entities.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Status))
            q = q.Where(c => c.Status == query.Status);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(c => c.Name.Contains(s) || (c.SellerName != null && c.SellerName.Contains(s)));
        }
        q = q.OrderByDescending(c => c.CreatedAt);
        var total = await q.CountAsync();
        var page = query.Page < 1 ? 1 : query.Page;
        var size = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;
        var entities = await q.Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedResult<ConsignmentAdminDto>
        {
            Items = entities.Select(e => e.ToAdminDto()).ToList(),
            Page = page,
            PageSize = size,
            TotalItems = total
        };
    }

    public async Task<ConsignmentAdminDto?> GetAdminByIdAsync(int id)
    {
        var item = await _uow.Repository<ConsignmentItem>().Entities.AsNoTracking()
            .Include(c => c.Images)
            .FirstOrDefaultAsync(c => c.Id == id);
        return item?.ToAdminDto();
    }

    public async Task<ConsignmentAdminDto?> ApproveAsync(int id, decimal usedPrice, string? baseProductSlug = null)
    {
        if (usedPrice <= 0)
            throw new BusinessException("Giá bán phải lớn hơn 0.");

        var item = await _uow.Repository<ConsignmentItem>().Entities
            .Include(c => c.Images)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (item is null) return null;

        if (baseProductSlug is not null)
        {
            // Gắn món ký gửi với sản phẩm gốc → món này thành lựa chọn "Hàng cũ" trên trang chi tiết sản phẩm đó.
            var slug = baseProductSlug.Trim();
            if (slug.Length > 0 && !await _uow.Repository<CatalogProduct>().Entities.AnyAsync(p => p.Slug == slug))
                throw new BusinessException("Không tìm thấy sản phẩm gốc đã chọn.");
            item.BaseProductSlug = slug.Length > 0 ? slug : null;
        }

        item.UsedPrice = usedPrice;
        item.Status = "Selling";
        item.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync();
        return item.ToAdminDto();
    }

    public async Task<ConsignmentAdminDto?> UpdateStatusAsync(int id, string status)
    {
        var canonical = AllowedStatuses.FirstOrDefault(s => s.Equals(status, StringComparison.OrdinalIgnoreCase));
        if (canonical is null)
            throw new BusinessException("Trạng thái không hợp lệ.");

        var item = await _uow.Repository<ConsignmentItem>().Entities
            .Include(c => c.Images)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (item is null) return null;

        if (canonical == "Selling" && item.UsedPrice is null)
            throw new BusinessException("Cần định giá trước khi mở bán.");

        item.Status = canonical;
        item.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync();
        return item.ToAdminDto();
    }
}
