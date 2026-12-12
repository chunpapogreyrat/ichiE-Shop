using System.Linq.Expressions;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Contracts.Notifications;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Mappings;
using IchiEShop.UserDirectory;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class ProductCommentService : IProductCommentService
{
    public const string Approved = "Approved";
    public const string Hidden = "Hidden";
    public const string ShopName = "ichiE Shop";

    /// <summary>Chặn spam theo tài khoản; MVC còn giới hạn theo IP mỗi phút (RateLimits).</summary>
    public const int MaxPerHour = 20;

    /// <summary>Cuộc trò chuyện đang hiện mà tin mới nhất là của khách → chờ shop trả lời (bộ lọc quản trị và chuông báo dùng chung).</summary>
    public static readonly Expression<Func<ProductComment, bool>> WaitingThread = c =>
        c.ParentId == null && c.Status == Approved && (c.Replies.Any(r => r.Status == Approved)
            ? !c.Replies.Where(r => r.Status == Approved).OrderByDescending(r => r.Id).First().IsShop
            : !c.IsShop);

    private readonly IUnitOfWork _uow;
    private readonly IIntegrationEvents _events;

    public ProductCommentService(IUnitOfWork uow, IIntegrationEvents events)
    {
        _uow = uow;
        _events = events;
    }

    private IQueryable<ProductComment> Comments => _uow.Repository<ProductComment>().Entities;

    public async Task<PagedResult<ProductCommentDto>> GetByProductAsync(int productId, int page, int pageSize, string? viewerId)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var roots = Comments.AsNoTracking().Where(c => c.ProductId == productId && c.ParentId == null && c.Status == Approved);
        var total = await roots.CountAsync();
        var items = await roots.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Include(c => c.Replies.Where(r => r.Status == Approved))
            .ToListAsync();

        var authors = items.Concat(items.SelectMany(c => c.Replies)).Where(c => !c.IsShop).Select(c => c.UserId).Distinct().ToList();
        var buyers = (await _uow.Repository<OrderItem>().Entities
            .Where(i => i.ProductId == productId && i.Order.OrderStatus == "Completed" && i.Order.UserId != null && authors.Contains(i.Order.UserId))
            .Select(i => i.Order.UserId!).Distinct().ToListAsync()).ToHashSet();

        ProductCommentDto Map(ProductComment c) => new()
        {
            Id = c.Id, ProductId = c.ProductId, AuthorName = c.AuthorName, Content = c.Content, IsShop = c.IsShop,
            IsBuyer = !c.IsShop && buyers.Contains(c.UserId), IsMine = viewerId is not null && c.UserId == viewerId, CreatedAt = c.CreatedAt,
            Replies = c.Replies.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).Select(Map).ToList()
        };
        return new PagedResult<ProductCommentDto> { Items = items.Select(Map).ToList(), Page = page, PageSize = pageSize, TotalItems = total };
    }

    public async Task<ProductCommentDto> CreateAsync(string userId, bool isShop, int productId, CreateProductCommentDto dto)
    {
        var content = dto.Content?.Trim() ?? string.Empty;
        if (content.Length < 2) throw new BusinessException("Nội dung bình luận quá ngắn.");
        if (!await _uow.Repository<CatalogProduct>().Entities.AnyAsync(p => p.Id == productId))
            throw new BusinessException("Sản phẩm không tồn tại.");

        int? rootId = null;
        if (dto.ParentId is int parentId)
        {
            var parent = await Comments.AsNoTracking().Include(c => c.Parent)
                .FirstOrDefaultAsync(c => c.Id == parentId && c.ProductId == productId);
            // Shop vẫn trả lời được cuộc trò chuyện đang ẩn (để lại ghi chú trước khi hiện lại); khách thì không.
            if (parent is null || (!isShop && (parent.Status != Approved || parent.Parent is { Status: not Approved })))
                throw new BusinessException("Bình luận này không còn nữa.");
            rootId = parent.ParentId ?? parent.Id;   // chỉ hai cấp: trả lời một trả lời vẫn nằm dưới bình luận gốc
        }

        var now = DateTime.UtcNow;
        if (!isShop)
        {
            var hourAgo = now.AddHours(-1);
            var recent = await Comments.AsNoTracking().Where(c => c.UserId == userId && c.CreatedAt >= hourAgo)
                .Select(c => new { c.ProductId, c.ParentId, c.Content }).ToListAsync();
            if (recent.Any(c => c.ProductId == productId && c.ParentId == rootId && c.Content == content))
                throw new BusinessException("Bạn vừa gửi bình luận này rồi.");
            if (recent.Count >= MaxPerHour)
                throw new BusinessException("Bạn đã bình luận nhiều trong một giờ qua. Nghỉ một chút rồi quay lại nhé.");
        }
        else if (rootId is not null)
        {
            // Shop bấm đúp nút gửi: câu sau trùng hệt câu shop vừa gửi thì bỏ, để khách không nhận hai thư giống nhau.
            var last = await Comments.AsNoTracking().Where(c => c.ParentId == rootId && c.Status == Approved)
                .OrderByDescending(c => c.Id).Select(c => new { c.IsShop, c.Content }).FirstOrDefaultAsync();
            if (last is { IsShop: true } && last.Content == content) throw new BusinessException("Shop vừa gửi câu trả lời này rồi.");
        }

        var user = await _uow.Repository<UserAccount>().Entities.AsNoTracking().FirstAsync(u => u.Id == userId);
        var comment = new ProductComment
        {
            ProductId = productId, ParentId = rootId, UserId = userId, IsShop = isShop,
            AuthorName = isShop ? ShopName : PublicName.Of(user), Content = content, Status = Approved, CreatedAt = now
        };
        var answered = isShop && rootId is int thread ? await QuestionsToNotifyAsync(thread, dto.ParentId!.Value, userId) : [];

        // Thư báo khách đi qua outbox: lưu cùng giao dịch với câu trả lời, consumer gửi sau nên shop không phải chờ máy chủ thư.
        await _uow.BeginTransactionAsync();
        try
        {
            await _uow.Repository<ProductComment>().InsertAsync(comment);   // cần Id cho sự kiện
            foreach (var questionId in answered)
                await _events.PublishAsync(new CommentReplyMailRequested { ReplyId = comment.Id, QuestionId = questionId, RequestedAt = now });
            await _uow.CommitTransactionAsync();
        }
        catch
        {
            await _uow.RollbackTransactionAsync();
            throw;
        }
        return new ProductCommentDto
        {
            Id = comment.Id, ProductId = productId, AuthorName = comment.AuthorName, Content = content, IsShop = isShop, IsMine = true, CreatedAt = now,
            NotifiedCustomers = answered.Count
        };
    }

    /// <summary>
    /// Những bình luận của khách mà câu trả lời mới của shop đáp lại, mỗi khách một bình luận → mỗi người một thư báo.
    /// Shop bấm "Trả lời" ở đúng một trả lời của khách thì chỉ báo người đó. Trả lời chung cuộc trò chuyện thì báo những
    /// khách đã viết sau lần shop trả lời trước; chưa ai viết gì mới (shop nhắn thêm) thì báo khách viết gần nhất.
    /// </summary>
    private async Task<List<int>> QuestionsToNotifyAsync(int rootId, int clickedId, string shopUserId)
    {
        var thread = await Comments.AsNoTracking()
            .Where(c => (c.Id == rootId || c.ParentId == rootId) && c.Status == Approved)
            .OrderByDescending(c => c.Id).Select(c => new { c.Id, c.UserId, c.IsShop }).ToListAsync();
        if (thread.All(c => c.Id != rootId)) return [];   // cuộc trò chuyện đang ẩn: khách mở ra cũng không thấy câu trả lời

        var asked = thread.Where(c => c.Id == clickedId && c.Id != rootId && !c.IsShop).ToList();
        if (asked.Count == 0) asked = thread.TakeWhile(c => !c.IsShop).ToList();
        if (asked.Count == 0) asked = thread.Where(c => !c.IsShop).Take(1).ToList();

        var userIds = asked.Select(c => c.UserId).Where(id => id != shopUserId).Distinct().ToList();
        var reachable = await _uow.Repository<UserAccount>().Entities
            .Where(u => userIds.Contains(u.Id) && u.Status == "Active" && u.Email != null && u.Email != "")
            .Select(u => u.Id).ToListAsync();
        return asked.Where(c => reachable.Contains(c.UserId)).DistinctBy(c => c.UserId).Select(c => c.Id).ToList();
    }

    public async Task<bool> DeleteOwnAsync(string userId, int productId, int id)
    {
        var comment = await Comments.Include(c => c.Replies).FirstOrDefaultAsync(c => c.Id == id && c.ProductId == productId && c.UserId == userId);
        if (comment is null) return false;
        var repo = _uow.Repository<ProductComment>();
        foreach (var reply in comment.Replies.ToList()) await repo.DeleteAsync(reply, saveChanges: false);
        await repo.DeleteAsync(comment, saveChanges: false);
        await _uow.SaveChangesAsync();
        return true;
    }

    // ---- Quản trị ----

    public async Task<PagedResult<ProductCommentAdminDto>> GetPagedAdminAsync(ProductCommentQueryParams query)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var q = Comments.AsNoTracking().Where(c => c.ParentId == null);

        if (query.Filter == "hidden")
            q = q.Where(c => c.Status == Hidden || c.Replies.Any(r => r.Status == Hidden));
        else if (query.Filter == "waiting")
            q = q.Where(WaitingThread);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            var productIds = _uow.Repository<CatalogProduct>().Entities.IgnoreQueryFilters().Where(p => p.Name.Contains(term)).Select(p => p.Id);
            q = q.Where(c => c.Content.Contains(term) || c.AuthorName.Contains(term) || productIds.Contains(c.ProductId)
                             || c.Replies.Any(r => r.Content.Contains(term) || r.AuthorName.Contains(term)));
        }

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
            .Skip((page - 1) * size).Take(size).Include(c => c.Replies).ToListAsync();
        var ids = items.Select(c => c.ProductId).Distinct().ToList();
        var names = await _uow.Repository<CatalogProduct>().Entities.IgnoreQueryFilters().AsNoTracking()
            .Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Name);

        ProductCommentAdminDto Map(ProductComment c) => new()
        {
            Id = c.Id, ProductId = c.ProductId, ProductName = names.GetValueOrDefault(c.ProductId, "Sản phẩm #" + c.ProductId),
            AuthorName = c.AuthorName, Content = c.Content, IsShop = c.IsShop, Status = c.Status, CreatedAt = c.CreatedAt,
            Waiting = c.ParentId is null && c.Status == Approved && !(c.Replies.Where(r => r.Status == Approved).MaxBy(r => r.Id) ?? c).IsShop,
            Replies = c.Replies.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).Select(Map).ToList()
        };
        return new PagedResult<ProductCommentAdminDto> { Items = items.Select(Map).ToList(), Page = page, PageSize = size, TotalItems = total };
    }

    public async Task<bool> SetStatusAsync(int id, string status)
    {
        if (status is not (Approved or Hidden)) throw new BusinessException("Trạng thái bình luận không hợp lệ.");
        var comment = await Comments.FirstOrDefaultAsync(c => c.Id == id);
        if (comment is null) return false;
        comment.Status = status;
        await _uow.SaveChangesAsync();
        return true;
    }
}
