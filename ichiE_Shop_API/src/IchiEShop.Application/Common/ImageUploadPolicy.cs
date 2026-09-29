namespace IchiEShop.Application.Common;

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
}
