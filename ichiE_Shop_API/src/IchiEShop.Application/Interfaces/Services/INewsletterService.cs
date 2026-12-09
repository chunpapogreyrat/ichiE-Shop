using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

/// <summary>Đăng ký nhận tin (có xác nhận qua email), hủy nhận tin, danh sách người đăng ký.</summary>
public interface INewsletterService
{
    /// <summary>
    /// Đăng ký: tạo / cập nhật và gửi thư xác nhận. Luôn "thành công" với người gọi (không lộ email nào đã đăng ký).
    /// </summary>
    Task SubscribeAsync(string email, string source = "Footer");

    Task<NewsletterConfirmResultDto> ConfirmAsync(string token);
    Task<NewsletterSubscriptionDto?> GetSubscriptionAsync(string token);

    /// <summary>Hủy nhận tin. Trả false nếu token không đúng.</summary>
    Task<bool> UnsubscribeAsync(string token);

    Task<PagedResult<NewsletterSubscriberDto>> GetSubscribersAsync(NewsletterSubscriberQueryParams query);
    Task<bool> AdminUnsubscribeAsync(int id);
    Task<NewsletterStatsDto> GetStatsAsync();
}

/// <summary>Chiến dịch thư quảng cáo: soạn, xem trước, gửi thử, bắt đầu gửi, dừng.</summary>
public interface IMailCampaignService
{
    Task<PagedResult<MailCampaignDto>> GetPagedAsync(MailCampaignQueryParams query);
    Task<MailCampaignDto?> GetByIdAsync(int id);
    Task<MailCampaignDto> CreateAsync(SaveMailCampaignDto dto, string? userId);
    Task<MailCampaignDto?> UpdateAsync(int id, SaveMailCampaignDto dto);
    Task<bool> DeleteAsync(int id);
    Task<MailPreviewDto> PreviewAsync(SaveMailCampaignDto dto);
    Task SendTestAsync(int id, string email);

    /// <summary>Chốt danh sách người nhận (người đăng ký đã xác nhận) và chuyển sang "Đang gửi" — bộ gửi chạy nền làm tiếp.</summary>
    Task<MailCampaignDto?> StartAsync(int id);
    Task<MailCampaignDto?> CancelAsync(int id);
}
