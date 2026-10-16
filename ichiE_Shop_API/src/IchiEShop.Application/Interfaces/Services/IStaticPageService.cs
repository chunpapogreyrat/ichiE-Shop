using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

/// <summary>Trang tĩnh: chính sách, điều khoản, hướng dẫn (CNPM FR-12).</summary>
public interface IStaticPageService
{
    /// <summary>Trang đang bật, theo <c>Position</c> — công khai (chân trang, danh sách liên quan). Không kèm nội dung.</summary>
    Task<IReadOnlyList<StaticPageDto>> GetPublishedAsync();

    /// <summary>Trang đang bật theo slug — công khai; trang tắt trả null (404).</summary>
    Task<StaticPageDto?> GetPublishedBySlugAsync(string slug);

    /// <summary>Toàn bộ trang kể cả đang tắt — quản trị. Không kèm nội dung.</summary>
    Task<IReadOnlyList<StaticPageDto>> GetAllAsync();

    Task<StaticPageDto?> GetByIdAsync(int id);
    Task<StaticPageDto> CreateAsync(SaveStaticPageDto dto, string? actor);
    Task<StaticPageDto?> UpdateAsync(int id, SaveStaticPageDto dto, string? actor);
    Task<bool> DeleteAsync(int id);
}
