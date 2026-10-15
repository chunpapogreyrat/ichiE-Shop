using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Mappings;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class BlogService : IBlogService
{
    private static readonly string[] AllowedStatuses = { "Draft", "Pending", "Published", "Rejected" };

    private readonly IUnitOfWork _uow;
    private readonly IFileStorage? _storage;

    public BlogService(IUnitOfWork uow, IFileStorage? storage = null)
    {
        _uow = uow;
        _storage = storage;
    }

    public async Task<IReadOnlyList<BlogCategoryDto>> GetCategoriesAsync()
    {
        var list = await _uow.Repository<BlogCategory>().Entities.AsNoTracking()
            .OrderBy(c => c.Id).ToListAsync();
        return list.Select(c => c.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<BlogPostDto>> GetPublishedAsync(string? categorySlug)
    {
        var q = _uow.Repository<BlogPost>().Entities.AsNoTracking().Where(p => p.Status == "Published");
        if (!string.IsNullOrWhiteSpace(categorySlug))
        {
            var catId = await _uow.Repository<BlogCategory>().Entities.AsNoTracking()
                .Where(c => c.Slug == categorySlug).Select(c => (int?)c.Id).FirstOrDefaultAsync();
            if (catId is null) return new List<BlogPostDto>();
            q = q.Where(p => p.BlogCategoryId == catId);
        }
        var list = await q.OrderByDescending(p => p.PublishedAt).ThenByDescending(p => p.Id).ToListAsync();
        return list.Select(p => p.ToCardDto()).ToList();
    }

    public async Task<BlogPostDetailDto?> GetBySlugAsync(string slug)
    {
        var post = await _uow.Repository<BlogPost>().Entities
            .FirstOrDefaultAsync(p => p.Slug == slug && p.Status == "Published");
        if (post is null) return null;
        post.ViewCount += 1;
        await _uow.SaveChangesAsync();
        return post.ToDetailDto();
    }

    public async Task<BlogPostDto> SubmitAsync(SubmitBlogPostDto dto, IReadOnlyCollection<UploadedImage>? images = null)
    {
        SubmissionImages.ValidateAll(images);
        var catExists = await _uow.Repository<BlogCategory>().Entities.AnyAsync(c => c.Id == dto.BlogCategoryId);
        if (!catExists) throw new BusinessException("Chủ đề blog không hợp lệ.");

        var post = new BlogPost
        {
            BlogCategoryId = dto.BlogCategoryId,
            Title = dto.Title,
            Slug = "cd-" + Guid.NewGuid().ToString("N").Substring(0, 10),
            Excerpt = dto.Excerpt,
            Content = dto.Content,
            Thumbnail = null,   // khách không tự đặt URL ảnh bìa (tránh ảnh ngoài/theo dõi) — lấy từ ảnh tải lên bên dưới
            AuthorName = dto.SubmitterName,
            Source = "Community",
            Status = "Pending",
            ReadMinutes = 3,
            SubmitterName = dto.SubmitterName,
            SubmitterContact = dto.SubmitterContact,
            CreatedAt = DateTime.UtcNow
        };
        await _uow.Repository<BlogPost>().InsertAsync(post);

        // Ảnh khách gửi kèm (R15): lưu vào uploads/blog/{id}/, ảnh đầu tiên làm ảnh bìa nếu khách chưa có ảnh bìa.
        if (images is { Count: > 0 } && _storage is not null)
        {
            var saved = new List<string>();
            try
            {
                var position = 0;
                foreach (var img in images)
                {
                    var url = await _storage.SaveImageAsync(img.Content, img.ContentType, "blog", post.Id);
                    saved.Add(url);
                    post.Images.Add(new BlogPostImage { BlogPostId = post.Id, ImageUrl = url, Position = position++ });
                }
                post.Thumbnail ??= post.Images.First().ImageUrl;
                await _uow.SaveChangesAsync();
            }
            catch
            {
                // Lỗi ghi file giữa chừng: dọn file đã lưu và bài vừa tạo, khách gửi lại từ đầu.
                foreach (var url in saved) _storage.Delete(url);
                post.Images.Clear();
                await _uow.Repository<BlogPost>().DeleteAsync(post);
                throw;
            }
        }
        return post.ToCardDto();
    }

    public async Task<PagedResult<BlogAdminListDto>> GetPagedAdminAsync(BlogQueryParams query)
    {
        var q = _uow.Repository<BlogPost>().Entities.AsNoTracking().Include(p => p.Category).AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Status))
            q = q.Where(p => p.Status == query.Status);
        if (!string.IsNullOrWhiteSpace(query.Source))
            q = q.Where(p => p.Source == query.Source);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(p => p.Title.Contains(s));
        }
        q = q.OrderByDescending(p => p.CreatedAt);
        var total = await q.CountAsync();
        var page = query.Page < 1 ? 1 : query.Page;
        var size = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;
        var entities = await q.Skip((page - 1) * size).Take(size).ToListAsync();
        var items = entities.Select(p => p.ToAdminListDto()).ToList();
        return new PagedResult<BlogAdminListDto>
        {
            Items = items,
            TotalItems = total,
            Page = page,
            PageSize = size
        };
    }

    public async Task<BlogAdminDetailDto?> GetAdminByIdAsync(int id)
    {
        var post = await _uow.Repository<BlogPost>().Entities.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id);
        return post?.ToAdminDetailDto(); // KHÔNG tăng ViewCount
    }

    public async Task<BlogAdminDetailDto?> UpdateStatusAsync(int id, string status)
    {
        var canonical = AllowedStatuses.FirstOrDefault(s => s.Equals(status, StringComparison.OrdinalIgnoreCase));
        if (canonical is null)
            throw new BusinessException("Trạng thái không hợp lệ.");

        var post = await _uow.Repository<BlogPost>().Entities
            .Include(p => p.Category)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id); // tracked
        if (post is null) return null;

        post.Status = canonical;
        if (canonical == "Published" && post.PublishedAt is null)
            post.PublishedAt = DateTime.UtcNow;
        post.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync();
        return post.ToAdminDetailDto();
    }
}
