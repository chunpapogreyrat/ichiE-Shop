namespace IchiEShop.Mail;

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

    /// <summary>Địa chỉ website khách mở được — dùng cho nút và liên kết trong thư.</summary>
    public string SiteUrl { get; set; } = "http://localhost:5200";

    /// <summary>
    /// Nơi máy chủ tải ảnh sản phẩm dạng đường dẫn tương đối (<c>assets/images/…</c>) để gắn vào thư. Để trống = <see cref="SiteUrl"/>.
    /// Trong Docker là địa chỉ nội bộ của MVC (<c>http://mvc:8080</c>) vì container không gọi được <c>localhost</c> của máy.
    /// </summary>
    public string? AssetBaseUrl { get; set; }

    /// <summary>
    /// Nơi tải ảnh admin đã tải lên (URL tuyệt đối có đường dẫn <c>/uploads/…</c>). Để trống = dùng nguyên URL.
    /// Trong Docker là Gateway nội bộ (<c>http://gateway:8080</c>).
    /// </summary>
    public string? UploadBaseUrl { get; set; }

    /// <summary>
    /// <c>true</c> (mặc định): tải ảnh sản phẩm về và gắn thẳng vào thư — hiện được cả khi website chỉ chạy trên máy mình.
    /// <c>false</c>: thư chỉ chứa liên kết ảnh trên <see cref="SiteUrl"/> (thư nhẹ hơn, dùng khi website đã có tên miền).
    /// </summary>
    public bool EmbedImages { get; set; } = true;

    /// <summary>Đường dây nóng in ở cuối thư. Để trống thì không in.</summary>
    public string? Hotline { get; set; } = "1900 1234";

    /// <summary>Email hỗ trợ in ở cuối thư. Để trống = địa chỉ trong <see cref="From"/> (khách trả lời thư cũng tới đó).</summary>
    public string? SupportEmail { get; set; }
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
