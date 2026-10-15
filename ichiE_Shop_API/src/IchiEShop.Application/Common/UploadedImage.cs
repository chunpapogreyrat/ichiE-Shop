namespace IchiEShop.Application.Common;

/// <summary>Một ảnh khách gửi kèm form (bài viết cộng đồng, ký gửi đồ cũ) — tầng Service không phụ thuộc IFormFile.</summary>
public record UploadedImage(Stream Content, string ContentType, long Length);

public static class SubmissionImages
{
    /// <summary>Số ảnh tối đa mỗi lần gửi — khớp chữ "tối đa 6" trên form của thiết kế.</summary>
    public const int MaxCount = 6;

    /// <summary>Kiểm TOÀN BỘ ảnh trước khi lưu bất cứ thứ gì — tránh lưu bài/món rồi mới phát hiện ảnh thứ 5 sai định dạng.</summary>
    public static void ValidateAll(IReadOnlyCollection<UploadedImage>? images)
    {
        if (images is null || images.Count == 0) return;
        if (images.Count > MaxCount) throw new BusinessException($"Chỉ gửi tối đa {MaxCount} ảnh.");
        foreach (var img in images)
        {
            ImageUploadPolicy.Validate(img.ContentType, img.Length);
            ImageUploadPolicy.ValidateContent(img.Content, img.ContentType);
        }
    }
}
