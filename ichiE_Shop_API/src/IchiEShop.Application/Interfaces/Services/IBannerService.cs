using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface IBannerService
{
    /// <summary>Banner đang bật, sắp theo <c>Position</c> — dùng cho slider trang chủ (công khai).</summary>
    Task<IReadOnlyList<BannerDto>> GetActiveAsync();

    /// <summary>Toàn bộ banner (kể cả tắt), sắp theo <c>Position</c> — dùng cho trang quản trị.</summary>
    Task<IReadOnlyList<BannerDto>> GetAllAsync();

    Task<BannerDto?> GetByIdAsync(int id);

    /// <summary>Tạo banner mới kèm ảnh (bắt buộc — banner không có ảnh thì vô nghĩa).</summary>
    Task<BannerDto> CreateAsync(Stream content, string contentType, string? alt, string? linkUrl, int position, bool isActive);

    /// <summary>Cập nhật banner; <paramref name="newContent"/> null thì giữ nguyên ảnh cũ.</summary>
    Task<BannerDto?> UpdateAsync(int id, string? alt, string? linkUrl, int position, bool isActive, Stream? newContent, string? newContentType);

    /// <summary>Xóa hẳn (không soft-delete — banner là bảng cấu hình hiển thị, không phải dữ liệu nghiệp vụ cần giữ lịch sử).</summary>
    Task<bool> DeleteAsync(int id);
}
