using IchiEShop.Application.DTOs;

namespace IchiEShop.WebMvc.Services;

/// <summary>
/// Chi tiết sản phẩm cho trang Chi tiết / giỏ hàng. Từ microservice G4, thông tin sản phẩm nằm ở Catalog service còn hàng cũ
/// (Chợ 2nd) nằm ở Core — MVC gọi cả hai qua Gateway rồi ghép <see cref="ProductDetailDto.UsedOptions"/>.
/// </summary>
public static class ProductDetailLoader
{
    public static async Task<ProductDetailDto?> GetDetailWithUsedAsync(this ApiClient api, int productId)
    {
        var p = await api.GetAsync<ProductDetailDto>($"api/products/{productId}");
        if (p is null) return null;
        // Core lỗi / tạm ngừng: vẫn hiện sản phẩm, chỉ thiếu mục hàng cũ.
        p.UsedOptions = (await api.FetchUsedOptionsAsync(p.Slug)).Data ?? new();
        return p;
    }

    public static Task<(ApiFetch Status, List<UsedOptionDto>? Data)> FetchUsedOptionsAsync(this ApiClient api, string slug) =>
        api.FetchAsync<List<UsedOptionDto>>($"api/consignment/used-options?slug={Uri.EscapeDataString(slug)}");
}
