using IchiEShop.Application.DTOs;

namespace IchiEShop.WebMvc.Models;

public class ProductDetailVm
{
    public ProductDetailDto Product { get; set; } = null!;
    public List<ReviewDto> Reviews { get; set; } = new();
    public List<ProductDto> Related { get; set; } = new();
}
