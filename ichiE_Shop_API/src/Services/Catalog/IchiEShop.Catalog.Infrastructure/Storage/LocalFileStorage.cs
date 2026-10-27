using IchiEShop.Catalog.Application.Common;
using IchiEShop.Catalog.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace IchiEShop.Catalog.Infrastructure.Storage;

/// <summary>Lưu ảnh cục bộ vào <c>wwwroot/uploads/{folder}/{ownerId}/</c> của Web API, phục vụ qua
/// <c>app.UseStaticFiles()</c> (xem <c>WebApi/Program.cs</c>). URL trả về là TUYỆT ĐỐI (kèm <c>App:SelfUrl</c>)
/// vì WebMvc chạy ở origin khác (:5200) và hiển thị ảnh bằng thẻ <c>&lt;img&gt;</c> thường — không cần CORS,
/// nhưng URL tương đối sẽ trỏ nhầm về chính WebMvc.</summary>
public class LocalFileStorage : IFileStorage
{
    private readonly string _webRootPath;
    private readonly string _selfUrl;

    public LocalFileStorage(IWebHostEnvironment env, IConfiguration config)
    {
        _webRootPath = string.IsNullOrEmpty(env.WebRootPath) ? Path.Combine(env.ContentRootPath, "wwwroot") : env.WebRootPath;
        _selfUrl = (config["App:SelfUrl"] ?? "http://localhost:5100").TrimEnd('/');
    }

    public async Task<string> SaveImageAsync(Stream content, string contentType, string folder, int ownerId)
    {
        var ext = ImageUploadPolicy.ExtensionFor(contentType);

        // Đọc vài byte đầu để kiểm chữ ký TRƯỚC khi tạo file (không cần stream hỗ trợ Seek: ghi lại phần đã đọc ở dưới).
        var header = new byte[ImageUploadPolicy.SignatureLength];
        var read = 0;
        while (read < header.Length)
        {
            var n = await content.ReadAsync(header.AsMemory(read));
            if (n == 0) break;
            read += n;
        }
        if (!ImageUploadPolicy.HasValidSignature(header.AsSpan(0, read), contentType))
            throw new BusinessException("File không phải ảnh JPG/PNG/WebP hợp lệ.");
        var relativeDir = Path.Combine("uploads", folder, ownerId.ToString());
        var dir = Path.Combine(_webRootPath, relativeDir);
        Directory.CreateDirectory(dir);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(dir, fileName);
        await using (var fs = File.Create(fullPath))
        {
            await fs.WriteAsync(header.AsMemory(0, read));
            await content.CopyToAsync(fs);
        }

        // URL dùng "/" cố định (không Path.Combine) vì đây là URL, không phải đường dẫn hệ điều hành.
        return $"{_selfUrl}/uploads/{folder}/{ownerId}/{fileName}";
    }

    public void Delete(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl)) return;
        const string marker = "/uploads/";
        var idx = imageUrl.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return; // không phải ảnh do dịch vụ này quản lý (vd ảnh seed) — bỏ qua, không đụng

        var relative = imageUrl[(idx + marker.Length)..].Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_webRootPath, "uploads", relative));
        var uploadsRoot = Path.GetFullPath(Path.Combine(_webRootPath, "uploads"));
        // Chặn path traversal (vd "../../secrets.txt" lọt qua nếu URL từng bị chỉnh tay) — chỉ xóa file THẬT SỰ nằm trong uploads/.
        if (!fullPath.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase)) return;
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }
}
