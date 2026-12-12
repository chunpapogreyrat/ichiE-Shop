using IchiEShop.Identity.Application.DTOs;
using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Domain;
using IchiEShop.SharedKernel;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace IchiEShop.Identity.Application.Services;

/// <summary>
/// Đăng nhập / đăng ký bằng Google hoặc Facebook. Trình duyệt nhận token từ nút Google (ID token) / Facebook (access
/// token) → MVC chuyển sang đây → kiểm token rồi:
/// <list type="number">
/// <item>Mã tài khoản Google/Facebook đã liên kết → đăng nhập vào tài khoản đó.</item>
/// <item>Email chưa có tài khoản → tạo tài khoản khách hàng mới (chưa có mật khẩu), liên kết luôn.</item>
/// <item>Email đã có tài khoản đăng ký bằng mật khẩu → <b>bắt nhập mật khẩu tài khoản đó một lần</b> rồi mới liên kết.</item>
/// </list>
/// <para>Vì sao bước 3 không tự liên kết theo email: đăng ký bằng mật khẩu ở ichiE KHÔNG xác minh email, nên ai cũng có
/// thể tạo sẵn tài khoản bằng email của người khác. Tự liên kết thì khi chủ thật bấm "Đăng nhập bằng Google/Facebook", họ
/// rơi vào tài khoản kẻ kia đang biết mật khẩu (chiếm tài khoản trước — "pre-account takeover"). Chủ thật quên/không biết
/// mật khẩu thì dùng "Quên mật khẩu" (mã OTP gửi về chính hộp thư đó) rồi liên kết.</para>
/// <para>Tài khoản nhân viên / quản trị không đăng nhập bằng tài khoản ngoài — giữ một cửa đăng nhập bằng mật khẩu cho
/// quyền cao.</para>
/// </summary>
public class ExternalSignInService : IExternalSignInService
{
    /// <summary>Tên nhà cung cấp lưu ở bảng AspNetUserLogins (cột LoginProvider).</summary>
    public const string Google = "Google";
    public const string Facebook = "Facebook";

    private readonly UserManager<AppUser> _users;
    private readonly IGoogleTokenValidator _google;
    private readonly IFacebookTokenValidator _facebook;
    private readonly IAccountTransaction _accounts;
    private readonly IExternalEmailOtpService _emailOtp;
    private readonly IAvatarService _avatars;
    private readonly ILogger<ExternalSignInService> _logger;

    public ExternalSignInService(UserManager<AppUser> users, IGoogleTokenValidator google, IFacebookTokenValidator facebook,
        IAccountTransaction accounts, IExternalEmailOtpService emailOtp, IAvatarService avatars,
        ILogger<ExternalSignInService> logger)
    {
        _users = users;
        _google = google;
        _facebook = facebook;
        _accounts = accounts;
        _emailOtp = emailOtp;
        _avatars = avatars;
        _logger = logger;
    }

    public static string InvalidTokenMessage(string provider) =>
        $"Phiên đăng nhập {provider} không hợp lệ hoặc đã hết hạn. Bạn bấm lại nút {provider} nhé.";

    public static string StaffMessage(string provider) =>
        $"Tài khoản nhân viên / quản trị không đăng nhập bằng {provider}. Vui lòng đăng nhập bằng mật khẩu.";

    public async Task<ExternalSignInResult> GoogleAsync(GoogleLoginDto dto)
    {
        if (!_google.Enabled)
            throw new BusinessException("Đăng nhập bằng Google chưa được bật.");

        var google = await _google.ValidateAsync(dto.IdToken) ?? throw new BusinessException(InvalidTokenMessage(Google));
        if (!google.EmailVerified || string.IsNullOrWhiteSpace(google.Email))
            throw new BusinessException("Email của tài khoản Google này chưa được Google xác minh nên chưa dùng để đăng nhập được.");

        return await WithAvatarAsync(Google, google.PictureUrl,
            await SignInAsync(Google, google.Subject, google.Email, google.Name, dto.Password));
    }

    /// <remarks>
    /// Facebook không phải lúc nào cũng trả email: khách bỏ quyền email, tài khoản chỉ có số điện thoại, hoặc email chỉ nằm ở
    /// "Tài khoản Meta" dùng chung (gặp thật 12/12/2026 dù khách đã cho quyền). Khi đó khách tự nhập email và xác nhận bằng mã
    /// 6 số: <see cref="ExternalLoginStatuses.EmailRequired"/> → <see cref="ExternalLoginStatuses.CodeSent"/> → đăng nhập. Tài
    /// khoản ĐÃ liên kết thì không cần email.
    /// </remarks>
    public async Task<ExternalSignInResult> FacebookAsync(FacebookLoginDto dto)
    {
        if (!_facebook.Enabled)
            throw new BusinessException("Đăng nhập bằng Facebook chưa được bật.");

        var facebook = await _facebook.ValidateAsync(dto.AccessToken) ?? throw new BusinessException(InvalidTokenMessage(Facebook));

        if (facebook.Email is not null || string.IsNullOrWhiteSpace(dto.Email)
            || await _users.FindByLoginAsync(Facebook, facebook.Subject) is not null)
            return await WithAvatarAsync(Facebook, facebook.PictureUrl,
                await SignInAsync(Facebook, facebook.Subject, facebook.Email, facebook.Name, dto.Password));

        var typed = dto.Email.Trim();
        if (string.IsNullOrWhiteSpace(dto.Code))
        {
            await _emailOtp.SendAsync(Facebook, facebook.Subject, typed);
            return new ExternalSignInResult(ExternalLoginStatuses.CodeSent, null, typed);
        }

        _emailOtp.Verify(Facebook, facebook.Subject, typed, dto.Code);
        var result = await SignInAsync(Facebook, facebook.Subject, typed, facebook.Name, dto.Password, provenByCode: true);
        // Còn chờ nhập mật khẩu (LinkRequired) thì giữ mã để lần gọi sau khỏi xin lại; đăng nhập xong mới hủy.
        if (result.User is not null) _emailOtp.Consume(Facebook, facebook.Subject, typed);
        return await WithAvatarAsync(Facebook, facebook.PictureUrl, result);
    }

    /// <summary>Đăng nhập xong mà tài khoản chưa có ảnh → lấy ảnh đại diện từ Google/Facebook.</summary>
    private async Task<ExternalSignInResult> WithAvatarAsync(string provider, string? pictureUrl, ExternalSignInResult result)
    {
        if (result.User is not null) await _avatars.ImportAsync(result.User, pictureUrl, provider);
        return result;
    }

    /// <param name="provenByCode">
    /// Khách vừa chứng minh sở hữu hộp thư bằng mã 6 số. Tài khoản chưa có mật khẩu (tạo bằng Google — email đã xác minh) thì
    /// liên kết luôn. Tài khoản CÓ mật khẩu vẫn phải nhập mật khẩu: người khác có thể đã đăng ký trước bằng email này (đăng ký
    /// không xác minh email) và đang biết mật khẩu đó.
    /// </param>
    private async Task<ExternalSignInResult> SignInAsync(string provider, string subject, string? rawEmail, string? name,
        string? password, bool provenByCode = false)
    {
        // 1. Đã liên kết từ trước.
        var linked = await _users.FindByLoginAsync(provider, subject);
        if (linked is not null)
        {
            await EnsureCustomerAsync(linked, provider);
            return new ExternalSignInResult(ExternalLoginStatuses.SignedIn, linked, rawEmail?.Trim() ?? linked.Email);
        }

        if (string.IsNullOrWhiteSpace(rawEmail))
            return new ExternalSignInResult(ExternalLoginStatuses.EmailRequired, null, null);
        var email = rawEmail.Trim();

        // 2. Email mới → tạo tài khoản.
        var existing = await _users.FindByEmailAsync(email);
        if (existing is null)
            return new ExternalSignInResult(ExternalLoginStatuses.Created, await CreateAsync(provider, subject, email, name), email);

        // 3. Email đã có tài khoản → cần mật khẩu của tài khoản đó.
        await EnsureCustomerAsync(existing, provider);
        var logins = (await _users.GetLoginsAsync(existing)).Select(l => l.LoginProvider).Distinct().ToList();
        if (logins.Contains(provider))
            throw new BusinessException($"Tài khoản ichiE dùng email này đã liên kết với một tài khoản {provider} khác.");

        // Tài khoản tạo bằng nút kia (vd. Google) chưa có mật khẩu → không hỏi mật khẩu (khách không có), chỉ đường.
        if (!await _users.HasPasswordAsync(existing))
        {
            if (provenByCode) return await LinkAsync(existing, provider, subject, email);
            var others = logins.Count > 0 ? string.Join(" / ", logins) : "tài khoản ngoài";
            throw new BusinessException(
                $"Email này đã có tài khoản ichiE đăng nhập bằng {others}. Bạn đăng nhập bằng {others}, vào Tài khoản → " +
                $"Đặt mật khẩu, rồi bấm nút {provider} và nhập mật khẩu đó để liên kết.");
        }

        if (string.IsNullOrEmpty(password))
            return new ExternalSignInResult(ExternalLoginStatuses.LinkRequired, null, email);

        if (await _users.IsLockedOutAsync(existing))
            throw new BusinessException("Tài khoản tạm khoá do đăng nhập sai nhiều lần. Vui lòng thử lại sau ít phút.");
        if (!await _users.CheckPasswordAsync(existing, password))
        {
            await _users.AccessFailedAsync(existing);   // tính chung bộ đếm khóa với đăng nhập bằng mật khẩu
            throw new BusinessException($"Mật khẩu chưa đúng. Nếu quên, bạn chọn \"Quên mật khẩu\" để đặt lại rồi liên kết {provider} sau.");
        }
        await _users.ResetAccessFailedCountAsync(existing);
        return await LinkAsync(existing, provider, subject, email);
    }

    private async Task<ExternalSignInResult> LinkAsync(AppUser user, string provider, string subject, string email)
    {
        await _accounts.RunAsync(async () =>
        {
            Check(await _users.AddLoginAsync(user, new UserLoginInfo(provider, subject, provider)));
            return user;
        });
        _logger.LogInformation("Đã liên kết {Provider} vào tài khoản {UserId}.", provider, user.Id);
        return new ExternalSignInResult(ExternalLoginStatuses.Linked, user, email);
    }

    private async Task<AppUser> CreateAsync(string provider, string subject, string email, string? name)
    {
        var fullName = string.IsNullOrWhiteSpace(name) ? email.Split('@')[0] : name.Trim();
        var user = new AppUser
        {
            UserName = await FreeUserNameAsync(email, provider, subject),
            Email = email,
            FullName = fullName.Length > 100 ? fullName[..100] : fullName,
            EmailConfirmed = true,   // Google: email_verified; Facebook: email chính đã xác nhận, hoặc khách vừa xác nhận bằng mã 6 số
            Status = AccountStatuses.Active,
            CreatedAt = DateTime.UtcNow
        };
        await _accounts.RunAsync(async () =>
        {
            Check(await _users.CreateAsync(user));   // không mật khẩu — đặt sau ở Hồ sơ hoặc qua "Quên mật khẩu"
            Check(await _users.AddToRoleAsync(user, AccountRoles.Customer));
            Check(await _users.AddLoginAsync(user, new UserLoginInfo(provider, subject, provider)));
            return user;
        });
        _logger.LogInformation("Tạo tài khoản {UserId} bằng {Provider}.", user.Id, provider);
        return user;
    }

    /// <summary>Tên đăng nhập = email (như tài khoản admin tạo); trùng hoặc có ký tự không hợp lệ thì dùng "google"/"facebook" + mã.</summary>
    private async Task<string> FreeUserNameAsync(string email, string provider, string subject)
    {
        var allowed = _users.Options.User.AllowedUserNameCharacters;
        var candidate = email.ToLowerInvariant();
        if (candidate.All(c => allowed.Contains(c)) && await _users.FindByNameAsync(candidate) is null)
            return candidate;
        return provider.ToLowerInvariant() + new string(subject.Where(char.IsLetterOrDigit).ToArray());
    }

    private async Task EnsureCustomerAsync(AppUser user, string provider)
    {
        if (user.Status == AccountStatuses.Locked)
            throw new BusinessException("Tài khoản đã bị khoá.");
        var roles = await _users.GetRolesAsync(user);
        if (roles.Any(r => r != AccountRoles.Customer))
            throw new BusinessException(StaffMessage(provider));
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
