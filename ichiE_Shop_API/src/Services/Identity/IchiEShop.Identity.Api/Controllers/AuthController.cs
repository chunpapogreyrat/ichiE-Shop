using System.Security.Claims;
using IchiEShop.Identity.Application.DTOs;
using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Application.Services;
using IchiEShop.Identity.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.Identity.Api.Controllers;

/// <summary>Đăng ký, đăng nhập (phát JWT), hồ sơ, đổi / quên / đặt lại mật khẩu. Route giữ nguyên như Web API cũ.</summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<AppUser> _userManager;
    private readonly ITokenService _tokenService;
    private readonly IAccountRecoveryService _recovery;
    private readonly IAccountTransaction _accounts;
    private readonly IExternalSignInService _external;
    private readonly IAvatarService _avatars;

    public AuthController(UserManager<AppUser> userManager, ITokenService tokenService, IAccountRecoveryService recovery,
        IAccountTransaction accounts, IExternalSignInService external, IAvatarService avatars)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _recovery = recovery;
        _accounts = accounts;
        _external = external;
        _avatars = avatars;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegisterDto dto)
    {
        if (await _userManager.FindByNameAsync(dto.UserName) is not null)
            throw new BusinessException("Tên đăng nhập đã tồn tại.");

        var user = new AppUser
        {
            UserName = dto.UserName,
            Email = dto.Email,
            FullName = dto.FullName,
            PhoneNumber = dto.Phone,
            EmailConfirmed = true,
            Status = AccountStatuses.Active,
            CreatedAt = DateTime.UtcNow
        };
        await _accounts.RunAsync(async () =>
        {
            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded)
                throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));
            await _userManager.AddToRoleAsync(user, AccountRoles.Customer);
            return user;
        });
        return Ok(await BuildAsync(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginDto dto)
    {
        var user = await _userManager.FindByNameAsync(dto.UserName)
                   ?? await _userManager.FindByEmailAsync(dto.UserName);
        if (user is null)
            throw new BusinessException("Sai tên đăng nhập hoặc mật khẩu.");

        if (await _userManager.IsLockedOutAsync(user))
            throw new BusinessException("Tài khoản tạm khoá do đăng nhập sai nhiều lần. Vui lòng thử lại sau ít phút.");

        if (!await _userManager.CheckPasswordAsync(user, dto.Password))
        {
            await _userManager.AccessFailedAsync(user);
            throw new BusinessException("Sai tên đăng nhập hoặc mật khẩu.");
        }

        if (user.Status == AccountStatuses.Locked)
            throw new BusinessException("Tài khoản đã bị khoá.");

        await _userManager.ResetAccessFailedCountAsync(user);
        return Ok(await BuildAsync(user));
    }

    /// <summary>
    /// Đăng nhập / đăng ký bằng Google (ID token từ nút Google trên web). Email đã có tài khoản mật khẩu → trả
    /// <c>LinkRequired</c>; gọi lại kèm <c>password</c> để liên kết. Chi tiết: <see cref="IExternalSignInService"/>.
    /// </summary>
    [HttpPost("google")]
    public async Task<ActionResult<ExternalLoginResultDto>> Google([FromBody] GoogleLoginDto dto) =>
        Ok(await ToDtoAsync(await _external.GoogleAsync(dto)));

    /// <summary>
    /// Đăng nhập / đăng ký bằng Facebook (access token từ Facebook JavaScript SDK). Như Google; Facebook không trả email thì
    /// <c>EmailRequired</c> → gọi lại kèm <c>email</c> (<c>CodeSent</c>, gửi mã 6 số) → gọi lại kèm <c>email</c> + <c>code</c>.
    /// </summary>
    [HttpPost("facebook")]
    public async Task<ActionResult<ExternalLoginResultDto>> Facebook([FromBody] FacebookLoginDto dto) =>
        Ok(await ToDtoAsync(await _external.FacebookAsync(dto)));

    private async Task<ExternalLoginResultDto> ToDtoAsync(ExternalSignInResult result) => new()
    {
        Status = result.Status,
        Email = result.Email,
        Auth = result.User is null ? null : await BuildAsync(result.User)
    };

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<AuthResponseDto>> Me()
    {
        var user = await CurrentUserAsync();
        return user is null ? Unauthorized() : Ok(await BuildAsync(user, includeToken: false));
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<ActionResult<AuthResponseDto>> UpdateMe([FromBody] UpdateProfileDto dto)
    {
        var user = await CurrentUserAsync();
        if (user is null) return Unauthorized();

        await _accounts.RunAsync(async () =>
        {
            user.FullName = dto.FullName;
            user.PhoneNumber = dto.Phone;
            user.DateOfBirth = dto.DateOfBirth;
            user.Gender = dto.Gender;
            user.UpdatedAt = DateTime.UtcNow;
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
                throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));
            return user;
        });
        return Ok(await BuildAsync(user, includeToken: false));
    }

    /// <summary>Đổi ảnh đại diện (JPG/PNG/WebP, tối đa 2 MB).</summary>
    [Authorize]
    [HttpPut("me/avatar")]
    [RequestSizeLimit(AvatarService.MaxBytes + 64 * 1024)]   // ảnh + phần bao của multipart
    public async Task<ActionResult<AuthResponseDto>> SetAvatar(IFormFile? file)
    {
        var user = await CurrentUserAsync();
        if (user is null) return Unauthorized();
        if (file is null) throw new BusinessException("Chưa chọn ảnh.");

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer);
        await _avatars.SetAsync(user, buffer.ToArray());
        return Ok(await BuildAsync(user, includeToken: false));
    }

    /// <summary>Xóa ảnh đại diện — lần đăng nhập Google/Facebook sau cũng không tự lấy lại.</summary>
    [Authorize]
    [HttpDelete("me/avatar")]
    public async Task<ActionResult<AuthResponseDto>> RemoveAvatar()
    {
        var user = await CurrentUserAsync();
        if (user is null) return Unauthorized();
        await _avatars.RemoveAsync(user);
        return Ok(await BuildAsync(user, includeToken: false));
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var user = await CurrentUserAsync();
        if (user is null) return Unauthorized();

        // Tài khoản tạo bằng Google/Facebook chưa có mật khẩu → đặt mật khẩu lần đầu (không cần mật khẩu cũ: đã đăng nhập).
        var hasPassword = await _userManager.HasPasswordAsync(user);
        if (hasPassword && string.IsNullOrEmpty(dto.CurrentPassword))
            throw new BusinessException("Nhập mật khẩu hiện tại.");

        await _accounts.RunAsync(async () =>
        {
            var result = hasPassword
                ? await _userManager.ChangePasswordAsync(user, dto.CurrentPassword!, dto.NewPassword)
                : await _userManager.AddPasswordAsync(user, dto.NewPassword);
            if (!result.Succeeded)
                throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));
            return user;
        });

        // Đổi mật khẩu làm đổi security stamp → mọi token cũ (kể cả token đang dùng) bị từ chối (C3) — ở Identity ngay lập
        // tức, ở Core khi nhận sự kiện. Trả token mới để chính phiên vừa đổi mật khẩu tiếp tục đăng nhập.
        return Ok(await BuildAsync(user));
    }

    /// <summary>Luôn trả 200 dù email có tồn tại hay không (chống dò tài khoản). Thư đặt lại được ghi vào mail-outbox/.</summary>
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
    {
        await _recovery.RequestPasswordResetAsync(dto.Email);
        return Ok();
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        await _recovery.ResetPasswordAsync(dto);
        return Ok();
    }

    private async Task<AppUser?> CurrentUserAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return userId is null ? null : await _userManager.FindByIdAsync(userId);
    }

    private async Task<AuthResponseDto> BuildAsync(AppUser user, bool includeToken = true)
    {
        var roles = await _userManager.GetRolesAsync(user);
        string? token = null;
        DateTime? expiresAt = null;
        if (includeToken)
        {
            var (t, exp) = _tokenService.CreateToken(user, roles);
            token = t;
            expiresAt = exp;
        }
        return new AuthResponseDto
        {
            Token = token,
            ExpiresAt = expiresAt,
            UserName = user.UserName!,
            FullName = user.FullName,
            Email = user.Email,
            EmailConfirmed = user.EmailConfirmed,
            Phone = user.PhoneNumber,
            Avatar = string.IsNullOrEmpty(user.Avatar) ? null : user.Avatar,   // rỗng = khách đã xóa ảnh
            Gender = user.Gender,
            DateOfBirth = user.DateOfBirth,
            CreatedAt = user.CreatedAt,
            Roles = roles.ToArray(),
            HasPassword = await _userManager.HasPasswordAsync(user),
            ExternalLogins = (await _userManager.GetLoginsAsync(user)).Select(l => l.LoginProvider).Distinct().ToArray()
        };
    }
}
