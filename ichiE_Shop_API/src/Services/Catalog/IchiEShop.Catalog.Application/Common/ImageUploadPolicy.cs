namespace IchiEShop.Catalog.Application.Common;

/// <summary>Quy định chung cho mọi ảnh người dùng tải lên (sản phẩm, bài viết cộng đồng, ký gửi…) — kiểm loại
/// file và kích thước trước khi lưu (Sprint B4).</summary>
public static class ImageUploadPolicy
{
    public const long MaxSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly Dictionary<string, string> ExtensionByContentType = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp"
    };

    /// <summary>Ném <see cref="BusinessException"/> nếu loại file không phải ảnh cho phép hoặc vượt kích thước tối đa.</summary>
    public static void Validate(string? contentType, long sizeBytes)
    {
        if (string.IsNullOrWhiteSpace(contentType) || !ExtensionByContentType.ContainsKey(contentType))
            throw new BusinessException("Chỉ nhận ảnh định dạng JPG, PNG hoặc WebP.");
        if (sizeBytes <= 0)
            throw new BusinessException("File ảnh trống.");
        if (sizeBytes > MaxSizeBytes)
            throw new BusinessException($"Ảnh vượt quá dung lượng cho phép ({MaxSizeBytes / 1024 / 1024}MB).");
    }

    public static string ExtensionFor(string contentType) => ExtensionByContentType[contentType];

    /// <summary>
    /// Kiểm chữ ký nội dung ngay ở tầng Service (trước khi tạo bản ghi/lưu file) rồi tua stream về vị trí cũ.
    /// Stream không tua được (hiếm — IFormFile và MemoryStream đều tua được) thì để <c>LocalFileStorage</c> kiểm lại lúc ghi.
    /// </summary>
    public static void ValidateContent(Stream content, string contentType)
    {
        if (!content.CanSeek) return;
        var start = content.Position;
        var header = new byte[SignatureLength];
        var read = 0;
        while (read < header.Length)
        {
            var n = content.Read(header, read, header.Length - read);
            if (n == 0) break;
            read += n;
        }
        content.Position = start;
        if (!HasValidSignature(header.AsSpan(0, read), contentType))
            throw new BusinessException("File không phải ảnh JPG/PNG/WebP hợp lệ.");
    }

    /// <summary>Số byte đầu file cần đọc để nhận dạng (WebP cần 12: "RIFF" + 4 byte kích thước + "WEBP").</summary>
    public const int SignatureLength = 12;

    /// <summary>
    /// Nội dung file có đúng là ảnh khai báo không ("magic bytes") — <c>Content-Type</c> do client tự khai nên không đủ tin:
    /// đổi tên một file HTML/script thành .png vẫn qua được bước kiểm loại. Chặn ở đây để không lưu nội dung lạ lên máy chủ.
    /// </summary>
    public static bool HasValidSignature(ReadOnlySpan<byte> header, string contentType)
    {
        switch (contentType.ToLowerInvariant())
        {
            case "image/jpeg":
                return header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
            case "image/png":
                return header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
            case "image/webp":
                return header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8);
            default:
                return false;
        }
    }
}
