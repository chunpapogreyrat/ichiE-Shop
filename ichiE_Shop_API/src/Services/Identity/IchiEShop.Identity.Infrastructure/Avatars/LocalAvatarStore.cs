using IchiEShop.Identity.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace IchiEShop.Identity.Infrastructure.Avatars;

/// <summary>
/// Lưu ảnh đại diện ở <c>wwwroot/uploads/avatars</c> của Identity; trình duyệt xem qua Gateway (<c>/uploads/avatars/**</c>).
/// URL lưu trong CSDL là tuyệt đối theo <c>App:SelfUrl</c> (địa chỉ công khai của Gateway), như ảnh của Core và Catalog.
/// Tên file ngẫu nhiên, không chứa mã tài khoản → không đoán được ảnh của người khác.
/// </summary>
public sealed class LocalAvatarStore : IAvatarStore
{
    public const string RequestPath = "/uploads/avatars";

    private readonly string _dir;
    private readonly string _selfUrl;

    public LocalAvatarStore(IWebHostEnvironment env, IConfiguration config)
    {
        _dir = DirectoryOf(env);
        _selfUrl = (config["App:SelfUrl"] ?? "http://localhost:5100").TrimEnd('/');
    }

    public static string DirectoryOf(IWebHostEnvironment env) =>
        Path.Combine(env.ContentRootPath, "wwwroot", "uploads", "avatars");

    public async Task<string> SaveAsync(byte[] image, string extension)
    {
        Directory.CreateDirectory(_dir);
        var name = Guid.NewGuid().ToString("N") + extension;
        await File.WriteAllBytesAsync(Path.Combine(_dir, name), image);
        return $"{_selfUrl}{RequestPath}/{name}";
    }

    public void Delete(string? url)
    {
        if (string.IsNullOrEmpty(url) || !url.Contains(RequestPath + "/", StringComparison.OrdinalIgnoreCase)) return;
        var name = Path.GetFileName(url);   // chỉ lấy tên file → không trỏ ra ngoài thư mục ảnh được
        if (name.Length == 0) return;
        try { File.Delete(Path.Combine(_dir, name)); }
        catch (IOException) { }   // file đang được đọc — để lại một file thừa còn hơn báo lỗi cho khách
    }
}
