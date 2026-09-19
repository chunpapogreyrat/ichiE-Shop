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

    public AuthController(UserManager<ApplicationUser> userManager, ITokenService tokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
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
            Roles = roles.ToArray()
        };
    }
}
