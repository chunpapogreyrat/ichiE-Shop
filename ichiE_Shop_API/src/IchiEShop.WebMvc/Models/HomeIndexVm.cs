using IchiEShop.Application.DTOs;

namespace IchiEShop.WebMvc.Models;

public class HomeIndexVm
{
    public IReadOnlyList<ProductDto> NewArrivals { get; set; } = new List<ProductDto>();
    public IReadOnlyList<ProductDto> Deals { get; set; } = new List<ProductDto>();
    public IReadOnlyList<SeriesDto> Series { get; set; } = new List<SeriesDto>();
}
