using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace IchiEShop.Identity.Application.Services;

/// <summary>
/// Ảnh đại diện: khách tự đổi / xóa, hoặc lấy từ Google / Facebook khi đăng nhập mà tài khoản chưa có ảnh.
/// <para><see cref="AppUser.Avatar"/>: <c>null</c> = chưa từng có ảnh (được phép lấy từ Google/Facebook); <b>chuỗi rỗng</b> =
/// khách đã chủ động xóa — lần đăng nhập sau KHÔNG tự lấy lại ảnh khách vừa bỏ; còn lại là URL ảnh.</para>
/// </summary>
public class AvatarService : IAvatarService
{
    /// <summary>Trang Hồ sơ đã thu nhỏ ảnh còn 512×512 trước khi gửi nên 2 MB là dư.</summary>
    public const int MaxBytes = 2 * 1024 * 1024;

    private const string RemovedByUser = "";

    private readonly UserManager<AppUser> _users;
    private readonly IAccountTransaction _accounts;
    private readonly IAvatarStore _store;
    private readonly IExternalAvatarDownloader _downloader;
    private readonly ILogger<AvatarService> _logger;

    public AvatarService(UserManager<AppUser> users, IAccountTransaction accounts, IAvatarStore store,
        IExternalAvatarDownloader downloader, ILogger<AvatarService> logger)
    {
        _users = users;
        _accounts = accounts;
        _store = store;
        _downloader = downloader;
        _logger = logger;
    }

    public async Task SetAsync(AppUser user, byte[] image)
    {
        if (image.Length == 0) throw new BusinessException("File ảnh trống.");
        if (image.Length > MaxBytes) throw new BusinessException($"Ảnh vượt quá dung lượng cho phép ({MaxBytes / 1024 / 1024} MB).");
        var extension = ExtensionOf(image) ?? throw new BusinessException("Chỉ nhận ảnh định dạng JPG, PNG hoặc WebP.");

        await ReplaceAsync(user, await _store.SaveAsync(image, extension));
    }

    public Task RemoveAsync(AppUser user) => ReplaceAsync(user, RemovedByUser);

    public async Task ImportAsync(AppUser user, string? pictureUrl, string provider)
    {
        if (user.Avatar is not null || string.IsNullOrWhiteSpace(pictureUrl)) return;
        try
        {
            var image = await _downloader.DownloadAsync(pictureUrl, MaxBytes);
            if (image is null || ExtensionOf(image) is null)
            {
                _logger.LogWarning("Ảnh đại diện {Provider} của tài khoản {UserId} không dùng được.", provider, user.Id);
                return;
            }
            await SetAsync(user, image);
            _logger.LogInformation("Đã lấy ảnh đại diện {Provider} cho tài khoản {UserId}.", provider, user.Id);
        }
        catch (Exception ex)
        {
            // Ảnh chỉ để trang trí: lỗi gì cũng không được chặn khách đăng nhập.
            _logger.LogWarning("Không lấy được ảnh đại diện {Provider} cho tài khoản {UserId}: {Error}", provider, user.Id, ex.GetType().Name);
        }
    }

    /// <summary>Lưu URL mới rồi mới xóa file cũ; không lưu được thì bỏ file vừa tải lên — không để file mồ côi hay ảnh hỏng.</summary>
    private async Task ReplaceAsync(AppUser user, string value)
    {
        var old = user.Avatar;
        try
        {
            await _accounts.RunAsync(async () =>
            {
                user.Avatar = value;
                user.UpdatedAt = DateTime.UtcNow;
                var result = await _users.UpdateAsync(user);
                if (!result.Succeeded) throw new BusinessException(string.Join(" ", result.Errors.Select(e => e.Description)));
                return user;
            });
        }
        catch
        {
            user.Avatar = old;
            _store.Delete(value);
            throw;
        }
        _store.Delete(old);
    }

    /// <summary>Nhận dạng ảnh theo nội dung (các byte đầu), không tin tên file hay Content-Type. Không phải ảnh cho phép → <c>null</c>.</summary>
    public static string? ExtensionOf(ReadOnlySpan<byte> image)
    {
        if (image.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF })) return ".jpg";
        if (image.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return ".png";
        if (image.Length >= 12 && image[..4].SequenceEqual("RIFF"u8) && image[8..12].SequenceEqual("WEBP"u8)) return ".webp";
        return null;
    }
}
