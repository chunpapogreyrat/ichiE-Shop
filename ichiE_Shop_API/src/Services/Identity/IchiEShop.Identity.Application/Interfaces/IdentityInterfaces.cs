using IchiEShop.Mail;
using IchiEShop.Identity.Application.DTOs;
using IchiEShop.Identity.Domain;

namespace IchiEShop.Identity.Application.Interfaces;

public interface ITokenService
{
    /// <summary>JWT ký RS256 bằng khóa riêng của Identity; service khác kiểm bằng khóa công khai (JWKS).</summary>
    (string token, DateTime expiresAt) CreateToken(AppUser user, IEnumerable<string> roles);
}

public interface IAccountRecoveryService
{
    /// <summary>
    /// Gửi email chứa mã OTP 6 số để đặt lại mật khẩu. KHÔNG bao giờ báo email có tồn tại hay không (chống dò tài khoản):
    /// email lạ, tài khoản bị khóa, hoặc vừa gửi cách đây chưa lâu đều im lặng trả về bình thường.
    /// </summary>
    Task RequestPasswordResetAsync(string email);

    /// <summary>Đặt mật khẩu mới bằng mã OTP trong email. Sai/hết hạn/đã dùng → <see cref="BusinessException"/>.</summary>
    Task ResetPasswordAsync(ResetPasswordDto dto);
}

/// <summary>Thông tin lấy từ ID token Google (đã kiểm chữ ký, người phát, hạn và client ID).</summary>
/// <param name="Subject">Mã tài khoản Google (<c>sub</c>) — cố định suốt đời tài khoản, dùng làm khóa liên kết.</param>
public sealed record GoogleIdentity(string Subject, string Email, bool EmailVerified, string? Name, string? PictureUrl = null);

public interface IGoogleTokenValidator
{
    /// <summary>Đã cấu hình Client ID (<c>Google:ClientId</c>) chưa — chưa thì tắt đăng nhập Google.</summary>
    bool Enabled { get; }

    /// <summary>Kiểm ID token Google gửi cho trình duyệt. Không hợp lệ / hết hạn / sai client → <c>null</c>.</summary>
    Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken ct = default);
}

/// <summary>Thông tin lấy từ Facebook bằng access token (đã kiểm token thuộc đúng ứng dụng Facebook của shop).</summary>
/// <param name="Subject">Mã người dùng Facebook theo ứng dụng (app-scoped ID) — cố định với ứng dụng của shop, dùng làm khóa liên kết.</param>
/// <param name="Email">Email chính đã xác nhận trên Facebook; <c>null</c> khi tài khoản Facebook chỉ có số điện thoại hoặc khách không cho quyền email.</param>
/// <param name="EmailGranted">
/// Khách có cho quyền <c>email</c> không (đọc từ <c>/me/permissions</c> khi Facebook không trả email). <c>true</c> mà vẫn
/// không có email = xin lại quyền cũng vô ích. Chỉ để chẩn đoán trong nhật ký; cả hai trường hợp trang đều hỏi khách nhập email.
/// </param>
public sealed record FacebookIdentity(string Subject, string? Email, string? Name, bool EmailGranted = true, string? PictureUrl = null);

public interface IFacebookTokenValidator
{
    /// <summary>Đã cấu hình App ID (<c>Facebook:AppId</c>) chưa — chưa thì tắt đăng nhập Facebook.</summary>
    bool Enabled { get; }

    /// <summary>Kiểm access token Facebook trả cho trình duyệt. Không hợp lệ / hết hạn / của ứng dụng khác → <c>null</c>.</summary>
    Task<FacebookIdentity?> ValidateAsync(string accessToken, CancellationToken ct = default);
}

/// <summary>
/// Đăng nhập / đăng ký bằng tài khoản ngoài (Google, Facebook): tìm tài khoản đã liên kết, tạo tài khoản mới, hoặc liên kết
/// với tài khoản cũ (bắt nhập mật khẩu).
/// </summary>
public interface IExternalSignInService
{
    Task<ExternalSignInResult> GoogleAsync(GoogleLoginDto dto);
    Task<ExternalSignInResult> FacebookAsync(FacebookLoginDto dto);
}

/// <summary>Xác nhận email khách tự nhập (khi Facebook không trả email) bằng mã 6 số gửi vào hộp thư đó.</summary>
public interface IExternalEmailOtpService
{
    /// <summary>Gửi mã cho đúng cặp tài khoản ngoài + email. Vượt giới hạn / gửi lỗi → <see cref="BusinessException"/>.</summary>
    Task SendAsync(string provider, string subject, string email);

    /// <summary>Mã sai / hết hạn / nhập sai quá nhiều → <see cref="BusinessException"/>. Mã đúng vẫn giữ tới khi <see cref="Consume"/>.</summary>
    void Verify(string provider, string subject, string email, string code);

    /// <summary>Hủy mã sau khi đăng nhập xong (mỗi mã chỉ dùng cho một lần đăng nhập).</summary>
    void Consume(string provider, string subject, string email);
}

/// <summary>Ảnh đại diện của tài khoản.</summary>
public interface IAvatarService
{
    /// <summary>Đặt ảnh mới (JPG/PNG/WebP), xóa file ảnh cũ. Ảnh không hợp lệ → <see cref="BusinessException"/>.</summary>
    Task SetAsync(AppUser user, byte[] image);

    /// <summary>Xóa ảnh theo ý khách — các lần đăng nhập Google/Facebook sau không tự lấy lại.</summary>
    Task RemoveAsync(AppUser user);

    /// <summary>Lấy ảnh từ Google/Facebook nếu tài khoản chưa từng có ảnh. Không bao giờ ném lỗi (không chặn đăng nhập).</summary>
    Task ImportAsync(AppUser user, string? pictureUrl, string provider);
}

/// <summary>Nơi cất file ảnh đại diện.</summary>
public interface IAvatarStore
{
    /// <returns>URL công khai của ảnh.</returns>
    Task<string> SaveAsync(byte[] image, string extension);
    void Delete(string? url);
}

public interface IExternalAvatarDownloader
{
    /// <returns>Nội dung ảnh; <c>null</c> khi địa chỉ không thuộc Google/Facebook, tải lỗi hoặc lớn hơn <paramref name="maxBytes"/>.</returns>
    Task<byte[]?> DownloadAsync(string url, int maxBytes, CancellationToken ct = default);
}

/// <param name="Status">Một trong <see cref="ExternalLoginStatuses"/>.</param>
/// <param name="User">Tài khoản đăng nhập vào; <c>null</c> khi còn chờ nhập mật khẩu để liên kết hoặc thiếu email.</param>
/// <param name="Email">Email từ Google/Facebook (của chính người vừa đăng nhập); <c>null</c> khi Facebook không trả email.</param>
public sealed record ExternalSignInResult(string Status, AppUser? User, string? Email);

/// <summary>
/// Mọi thay đổi tài khoản đi qua đây: thay đổi (qua UserManager) và sự kiện <c>UserAccountChanged</c> được ghi trong
/// <b>cùng một giao dịch CSDL</b> (Transactional Outbox) — lưu được tài khoản thì chắc chắn có sự kiện cho service khác,
/// lỗi giữa chừng thì không có gì được lưu.
/// </summary>
public interface IAccountTransaction
{
    /// <param name="change">Thực hiện thay đổi, trả về tài khoản sau khi đổi (để dựng sự kiện).</param>
    Task RunAsync(Func<Task<AppUser>> change);
}
