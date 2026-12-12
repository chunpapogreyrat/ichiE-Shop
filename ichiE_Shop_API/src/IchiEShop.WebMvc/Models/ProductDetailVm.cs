using IchiEShop.Application.DTOs;

namespace IchiEShop.WebMvc.Models;

public class ProductDetailVm
{
    public ProductDetailDto Product { get; set; } = null!;
    public List<ReviewDto> Reviews { get; set; } = new();
    public ProductCommentsVm Comments { get; set; } = new();
    public List<ProductDto> Related { get; set; } = new();

    /// <summary>Khách chưa đăng nhập → false (hiện lời mời đăng nhập thay cho form đánh giá).</summary>
    public bool IsAuthenticated { get; set; }

    /// <summary>Chỉ có khi đã đăng nhập: được đánh giá không (đã mua + chưa đánh giá) và lý do nếu không.</summary>
    public ReviewEligibilityDto? ReviewEligibility { get; set; }
}
