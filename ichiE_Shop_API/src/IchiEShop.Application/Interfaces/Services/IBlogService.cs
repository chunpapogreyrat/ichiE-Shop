using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;

namespace IchiEShop.Application.Interfaces.Services;

public interface IBlogService
{
    Task<IReadOnlyList<BlogCategoryDto>> GetCategoriesAsync();
    Task<IReadOnlyList<BlogPostDto>> GetPublishedAsync(string? categorySlug);
    Task<BlogPostDetailDto?> GetBySlugAsync(string slug);
    Task<BlogPostDto> SubmitAsync(SubmitBlogPostDto dto, IReadOnlyCollection<IchiEShop.Application.Common.UploadedImage>? images = null);

    Task<PagedResult<BlogAdminListDto>> GetPagedAdminAsync(BlogQueryParams query);
    Task<BlogAdminDetailDto?> GetAdminByIdAsync(int id);
    Task<BlogAdminDetailDto?> UpdateStatusAsync(int id, string status);
}
