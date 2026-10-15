using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

/// <summary>Banner trang chủ (Sprint B5, ĐATN FR-07 phần banner) — trước đây slider trang chủ là 7 ảnh gắn cứng
/// trong Razor, không đọc từ DB dù bảng <c>Banners</c> đã có sẵn 4 dòng dữ liệu thật.</summary>
public class BannerService : IBannerService
{
    private readonly IUnitOfWork _uow;
    private readonly IFileStorage _storage;

    public BannerService(IUnitOfWork uow, IFileStorage storage)
    {
        _uow = uow;
        _storage = storage;
    }

    private IRepository<Banner> Repo => _uow.Repository<Banner>();

    public async Task<IReadOnlyList<BannerDto>> GetActiveAsync()
    {
        var list = await Repo.Entities.AsNoTracking()
            .Where(b => b.IsActive)
            .OrderBy(b => b.Position).ThenBy(b => b.Id)
            .ToListAsync();
        return list.Select(b => b.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<BannerDto>> GetAllAsync()
    {
        var list = await Repo.Entities.AsNoTracking()
            .OrderBy(b => b.Position).ThenBy(b => b.Id)
            .ToListAsync();
        return list.Select(b => b.ToDto()).ToList();
    }

    public async Task<BannerDto?> GetByIdAsync(int id)
    {
        var b = await Repo.Entities.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return b?.ToDto();
    }

    public async Task<BannerDto> CreateAsync(Stream content, string contentType, string? alt, string? linkUrl, int position, bool isActive)
    {
        ImageUploadPolicy.Validate(contentType, content.Length);
        ImageUploadPolicy.ValidateContent(content, contentType);
        var link = CleanLink(linkUrl);

        // Banner chỉ có 1 ảnh (khác sản phẩm — không phải gallery) nên tạo trước để có Id làm ownerId cho thư mục lưu ảnh,
        // xong mới gán ImageUrl thật — trong suốt với phía gọi API (vẫn là một lần gọi POST duy nhất).
        var entity = new Banner { ImageUrl = string.Empty, Alt = Clean(alt), LinkUrl = link, Position = position, IsActive = isActive };
        await Repo.InsertAsync(entity);

        try
        {
            entity.ImageUrl = await _storage.SaveImageAsync(content, contentType, "banners", entity.Id);
        }
        catch
        {
            await Repo.DeleteAsync(entity);   // lưu file lỗi → không để lại banner không có ảnh
            throw;
        }
        await Repo.UpdateAsync(entity);

        return entity.ToDto();
    }

    public async Task<BannerDto?> UpdateAsync(int id, string? alt, string? linkUrl, int position, bool isActive, Stream? newContent, string? newContentType)
    {
        var entity = await Repo.Entities.FirstOrDefaultAsync(b => b.Id == id);
        if (entity is null) return null;

        entity.Alt = Clean(alt);
        entity.LinkUrl = CleanLink(linkUrl);
        entity.Position = position;
        entity.IsActive = isActive;

        if (newContent is not null)
        {
            ImageUploadPolicy.Validate(newContentType, newContent.Length);
            ImageUploadPolicy.ValidateContent(newContent, newContentType!);
            var oldUrl = entity.ImageUrl;
            entity.ImageUrl = await _storage.SaveImageAsync(newContent, newContentType!, "banners", entity.Id);
            _storage.Delete(oldUrl);
        }

        await Repo.UpdateAsync(entity);
        return entity.ToDto();
    }

    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    private static string? CleanLink(string? link)
    {
        if (!BannerLinks.IsAllowed(link))
            throw new BusinessException("Liên kết chỉ nhận đường dẫn trong shop (bắt đầu bằng dấu /) hoặc http(s)://.");
        return Clean(link);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await Repo.Entities.FirstOrDefaultAsync(b => b.Id == id);
        if (entity is null) return false;

        await Repo.DeleteAsync(entity);
        _storage.Delete(entity.ImageUrl);
        return true;
    }
}
