using IchiEShop.Identity.Application.DTOs;
using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Domain;
using IchiEShop.SharedKernel;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace IchiEShop.Identity.Application.Services;

/// <summary>
/// Đăng nhập / đăng ký bằng Google. Trình duyệt nhận ID token từ nút Google → MVC chuyển sang đây → kiểm token rồi:
/// <list type="number">
/// <item>Mã tài khoản Google (<c>sub</c>) đã liên kết → đăng nhập vào tài khoản đó.</item>
/// <item>Email Google chưa có tài khoản → tạo tài khoản khách hàng mới (chưa có mật khẩu), liên kết luôn.</item>
/// <item>Email đã có tài khoản đăng ký bằng mật khẩu → <b>bắt nhập mật khẩu tài khoản đó một lần</b> rồi mới liên kết.</item>
/// </list>
/// <para>Vì sao bước 3 không tự liên kết theo email: đăng ký bằng mật khẩu ở ichiE KHÔNG xác minh email, nên ai cũng có
/// thể tạo sẵn tài khoản bằng email Gmail của người khác. Tự liên kết thì khi chủ thật bấm "Đăng nhập bằng Google", họ
/// rơi vào tài khoản kẻ kia đang biết mật khẩu (chiếm tài khoản trước — "pre-account takeover"). Chủ thật quên/không biết
/// mật khẩu thì dùng "Quên mật khẩu" (mã OTP gửi về chính hộp thư Gmail đó) rồi liên kết.</para>
/// <para>Tài khoản nhân viên / quản trị không đăng nhập bằng Google — giữ một cửa đăng nhập bằng mật khẩu cho quyền cao.</para>
/// </summary>
public class GoogleSignInService : IGoogleSignInService
{
    /// <summary>Tên nhà cung cấp lưu ở bảng AspNetUserLogins.</summary>
    public const string Provider = "Google";

    public const string InvalidTokenMessage = "Phiên đăng nhập Google không hợp lệ hoặc đã hết hạn. Bạn bấm lại nút Google nhé.";
    public const string StaffMessage = "Tài khoản nhân viên / quản trị không đăng nhập bằng Google. Vui lòng đăng nhập bằng mật khẩu.";

    private readonly UserManager<AppUser> _users;
    private readonly IGoogleTokenValidator _validator;
    private readonly IAccountTransaction _accounts;
    private readonly ILogger<GoogleSignInService> _logger;

    public GoogleSignInService(UserManager<AppUser> users, IGoogleTokenValidator validator, IAccountTransaction accounts,
        ILogger<GoogleSignInService> logger)
    {
        _users = users;
        _validator = validator;
        _accounts = accounts;
        _logger = logger;
    }

    public async Task<GoogleSignInResult> SignInAsync(GoogleLoginDto dto)
    {
        if (!_validator.Enabled)
            throw new BusinessException("Đăng nhập bằng Google chưa được bật.");

        var google = await _validator.ValidateAsync(dto.IdToken) ?? throw new BusinessException(InvalidTokenMessage);
        if (!google.EmailVerified || string.IsNullOrWhiteSpace(google.Email))
            throw new BusinessException("Email của tài khoản Google này chưa được Google xác minh nên chưa dùng để đăng nhập được.");
        var email = google.Email.Trim();

        // 1. Đã liên kết từ trước.
        var linked = await _users.FindByLoginAsync(Provider, google.Subject);
        if (linked is not null)
        {
            await EnsureCustomerAsync(linked);
            return new GoogleSignInResult(GoogleLoginStatuses.SignedIn, linked, email);
        }

        // 2. Email mới → tạo tài khoản.
        var existing = await _users.FindByEmailAsync(email);
        if (existing is null)
            return new GoogleSignInResult(GoogleLoginStatuses.Created, await CreateAsync(google, email), email);

        // 3. Email đã có tài khoản → cần mật khẩu của tài khoản đó.
        await EnsureCustomerAsync(existing);
        if ((await _users.GetLoginsAsync(existing)).Any(l => l.LoginProvider == Provider))
            throw new BusinessException("Tài khoản ichiE dùng email này đã liên kết với một tài khoản Google khác.");

        if (string.IsNullOrEmpty(dto.Password))
            return new GoogleSignInResult(GoogleLoginStatuses.LinkRequired, null, email);

        if (await _users.IsLockedOutAsync(existing))
            throw new BusinessException("Tài khoản tạm khoá do đăng nhập sai nhiều lần. Vui lòng thử lại sau ít phút.");
        if (!await _users.CheckPasswordAsync(existing, dto.Password))
        {
            await _users.AccessFailedAsync(existing);   // tính chung bộ đếm khóa với đăng nhập bằng mật khẩu
            throw new BusinessException("Mật khẩu chưa đúng. Nếu quên, bạn chọn \"Quên mật khẩu\" để đặt lại rồi liên kết Google sau.");
        }
        await _users.ResetAccessFailedCountAsync(existing);

        await _accounts.RunAsync(async () =>
        {
            Check(await _users.AddLoginAsync(existing, new UserLoginInfo(Provider, google.Subject, Provider)));
            return existing;
        });
        _logger.LogInformation("Đã liên kết Google vào tài khoản {UserId}.", existing.Id);
        return new GoogleSignInResult(GoogleLoginStatuses.Linked, existing, email);
    }

    private async Task<AppUser> CreateAsync(GoogleIdentity google, string email)
    {
        var name = string.IsNullOrWhiteSpace(google.Name) ? email.Split('@')[0] : google.Name.Trim();
        var user = new AppUser
        {
            UserName = await FreeUserNameAsync(email, google.Subject),
            Email = email,
            FullName = name.Length > 100 ? name[..100] : name,
            EmailConfirmed = true,   // Google đã xác minh (email_verified)
            Status = AccountStatuses.Active,
            CreatedAt = DateTime.UtcNow
        };
        await _accounts.RunAsync(async () =>
        {
            Check(await _users.CreateAsync(user));   // không mật khẩu — đặt sau ở Hồ sơ hoặc qua "Quên mật khẩu"
            Check(await _users.AddToRoleAsync(user, AccountRoles.Customer));
            Check(await _users.AddLoginAsync(user, new UserLoginInfo(Provider, google.Subject, Provider)));
            return user;
        });
        _logger.LogInformation("Tạo tài khoản {UserId} bằng Google.", user.Id);
        return user;
    }

    /// <summary>Tên đăng nhập = email (như tài khoản admin tạo); trùng hoặc có ký tự không hợp lệ thì dùng "google" + sub.</summary>
    private async Task<string> FreeUserNameAsync(string email, string subject)
    {
        var allowed = _users.Options.User.AllowedUserNameCharacters;
        var candidate = email.ToLowerInvariant();
        if (candidate.All(c => allowed.Contains(c)) && await _users.FindByNameAsync(candidate) is null)
            return candidate;
        return "google" + new string(subject.Where(char.IsLetterOrDigit).ToArray());
    }

    private async Task EnsureCustomerAsync(AppUser user)
    {
        if (user.Status == AccountStatuses.Locked)
            throw new BusinessException("Tài khoản đã bị khoá.");
        var roles = await _users.GetRolesAsync(user);
        if (roles.Any(r => r != AccountRoles.Customer))
            throw new BusinessException(StaffMessage);
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
