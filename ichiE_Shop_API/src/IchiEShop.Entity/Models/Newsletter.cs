namespace IchiEShop.Entity.Models;

/// <summary>
/// Một địa chỉ đăng ký nhận thư quảng cáo. Theo Nghị định 91/2020 chỉ gửi khi người nhận <b>đồng ý trước</b> →
/// đăng ký xong ở trạng thái <see cref="StatusPending"/>, bấm liên kết xác nhận trong thư mới thành <see cref="StatusActive"/>
/// (chặn việc người khác đăng ký hộ địa chỉ của mình). Hủy nhận tin bất cứ lúc nào bằng liên kết trong mọi thư.
/// </summary>
public class NewsletterSubscriber
{
    public const string StatusPending = "Pending";
    public const string StatusActive = "Active";
    public const string StatusUnsubscribed = "Unsubscribed";

    public int Id { get; set; }
    public string Email { get; set; } = null!;
    public string Status { get; set; } = StatusPending;

    /// <summary>Nơi đăng ký: Footer (form chân trang) …</summary>
    public string Source { get; set; } = "Footer";

    /// <summary>Chuỗi ngẫu nhiên trong liên kết xác nhận / hủy nhận tin (không đoán được, không lộ email).</summary>
    public string Token { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public DateTime? ConfirmSentAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? UnsubscribedAt { get; set; }
}

/// <summary>Một chiến dịch thư quảng cáo: nội dung (dựng bằng mẫu PromoMailTemplate) + tiến trình gửi.</summary>
public class MailCampaign
{
    public const string StatusDraft = "Draft";
    public const string StatusSending = "Sending";
    public const string StatusCompleted = "Completed";
    public const string StatusCancelled = "Cancelled";

    public int Id { get; set; }

    /// <summary>Tiêu đề thư, KHÔNG gồm nhãn "[QC]" — hệ thống tự thêm khi gửi (Nghị định 91/2020).</summary>
    public string Subject { get; set; } = null!;
    public string? Eyebrow { get; set; }
    public string Title { get; set; } = null!;
    public string? Intro { get; set; }
    public string? CouponCode { get; set; }
    public string? CouponNote { get; set; }
    public string? CtaText { get; set; }
    public string? CtaUrl { get; set; }

    /// <summary>Id sản phẩm hiện trong thư, theo thứ tự, ngăn bởi dấu phẩy (tối đa 6).</summary>
    public string? ProductIds { get; set; }

    public string Status { get; set; } = StatusDraft;
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    /// <summary>Số người nhận chốt lúc bấm gửi (người đăng ký đang hoạt động tại thời điểm đó).</summary>
    public int TotalRecipients { get; set; }

    public byte[] RowVersion { get; set; } = null!;
    public ICollection<MailCampaignRecipient> Recipients { get; set; } = new List<MailCampaignRecipient>();
}

/// <summary>
/// Một người nhận của chiến dịch — cũng là nhật ký gửi. Bộ gửi chạy nền "giành" từng dòng Pending → Sending
/// (cột <see cref="Status"/> là concurrency token) nên chạy nhiều bản Core cũng không gửi trùng; tắt máy giữa chừng thì
/// gửi tiếp phần còn lại.
/// </summary>
public class MailCampaignRecipient
{
    public const string StatusPending = "Pending";
    public const string StatusSending = "Sending";
    public const string StatusSent = "Sent";
    public const string StatusFailed = "Failed";
    public const string StatusSkipped = "Skipped";

    public long Id { get; set; }
    public int CampaignId { get; set; }
    public int SubscriberId { get; set; }
    public string Email { get; set; } = null!;
    public string Status { get; set; } = StatusPending;
    public int Attempts { get; set; }

    /// <summary>Chưa tới giờ này thì chưa gửi (thử lại sau lỗi, hoặc chờ vì người nhận đã đủ 3 thư/24 giờ).</summary>
    public DateTime? NextAttemptAt { get; set; }
    public DateTime? ClaimedAt { get; set; }
    public DateTime? SentAt { get; set; }
    public string? Error { get; set; }

    public MailCampaign Campaign { get; set; } = null!;
    public NewsletterSubscriber Subscriber { get; set; } = null!;
}
