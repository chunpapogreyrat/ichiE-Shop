using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;

namespace IchiEShop.Application.Interfaces.Services;

public interface IConsignmentService
{
    Task<IReadOnlyList<ConsignmentItemDto>> GetSellingAsync();
    Task<ConsignmentItemDto> SubmitAsync(SubmitConsignmentDto dto, IReadOnlyCollection<IchiEShop.Application.Common.UploadedImage>? images = null);

    Task<PagedResult<ConsignmentAdminDto>> GetPagedAdminAsync(ConsignmentQueryParams query);
    Task<ConsignmentAdminDto?> GetAdminByIdAsync(int id);
    Task<ConsignmentAdminDto?> ApproveAsync(int id, decimal usedPrice, string? baseProductSlug = null);
    Task<ConsignmentAdminDto?> UpdateStatusAsync(int id, string status);
}
