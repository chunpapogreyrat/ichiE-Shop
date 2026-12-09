using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IchiEShop.Services.Services;

/// <summary>
/// Chiến dịch thư quảng cáo: soạn nháp → xem trước / gửi thử → bấm gửi (chốt danh sách người đăng ký đã xác nhận).
/// Việc gửi từng thư do <see cref="MailCampaignSender"/> chạy nền làm, có giãn cách và hạn mức.
/// </summary>
public class MailCampaignService : IMailCampaignService
{
    private readonly IchiEShopDbContext _db;
    private readonly MailCampaignRenderer _renderer;
    private readonly IMailSender _mail;
    private readonly MailOptions _mailOptions;
    private readonly TimeProvider _time;
    private readonly MailCampaignSignal? _signal;
    private readonly MailCampaignRenderCache? _cache;
    private readonly ILogger<MailCampaignService> _logger;

    public MailCampaignService(IchiEShopDbContext db, MailCampaignRenderer renderer, IMailSender mail,
        ILogger<MailCampaignService> logger, IOptions<MailOptions>? mailOptions = null, TimeProvider? time = null,
        MailCampaignSignal? signal = null, MailCampaignRenderCache? cache = null)
    {
        _db = db;
        _renderer = renderer;
        _mail = mail;
        _logger = logger;
        _mailOptions = mailOptions?.Value ?? new MailOptions();
        _time = time ?? TimeProvider.System;
        _signal = signal;
        _cache = cache;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    public async Task<PagedResult<MailCampaignDto>> GetPagedAsync(MailCampaignQueryParams query)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 100);
        var q = _db.MailCampaigns.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Status)) q = q.Where(c => c.Status == query.Status);

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(c => c.Id).Skip((page - 1) * size).Take(size).ToListAsync();
        var counts = await CountsAsync(rows.Select(c => c.Id).ToList());
        return new PagedResult<MailCampaignDto>
        {
            Items = rows.Select(c => ToDto(c, counts)).ToList(),
            Page = page,
            PageSize = size,
            TotalItems = total,
        };
    }

    public async Task<MailCampaignDto?> GetByIdAsync(int id)
    {
        var c = await _db.MailCampaigns.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return null;
        var dto = ToDto(c, await CountsAsync([id]));

        var ids = dto.ProductIds;
        if (ids.Count > 0)
        {
            var products = await _db.CatalogProducts.AsNoTracking().Where(p => ids.Contains(p.Id)).ToListAsync();
            dto.Products = ids.Select(pid => products.FirstOrDefault(p => p.Id == pid)).OfType<CatalogProduct>()
                .Select(p => new MailCampaignProductDto
                {
                    Id = p.Id, Name = p.Name, Price = MailCampaignRenderer.Prices(p).Price, ImageUrl = p.PrimaryImageUrl,
                })
                .ToList();
        }
        return dto;
    }

    public async Task<MailCampaignDto> CreateAsync(SaveMailCampaignDto dto, string? userId)
    {
        await ValidateAsync(dto);
        var c = new MailCampaign { Status = MailCampaign.StatusDraft, CreatedAt = Now, CreatedBy = userId };
        Apply(c, dto);
        _db.MailCampaigns.Add(c);
        await _db.SaveChangesAsync();
        return (await GetByIdAsync(c.Id))!;
    }

    public async Task<MailCampaignDto?> UpdateAsync(int id, SaveMailCampaignDto dto)
    {
        var c = await _db.MailCampaigns.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return null;
        EnsureDraft(c, "sửa");
        await ValidateAsync(dto);
        Apply(c, dto);
        c.UpdatedAt = Now;
        await SaveAsync();
        return await GetByIdAsync(id);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var c = await _db.MailCampaigns.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return false;
        EnsureDraft(c, "xóa");   // chiến dịch đã gửi giữ lại làm nhật ký (và để tính hạn mức 3 thư/24 giờ)
        _db.MailCampaigns.Remove(c);
        await SaveAsync();
        return true;
    }

    public async Task<MailPreviewDto> PreviewAsync(SaveMailCampaignDto dto)
    {
        await ValidateAsync(dto);
        var mail = await _renderer.RenderAsync(dto, MailLayout.Url(_mailOptions, "Newsletter/Unsubscribe"));
        return new MailPreviewDto { Subject = mail.Subject, Html = MailCampaignRenderer.ToBrowserHtml(mail) };
    }

    public async Task SendTestAsync(int id, string email)
    {
        var c = await _db.MailCampaigns.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new BusinessException("Không tìm thấy chiến dịch.");
        var mail = await _renderer.RenderAsync(MailCampaignRenderer.ContentOf(c), MailLayout.Url(_mailOptions, "Newsletter/Unsubscribe"));
        try
        {
            await _mail.SendAsync(new MailContent
            {
                To = email.Trim(),
                Subject = mail.Subject + " (thư thử)",
                Html = mail.Html,
                Images = mail.Images,
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gửi thư thử chiến dịch #{Id} thất bại.", id);
            throw new BusinessException("Không gửi được thư thử — kiểm tra cấu hình máy chủ thư (SMTP) rồi thử lại.");
        }
    }

    public async Task<MailCampaignDto?> StartAsync(int id)
    {
        var c = await _db.MailCampaigns.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return null;
        EnsureDraft(c, "gửi lại");

        var subscribers = await _db.NewsletterSubscribers.AsNoTracking()
            .Where(s => s.Status == NewsletterSubscriber.StatusActive)
            .OrderBy(s => s.Id)
            .Select(s => new { s.Id, s.Email })
            .ToListAsync();
        if (subscribers.Count == 0)
            throw new BusinessException("Chưa có người nào xác nhận đăng ký nhận tin — chưa có ai để gửi.");

        var now = Now;
        c.Status = MailCampaign.StatusSending;
        c.StartedAt = now;
        c.TotalRecipients = subscribers.Count;
        foreach (var s in subscribers)
            c.Recipients.Add(new MailCampaignRecipient { SubscriberId = s.Id, Email = s.Email, Status = MailCampaignRecipient.StatusPending });
        await SaveAsync();

        _cache?.Remove(id);
        _signal?.Wake();
        _logger.LogInformation("Bắt đầu gửi chiến dịch thư quảng cáo #{Id} tới {Count} người nhận.", id, subscribers.Count);
        return await GetByIdAsync(id);
    }

    public async Task<MailCampaignDto?> CancelAsync(int id)
    {
        var c = await _db.MailCampaigns.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return null;
        if (c.Status != MailCampaign.StatusSending)
            throw new BusinessException("Chỉ dừng được chiến dịch đang gửi.");

        c.Status = MailCampaign.StatusCancelled;
        c.CompletedAt = Now;
        var waiting = await _db.MailCampaignRecipients
            .Where(r => r.CampaignId == id && r.Status == MailCampaignRecipient.StatusPending).ToListAsync();
        foreach (var r in waiting)
        {
            r.Status = MailCampaignRecipient.StatusSkipped;
            r.Error = "Đã dừng chiến dịch.";
        }
        await SaveAsync();
        _cache?.Remove(id);
        _logger.LogInformation("Đã dừng chiến dịch thư quảng cáo #{Id} ({Count} thư chưa gửi).", id, waiting.Count);
        return await GetByIdAsync(id);
    }

    // ───────────────────────── nội bộ ─────────────────────────

    private async Task ValidateAsync(SaveMailCampaignDto dto)
    {
        if (string.IsNullOrWhiteSpace(MailCampaignRenderer.StripLabel(dto.Subject ?? "")))
            throw new BusinessException("Tiêu đề thư là bắt buộc.");
        if (string.IsNullOrWhiteSpace(dto.Title))
            throw new BusinessException("Tiêu đề lớn trong thư là bắt buộc.");
        if (!MailCampaignRenderer.IsValidCtaUrl(dto.CtaUrl))
            throw new BusinessException("Liên kết nút phải là đường dẫn trong shop (bắt đầu bằng /) hoặc địa chỉ http(s).");

        var ids = (dto.ProductIds ?? new()).Where(x => x > 0).Distinct().ToList();
        if (ids.Count > NewsletterOptions.MaxProducts)
            throw new BusinessException($"Tối đa {NewsletterOptions.MaxProducts} sản phẩm trong một thư.");
        if (ids.Count > 0)
        {
            var found = await _db.CatalogProducts.AsNoTracking().Where(p => ids.Contains(p.Id) && !p.IsDeleted)
                .Select(p => p.Id).ToListAsync();
            var missing = ids.Except(found).ToList();
            if (missing.Count > 0)
                throw new BusinessException($"Không tìm thấy sản phẩm #{string.Join(", #", missing)}.");
        }
        dto.ProductIds = ids;
    }

    private static void Apply(MailCampaign c, SaveMailCampaignDto dto)
    {
        static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        c.Subject = MailCampaignRenderer.StripLabel(dto.Subject);
        c.Eyebrow = Blank(dto.Eyebrow);
        c.Title = dto.Title.Trim();
        c.Intro = Blank(dto.Intro?.Replace("\r\n", "\n"));
        c.CouponCode = Blank(dto.CouponCode)?.ToUpperInvariant();
        c.CouponNote = Blank(dto.CouponNote);
        c.CtaText = Blank(dto.CtaText);
        c.CtaUrl = Blank(dto.CtaUrl);
        c.ProductIds = dto.ProductIds.Count == 0 ? null : string.Join(',', dto.ProductIds);
    }

    private static void EnsureDraft(MailCampaign c, string action)
    {
        if (c.Status != MailCampaign.StatusDraft)
            throw new BusinessException($"Chiến dịch đã bắt đầu gửi nên không {action} được.");
    }

    private async Task SaveAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessException("Chiến dịch vừa được cập nhật ở nơi khác — tải lại trang rồi thử lại.");
        }
    }

    private async Task<Dictionary<(int CampaignId, string Status), int>> CountsAsync(List<int> ids)
    {
        if (ids.Count == 0) return new();
        var rows = await _db.MailCampaignRecipients.AsNoTracking()
            .Where(r => ids.Contains(r.CampaignId))
            .GroupBy(r => new { r.CampaignId, r.Status })
            .Select(g => new { g.Key.CampaignId, g.Key.Status, Count = g.Count() })
            .ToListAsync();
        return rows.ToDictionary(r => (r.CampaignId, r.Status), r => r.Count);
    }

    private static MailCampaignDto ToDto(MailCampaign c, Dictionary<(int, string), int> counts)
    {
        int N(string s) => counts.TryGetValue((c.Id, s), out var n) ? n : 0;
        return new MailCampaignDto
        {
            Id = c.Id,
            Subject = c.Subject,
            Eyebrow = c.Eyebrow,
            Title = c.Title,
            Intro = c.Intro,
            CouponCode = c.CouponCode,
            CouponNote = c.CouponNote,
            CtaText = c.CtaText,
            CtaUrl = c.CtaUrl,
            ProductIds = MailCampaignRenderer.ParseIds(c.ProductIds),
            Status = c.Status,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt,
            StartedAt = c.StartedAt,
            CompletedAt = c.CompletedAt,
            TotalRecipients = c.TotalRecipients,
            Sent = N(MailCampaignRecipient.StatusSent),
            Failed = N(MailCampaignRecipient.StatusFailed),
            Skipped = N(MailCampaignRecipient.StatusSkipped),
            Pending = N(MailCampaignRecipient.StatusPending) + N(MailCampaignRecipient.StatusSending),
        };
    }
}
