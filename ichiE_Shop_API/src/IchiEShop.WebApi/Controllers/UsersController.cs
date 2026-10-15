using System.Security.Claims;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.Entity.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.WebApi.Controllers;

/// <summary>Quản lý tài khoản — chỉ Admin (Staff không được cấp/đổi quyền).</summary>
[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    public static readonly string[] AllowedRoles = { "Admin", "Staff", "Customer" };
    public static readonly string[] AllowedStatuses = { "Active", "Locked" };

    private readonly UserManager<ApplicationUser> _userManager;
    public UsersController(UserManager<ApplicationUser> userManager) => _userManager = userManager;

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private static string NormalizeRole(string role) =>
        AllowedRoles.FirstOrDefault(r => r.Equals(role?.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? throw new BusinessException("Vai trò không hợp lệ.");

    private static string NormalizeStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return "Active";
        return AllowedStatuses.FirstOrDefault(s => s.Equals(status.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new BusinessException("Trạng thái không hợp lệ.");
    }

    private async Task<UserAdminDto> ToDtoAsync(ApplicationUser u) => new()
    {
        Id = u.Id,
        UserName = u.UserName ?? string.Empty,
        Email = u.Email,
        FullName = u.FullName,
        Phone = u.PhoneNumber,
        Role = (await _userManager.GetRolesAsync(u)).FirstOrDefault() ?? "Customer",
        Status = u.Status,
        CreatedAt = u.CreatedAt
    };

    [HttpGet]
    public async Task<ActionResult<PagedResult<UserAdminDto>>> GetAll(
        int page = 1, int pageSize = 20, string? search = null, string? role = null, string? status = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _userManager.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(u => (u.FullName != null && u.FullName.Contains(s))
                                  || (u.Email != null && u.Email.Contains(s))
                                  || (u.UserName != null && u.UserName.Contains(s))
                                  || (u.PhoneNumber != null && u.PhoneNumber.Contains(s)));
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = NormalizeStatus(status);
            query = query.Where(u => u.Status == st);
        }
        if (!string.IsNullOrWhiteSpace(role))
        {
            var ids = (await _userManager.GetUsersInRoleAsync(NormalizeRole(role))).Select(u => u.Id).ToList();
            query = query.Where(u => ids.Contains(u.Id));
        }

        var total = await query.CountAsync();
        var users = await query.OrderByDescending(u => u.CreatedAt).ThenBy(u => u.UserName)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var items = new List<UserAdminDto>();
        foreach (var u in users) items.Add(await ToDtoAsync(u));

        return Ok(new PagedResult<UserAdminDto> { Items = items, Page = page, PageSize = pageSize, TotalItems = total });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UserAdminDto>> Get(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        return user is null ? NotFound() : Ok(await ToDtoAsync(user));
    }

    [HttpPost]
    public async Task<ActionResult<UserAdminDto>> Create([FromBody] CreateUserDto dto)
    {
        var role = NormalizeRole(dto.Role);
        var status = NormalizeStatus(dto.Status);
        var email = dto.Email.Trim();

        if (await _userManager.FindByNameAsync(email) is not null || await _userManager.FindByEmailAsync(email) is not null)
            throw new BusinessException("Email đã được sử dụng.");

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = dto.FullName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim(),
            EmailConfirmed = true,
            Status = status,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));

        await _userManager.AddToRoleAsync(user, role);
        return CreatedAtAction(nameof(Get), new { id = user.Id }, await ToDtoAsync(user));
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<UserAdminDto>> Update(string id, [FromBody] UpdateUserDto dto)
    {
        var role = NormalizeRole(dto.Role);
        var status = NormalizeStatus(dto.Status);

        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        var currentRoles = await _userManager.GetRolesAsync(user);
        var currentRole = currentRoles.FirstOrDefault() ?? "Customer";

        // Chống tự khóa/tự hạ quyền: tài khoản đang đăng nhập không được đổi vai trò hoặc trạng thái của chính mình.
        if (id == CurrentUserId && (role != currentRole || status != user.Status))
            throw new BusinessException("Không thể tự đổi vai trò hoặc khóa chính tài khoản đang đăng nhập.");

        user.FullName = dto.FullName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();
        user.Status = status;
        user.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));

        if (role != currentRole)
        {
            if (currentRoles.Count > 0) await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, role);
            // Token cũ còn mang vai trò cũ trong claim → đổi security stamp để buộc đăng nhập lại (C3: hạ quyền có hiệu lực ngay).
            await _userManager.UpdateSecurityStampAsync(user);
        }

        return Ok(await ToDtoAsync(user));
    }
}
