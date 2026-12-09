namespace IchiEShop.Application.Common;

/// <summary>
/// Cấu hình gửi thư quảng cáo (mục <c>Newsletter</c> trong appsettings). Mặc định bám Nghị định 91/2020 về chống thư rác
/// và hạn mức của Gmail cá nhân (~500 thư/ngày, tính cả thư đơn hàng).
/// </summary>
public class NewsletterOptions
{
    public const string Section = "Newsletter";

    /// <summary>Nhãn bắt buộc ở ĐẦU tiêu đề thư quảng cáo — "[QC]" hoặc "[AD]" (NĐ 91/2020).</summary>
    public string SubjectLabel { get; set; } = "[QC]";

    /// <summary>Tổng số thư quảng cáo tối đa trong 24 giờ (chừa hạn mức cho thư đơn hàng, mã OTP).</summary>
    public int DailyLimit { get; set; } = 300;

    /// <summary>Tối đa số thư quảng cáo tới MỘT địa chỉ trong 24 giờ (NĐ 91/2020: không quá 3).</summary>
    public int MaxPerSubscriberPerDay { get; set; } = 3;

    /// <summary>Nghỉ giữa hai thư (ms) — gửi dồn dập dễ bị máy chủ thư chặn hoặc coi là thư rác.</summary>
    public int SendIntervalMs { get; set; } = 1500;

    /// <summary>Số lần thử gửi một thư trước khi đánh dấu lỗi.</summary>
    public int MaxAttempts { get; set; } = 3;

    /// <summary>Gửi lại thư xác nhận đăng ký cho cùng địa chỉ không sớm hơn khoảng này.</summary>
    public int ConfirmResendMinutes { get; set; } = 10;

    /// <summary>Tổng thư xác nhận đăng ký tối đa mỗi giờ — chặn kẻ xấu lợi dụng form để đốt hạn mức gửi thư.</summary>
    public int ConfirmPerHourLimit { get; set; } = 60;

    /// <summary>Tắt bộ gửi chạy nền (test tích hợp tự gọi bộ gửi).</summary>
    public bool WorkerEnabled { get; set; } = true;

    /// <summary>Số sản phẩm tối đa trong một thư.</summary>
    public const int MaxProducts = 6;
}
