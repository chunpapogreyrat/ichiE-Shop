using IchiEShop.Application.DTOs;

namespace IchiEShop.Application.Interfaces.Services;

public interface IConsignmentService
{
    Task<IReadOnlyList<ConsignmentItemDto>> GetSellingAsync();

    /// <summary>Hàng cũ của một sản phẩm: các món Chợ 2nd đang bán gắn với slug đó (trang chi tiết + giỏ hàng ghép vào).</summary>
    Task<IReadOnlyList<UsedOptionDto>> GetUsedOptionsAsync(string slug);
    Task<ConsignmentItemDto> SubmitAsync(SubmitConsignmentDto dto, IReadOnlyCollection<IchiEShop.Application.Common.UploadedImage>? images = null);

    Task<PagedResult<ConsignmentAdminDto>> GetPagedAdminAsync(ConsignmentQueryParams query);
    Task<ConsignmentAdminDto?> GetAdminByIdAsync(int id);
    Task<ConsignmentAdminDto?> ApproveAsync(int id, decimal usedPrice, string? baseProductSlug = null);
    Task<ConsignmentAdminDto?> UpdateStatusAsync(int id, string status);
}
