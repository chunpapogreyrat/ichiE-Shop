namespace IchiEShop.Catalog.Test.TestSupport;

/// <summary>
/// Nội dung "ảnh" giả có đúng chữ ký (magic bytes) của loại khai báo — máy chủ kiểm chữ ký từ audit 2026-10-16,
/// nên test không được gửi mảng byte toàn số 0 với Content-Type ảnh nữa. Loại không phải ảnh trả byte rác.
/// </summary>
public static class TestImage
{
    public static byte[] Bytes(string contentType = "image/jpeg", int length = 100)
    {
        byte[] header = contentType switch
        {
            "image/jpeg" => new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 },
            "image/png" => new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A },
            "image/webp" => new byte[] { 0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50 },
            _ => Array.Empty<byte>()
        };
        var data = new byte[Math.Max(length, header.Length)];
        header.CopyTo(data, 0);
        return data;
    }

    public static Stream Stream(string contentType = "image/jpeg", int length = 100) => new MemoryStream(Bytes(contentType, length));
}
