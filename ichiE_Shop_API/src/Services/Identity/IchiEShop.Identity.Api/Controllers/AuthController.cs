using System.Security.Claims;
using IchiEShop.Identity.Application.DTOs;
using IchiEShop.Identity.Application.Interfaces;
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

    public AuthController(UserManager<AppUser> userManager, ITokenService tokenService, IAccountRecoveryService recovery,
        IAccountTransaction accounts)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _recovery = recovery;
        _accounts = accounts;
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

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var user = await CurrentUserAsync();
        if (user is null) return Unauthorized();

        await _accounts.RunAsync(async () =>
        {
            var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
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
            Avatar = user.Avatar,
            Gender = user.Gender,
            DateOfBirth = user.DateOfBirth,
            CreatedAt = user.CreatedAt,
            Roles = roles.ToArray()
        };
    }
}
