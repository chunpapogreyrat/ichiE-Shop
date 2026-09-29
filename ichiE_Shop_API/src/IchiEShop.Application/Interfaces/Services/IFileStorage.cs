namespace IchiEShop.Application.Interfaces.Services;

/// <summary>Lưu/xóa file ảnh trên đĩa và trả về URL công khai — dùng chung cho ảnh sản phẩm, bài viết cộng đồng,
/// ký gửi (Sprint B4). Bản hiện tại lưu cục bộ vào <c>wwwroot/uploads/…</c> của chính Web API và phục vụ qua
/// <c>app.UseStaticFiles()</c>; đổi bản cài đặt (vd S3, Azure Blob) là đủ để chuyển hạ tầng lưu trữ.</summary>
public interface IFileStorage
{
    /// <summary>Lưu ảnh vào <c>uploads/{folder}/{ownerId}/</c>, trả về URL TUYỆT ĐỐI (kèm host) để lưu thẳng vào DB.</summary>
    Task<string> SaveImageAsync(Stream content, string contentType, string folder, int ownerId);

    /// <summary>Xóa file theo URL đã lưu trước đó. Chỉ xóa nếu URL nằm trong thư mục <c>uploads/</c> do chính
    /// dịch vụ này quản lý (an toàn — không tin dữ liệu tùy ý xóa file ngoài ý muốn); URL khác (vd ảnh seed) bị bỏ qua.</summary>
    void Delete(string? imageUrl);
}
