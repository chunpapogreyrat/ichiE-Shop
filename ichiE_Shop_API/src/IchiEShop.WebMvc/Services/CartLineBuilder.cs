using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;

namespace IchiEShop.WebMvc.Services;

/// <summary>
/// Dựng các dòng giỏ hàng (giá, tên, ảnh, biến thể) từ giỏ trong session + dữ liệu thật của API — dùng chung cho
/// trang Giỏ, ngăn giỏ và Thanh toán (trước đây CartController và CheckoutController mỗi bên tự viết một bản).
/// Giá luôn lấy lại từ API (không tin giá lưu trong session); dòng có biến thể đã tắt/món 2nd đã bán bị bỏ khỏi giỏ.
/// Chỉ bỏ khi API trả lời chắc chắn là không còn bán. API lỗi tạm thời thì giữ dòng trong cookie và đếm vào
/// <see cref="CartVm.Unloaded"/>: trang nào cũng hỏi giỏ, nên xóa lúc đó là khách mất sạch giỏ chỉ vì shop khởi động lại.
/// </summary>
public class CartLineBuilder
{
    private readonly CartService _cart;
    private readonly ApiClient _api;

    public CartLineBuilder(CartService cart, ApiClient api)
    {
        _cart = cart;
        _api = api;
    }

    /// <summary>Giỏ kèm giá hiện tại, chưa tính mã giảm giá.</summary>
    public async Task<CartVm> BuildAsync()
    {
        var cart = new CartVm();
        var items = _cart.GetItems();
        // Hỏi song song: dịch vụ sản phẩm ngừng thì mỗi lần hỏi có thể chờ hơn 10 giây, giỏ nhiều món không được cộng dồn.
        var products = (await Task.WhenAll(items.GroupBy(i => i.ProductId)
                .Select(g => LoadAsync(g.Key, needUsed: g.Any(i => i.ConsignmentItemId.HasValue)))))
            .ToDictionary(p => p.Id);
        foreach (var it in items)
        {
            var product = products[it.ProductId];
            if (product.Status == ApiFetch.Failed || (product.UsedFailed && it.ConsignmentItemId.HasValue))
            {
                cart.Unloaded += it.Quantity;
                continue;
            }
            var line = product.Data is { } p ? ToLine(p, it) : null;
            if (line is null) _cart.Remove(it.Key);   // sản phẩm/biến thể không còn bán, món 2nd đã có người mua → bỏ khỏi giỏ
            else cart.Lines.Add(line);
        }
        return cart;
    }

    /// <param name="needUsed">Giỏ có món 2nd của sản phẩm này: cần thêm danh sách hàng cũ (Core) để lấy giá từng món.</param>
    private async Task<(int Id, ApiFetch Status, ProductDetailDto? Data, bool UsedFailed)> LoadAsync(int productId, bool needUsed)
    {
        var (status, product) = await _api.FetchAsync<ProductDetailDto>($"api/products/{productId}");
        if (product is null || !needUsed) return (productId, status, product, false);
        var (usedStatus, used) = await _api.FetchUsedOptionsAsync(product.Slug);
        product.UsedOptions = used ?? new();
        return (productId, status, product, usedStatus == ApiFetch.Failed);
    }

    private static CartLine? ToLine(ProductDetailDto p, CartItem it)
    {
        var line = new CartLine
        {
            ProductId = p.Id,
            Name = p.Name,
            Image = p.PrimaryImageUrl,
            Price = p.SalePrice ?? p.Price,
            OldPrice = ProductPriceView.Old(p),
            ProductStatus = p.ProductStatus,
            Grade = p.Grade,
            Scale = p.Scale,
            Quantity = it.Quantity,
            Stock = p.StockQuantity
        };

        if (it.ConsignmentItemId.HasValue)
        {
            var used = p.UsedOptions.FirstOrDefault(u => u.ConsignmentItemId == it.ConsignmentItemId.Value);
            if (used is null) return null;
            line.ConsignmentItemId = used.ConsignmentItemId;
            line.VariantName = "Hàng 2nd · " + used.ConditionLabel;
            line.Price = used.Price;
            line.OldPrice = used.OriginalPrice;
            line.Image = used.ImageUrl ?? line.Image;
            line.Quantity = 1;
            line.Stock = 1;
            return line;
        }

        if (it.VariantId.HasValue)
        {
            var v = p.Variants.FirstOrDefault(x => x.Id == it.VariantId.Value);
            if (v is null) return null;
            line.VariantId = v.Id;
            line.VariantName = v.Label;
            line.Price = v.EffectivePrice;
            line.OldPrice = ProductPriceView.Old(p, v);
            line.Stock = v.StockQuantity;
            line.Image = v.ImageUrl ?? line.Image;
            return line;
        }

        // Dòng cũ không có biến thể nhưng sản phẩm nay đã có biến thể → khách phải chọn lại trên trang chi tiết.
        return p.Variants.Count > 0 ? null : line;
    }
}
