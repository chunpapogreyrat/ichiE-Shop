using System.Security.Claims;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;
    private readonly IAccountRecoveryService _recovery;

    public AuthController(UserManager<ApplicationUser> userManager, ITokenService tokenService, IAccountRecoveryService recovery)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _recovery = recovery;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegisterDto dto)
    {
        if (await _userManager.FindByNameAsync(dto.UserName) is not null)
            throw new BusinessException("Tên đăng nhập đã tồn tại.");

        var user = new ApplicationUser
        {
            UserName = dto.UserName,
            Email = dto.Email,
            FullName = dto.FullName,
            PhoneNumber = dto.Phone,
            EmailConfirmed = true,
            Status = "Active",
            CreatedAt = DateTime.UtcNow
        };
        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));

        await _userManager.AddToRoleAsync(user, "Customer");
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

        if (user.Status == "Locked")
            throw new BusinessException("Tài khoản đã bị khoá.");

        await _userManager.ResetAccessFailedCountAsync(user);
        return Ok(await BuildAsync(user));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<AuthResponseDto>> Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();
        var user = await _userManager.FindByIdAsync(userId);
        return user is null ? Unauthorized() : Ok(await BuildAsync(user, includeToken: false));
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<ActionResult<AuthResponseDto>> UpdateMe([FromBody] UpdateProfileDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return Unauthorized();

        user.FullName = dto.FullName;
        user.PhoneNumber = dto.Phone;
        user.DateOfBirth = dto.DateOfBirth;
        user.Gender = dto.Gender;
        user.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));

        return Ok(await BuildAsync(user, includeToken: false));
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return Unauthorized();

        var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
        if (!result.Succeeded)
            throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));

        // Đổi mật khẩu làm đổi security stamp → mọi token cũ (kể cả token đang dùng) bị từ chối (C3). Trả token mới để chính
        // phiên vừa đổi mật khẩu tiếp tục đăng nhập; các phiên khác (máy khác) bị đăng xuất.
        return Ok(await BuildAsync(user));
    }

    /// <summary>Luôn trả 200 dù email có tồn tại hay không (chống dò tài khoản). Thư đặt lại được gửi nền — xem mail-outbox/.</summary>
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

    private async Task<AuthResponseDto> BuildAsync(ApplicationUser user, bool includeToken = true)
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
