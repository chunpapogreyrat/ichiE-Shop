using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Application.DTOs;

// ───────────────────────── Đăng ký / xác nhận / hủy nhận tin (công khai) ─────────────────────────

public class SubscribeNewsletterDto
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email không quá 150 ký tự.")]
    public string Email { get; set; } = null!;
}

public class NewsletterTokenDto
{
    [Required]
    [StringLength(64)]
    public string Token { get; set; } = null!;
}

/// <summary>Kết quả xác nhận: <c>Confirmed</c>, <c>AlreadyActive</c>, <c>Unsubscribed</c> (liên kết cũ, đã hủy sau đó) hoặc <c>Invalid</c>.</summary>
public class NewsletterConfirmResultDto
{
    public const string Confirmed = "Confirmed";
    public const string AlreadyActive = "AlreadyActive";
    public const string Unsubscribed = "Unsubscribed";
    public const string Invalid = "Invalid";

    public string Result { get; set; } = Invalid;
}

/// <summary>Thông tin hiện trên trang xác nhận / hủy nhận tin — email đã che bớt.</summary>
public class NewsletterSubscriptionDto
{
    public string MaskedEmail { get; set; } = null!;
    public string Status { get; set; } = null!;
}

// ───────────────────────── Quản trị ─────────────────────────

public class NewsletterSubscriberDto
{
    public int Id { get; set; }
    public string Email { get; set; } = null!;
    public string Status { get; set; } = null!;
    public string Source { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? UnsubscribedAt { get; set; }
}

public class NewsletterSubscriberQueryParams
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Status { get; set; }
    public string? Search { get; set; }
}

public class NewsletterStatsDto
{
    public int Active { get; set; }
    public int Pending { get; set; }
    public int Unsubscribed { get; set; }

    /// <summary>Số thư quảng cáo đã gửi trong 24 giờ qua / hạn mức.</summary>
    public int SentLast24h { get; set; }
    public int DailyLimit { get; set; }
    public string SubjectLabel { get; set; } = "[QC]";
}

public class MailCampaignDto
{
    public int Id { get; set; }
    public string Subject { get; set; } = null!;
    public string? Eyebrow { get; set; }
    public string Title { get; set; } = null!;
    public string? Intro { get; set; }
    public string? CouponCode { get; set; }
    public string? CouponNote { get; set; }
    public string? CtaText { get; set; }
    public string? CtaUrl { get; set; }
    public List<int> ProductIds { get; set; } = new();

    /// <summary>Sản phẩm đã chọn (tên, giá, ảnh) để trang soạn thư hiện lại.</summary>
    public List<MailCampaignProductDto> Products { get; set; } = new();
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int TotalRecipients { get; set; }
    public int Sent { get; set; }
    public int Failed { get; set; }
    public int Skipped { get; set; }

    /// <summary>Chưa gửi (gồm cả đang chờ thử lại / chờ vì người nhận đã đủ 3 thư trong 24 giờ).</summary>
    public int Pending { get; set; }
}

public class MailCampaignProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public decimal Price { get; set; }
    public string? ImageUrl { get; set; }
}

public class SaveMailCampaignDto
{
    [Required(ErrorMessage = "Tiêu đề thư là bắt buộc.")]
    [StringLength(190, ErrorMessage = "Tiêu đề thư không quá 190 ký tự.")]
    public string Subject { get; set; } = null!;

    [StringLength(60, ErrorMessage = "Nhãn chiến dịch không quá 60 ký tự.")]
    public string? Eyebrow { get; set; }

    [Required(ErrorMessage = "Tiêu đề lớn trong thư là bắt buộc.")]
    [StringLength(200, ErrorMessage = "Tiêu đề lớn không quá 200 ký tự.")]
    public string Title { get; set; } = null!;

    [StringLength(1000, ErrorMessage = "Đoạn giới thiệu không quá 1000 ký tự.")]
    public string? Intro { get; set; }

    [StringLength(50, ErrorMessage = "Mã ưu đãi không quá 50 ký tự.")]
    public string? CouponCode { get; set; }

    [StringLength(200, ErrorMessage = "Điều kiện mã ưu đãi không quá 200 ký tự.")]
    public string? CouponNote { get; set; }

    [StringLength(60, ErrorMessage = "Chữ trên nút không quá 60 ký tự.")]
    public string? CtaText { get; set; }

    [StringLength(500, ErrorMessage = "Liên kết nút không quá 500 ký tự.")]
    public string? CtaUrl { get; set; }

    public List<int> ProductIds { get; set; } = new();
}

public class MailCampaignQueryParams
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Status { get; set; }
}

public class TestMailCampaignDto
{
    [Required(ErrorMessage = "Nhập email nhận thư thử.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = null!;
}

public class MailPreviewDto
{
    public string Subject { get; set; } = null!;

    /// <summary>HTML thư, ảnh đã đổi thành data URI để xem ngay trong trình duyệt.</summary>
    public string Html { get; set; } = null!;
}
