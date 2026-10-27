namespace IchiEShop.Catalog.Application.DTOs;

public class ProductDetailDto : ProductDto
{
    public string? Description { get; set; }
    public string? Material { get; set; }
    public List<string> Images { get; set; } = new();

    /// <summary>Biến thể hàng mới đang bật (Phiên bản × Màu), theo Position — rỗng nếu sản phẩm không có biến thể.</summary>
    public List<ProductVariantDto> Variants { get; set; } = new();

    /// <summary>Hàng cũ: các món Chợ 2nd đang bán gắn với sản phẩm này.</summary>
    public List<UsedOptionDto> UsedOptions { get; set; } = new();
}
