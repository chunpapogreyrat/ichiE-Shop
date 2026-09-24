namespace IchiEShop.Application.DTOs;

/// <summary>Khách có được đánh giá sản phẩm này không, và nếu không thì vì sao (hiển thị cho khách).</summary>
public class ReviewEligibilityDto
{
    public bool CanReview { get; set; }
    public string? Reason { get; set; }
}
