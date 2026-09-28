using System.Net;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace IchiEShop.Services.Services;

/// <summary>Quên / đặt lại mật khẩu bằng token Identity gửi qua email (FR-01 đề cương).</summary>
public class AccountRecoveryService : IAccountRecoveryService
{
    /// <summary>Hạn của liên kết đặt lại (cũng là <c>DataProtectionTokenProviderOptions.TokenLifespan</c> — xem ServiceCollectionExtensions).</summary>
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(1);

    /// <summary>Không gửi lại cho cùng một email trong khoảng này — tránh bị lợi dụng để spam hộp thư người khác.</summary>
    public static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);

    public const string InvalidLinkMessage = "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn. Vui lòng yêu cầu liên kết mới.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMailSender _mail;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _config;
    private readonly ILogger<AccountRecoveryService> _logger;

    public AccountRecoveryService(
        UserManager<ApplicationUser> userManager,
        IMailSender mail,
        IMemoryCache cache,
        IConfiguration config,
        ILogger<AccountRecoveryService> logger)
    {
        _userManager = userManager;
        _mail = mail;
        _cache = cache;
        _config = config;
        _logger = logger;
    }

    public async Task RequestPasswordResetAsync(string email)
    {
        // Đọc cấu hình trước mọi nhánh: thiếu cấu hình phải hỏng với MỌI email, nếu không sẽ lộ email nào có tài khoản.
        var baseUrl = _config["App:PublicUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new InvalidOperationException("Thiếu cấu hình App:PublicUrl (địa chỉ website dùng để dựng liên kết đặt lại mật khẩu).");

        email = email.Trim();
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null || user.Status == "Locked")
            return;

        var cooldownKey = $"pwreset:{user.Id}";
        if (_cache.TryGetValue(cooldownKey, out _))
            return;
        _cache.Set(cooldownKey, true, ResendCooldown);

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var link = $"{baseUrl.TrimEnd('/')}/Auth/ResetPassword?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(token)}#forgot";

        try
        {
            await _mail.SendAsync(user.Email!, "ichiE Shop — Đặt lại mật khẩu", BuildBody(user, link));
        }
        catch (Exception ex)
        {
            // Không để lỗi gửi mail biến thành phản hồi khác biệt (lộ email có tài khoản); chỉ ghi log.
            _logger.LogError(ex, "Không gửi được email đặt lại mật khẩu cho tài khoản {UserId}", user.Id);
        }
    }

    public async Task ResetPasswordAsync(ResetPasswordDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email.Trim());
        if (user is null || user.Status == "Locked")
            throw new BusinessException(InvalidLinkMessage);

        var result = await _userManager.ResetPasswordAsync(user, dto.Token, dto.NewPassword);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken)))
                throw new BusinessException(InvalidLinkMessage);
            throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        // Người dùng vừa chứng minh sở hữu email → gỡ khóa "đăng nhập sai nhiều lần" nếu có.
        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);
        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
    }

    private static string BuildBody(ApplicationUser user, string link)
    {
        var name = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(user.FullName) ? user.UserName : user.FullName);
        var href = WebUtility.HtmlEncode(link);
        return $"""
            <div style="font-family:Nunito,Arial,sans-serif;max-width:520px;margin:0 auto;color:#26314a">
              <h2 style="color:#2f6fed">ichiE Shop</h2>
              <p>Chào {name},</p>
              <p>Bạn (hoặc ai đó) vừa yêu cầu đặt lại mật khẩu cho tài khoản ichiE Shop gắn với email này.</p>
              <p><a href="{href}" style="display:inline-block;background:#2f6fed;color:#fff;padding:12px 22px;border-radius:999px;text-decoration:none;font-weight:700">Đặt lại mật khẩu</a></p>
              <p>Liên kết chỉ dùng được <strong>một lần</strong> và hết hạn sau <strong>{(int)TokenLifetime.TotalMinutes} phút</strong>. Nếu nút không bấm được, hãy dán địa chỉ sau vào trình duyệt:</p>
              <p style="word-break:break-all">{href}</p>
              <p>Nếu bạn không yêu cầu, cứ bỏ qua email này — mật khẩu hiện tại vẫn giữ nguyên.</p>
            </div>
            """;
    }
}
