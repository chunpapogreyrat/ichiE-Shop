using IchiEShop.Application.DTOs;

namespace IchiEShop.WebMvc.Models;

public class HomeIndexVm
{
    /// <summary>Banner đang bật, theo Position (Sprint B5 — trước là 7 ảnh viết cứng trong view).</summary>
    public IReadOnlyList<BannerDto> Banners { get; set; } = new List<BannerDto>();

    public IReadOnlyList<ProductDto> NewArrivals { get; set; } = new List<ProductDto>();

    /// <summary>Hàng New/PreOrder không nằm trong <see cref="NewArrivals"/> — render sẵn nhưng ẩn, chỉ hiện khi khách bấm
    /// tab "Hàng mới"/"Pre-order" (trước đây 2 tab chỉ lọc trong 8 sản phẩm mới nhất nên gần như luôn trống).</summary>
    public IReadOnlyList<ProductDto> StatusPicks { get; set; } = new List<ProductDto>();
    public IReadOnlyList<ProductDto> Deals { get; set; } = new List<ProductDto>();
    public IReadOnlyList<SeriesDto> Series { get; set; } = new List<SeriesDto>();
}
