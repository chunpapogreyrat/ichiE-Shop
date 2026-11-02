namespace IchiEShop.Identity.Infrastructure.Mail;

/// <summary>
/// Cấu hình gửi thư (mục <c>Email</c> trong appsettings). <b>Mật khẩu KHÔNG để trong appsettings</b> — đặt ở user-secrets
/// khi chạy máy mình (<c>dotnet user-secrets set "Email:Smtp:Password" "..."</c>) hoặc biến môi trường
/// <c>Email__Smtp__Password</c> khi triển khai.
/// </summary>
public class MailOptions
{
    public const string SectionName = "Email";

    /// <summary>Thư mục ghi thư giả lập khi chưa khai báo máy chủ SMTP.</summary>
    public string OutboxPath { get; set; } = "mail-outbox";

    /// <summary>Người gửi hiện trên thư, dạng <c>Tên &lt;địa-chỉ&gt;</c> hoặc chỉ địa chỉ.</summary>
    public string From { get; set; } = "ichiE Shop <no-reply@ichie.vn>";

    public SmtpOptions Smtp { get; set; } = new();
}

public class SmtpOptions
{
    /// <summary>Để TRỐNG thì hệ thống ghi thư ra file thay vì gửi thật (tiện chạy máy mình và chấm đồ án).</summary>
    public string? Host { get; set; }

    public int Port { get; set; } = 587;

    /// <summary>Tài khoản đăng nhập máy chủ thư. Để trống nếu máy chủ không yêu cầu (ví dụ máy chủ thư thử trong Docker).</summary>
    public string? User { get; set; }

    public string? Password { get; set; }

    /// <summary>
    /// <c>Auto</c> (mặc định): cổng 465 dùng SSL ngay, cổng khác dùng STARTTLS nếu máy chủ hỗ trợ — chạy được với cả
    /// Gmail lẫn máy chủ thư thử không mã hóa. Đặt tay: <c>None</c>, <c>StartTls</c>, <c>SslOnConnect</c>.
    /// </summary>
    public string Security { get; set; } = "Auto";

    public int TimeoutSeconds { get; set; } = 20;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);
}
