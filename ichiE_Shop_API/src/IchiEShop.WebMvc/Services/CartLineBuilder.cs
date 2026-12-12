using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;

namespace IchiEShop.WebMvc.Services;

/// <summary>
/// Dựng các dòng giỏ hàng (giá, tên, ảnh, biến thể) từ giỏ trong session + dữ liệu thật của API — dùng chung cho
/// trang Giỏ, ngăn giỏ và Thanh toán (trước đây CartController và CheckoutController mỗi bên tự viết một bản).
/// Giá luôn lấy lại từ API (không tin giá lưu trong session); dòng có biến thể đã tắt/món 2nd đã bán bị bỏ khỏi giỏ.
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

    public async Task<List<CartLine>> BuildAsync()
    {
        var lines = new List<CartLine>();
        var cache = new Dictionary<int, ProductDetailDto?>();
        var items = _cart.GetItems();
        // Sản phẩm có món 2nd trong giỏ: cần thêm danh sách hàng cũ (Core) để lấy giá từng món.
        var needUsed = items.Where(i => i.ConsignmentItemId.HasValue).Select(i => i.ProductId).ToHashSet();
        foreach (var it in items)
        {
            if (!cache.TryGetValue(it.ProductId, out var p))
                cache[it.ProductId] = p = needUsed.Contains(it.ProductId)
                    ? await _api.GetDetailWithUsedAsync(it.ProductId)
                    : await _api.GetAsync<ProductDetailDto>($"api/products/{it.ProductId}");
            var line = p is null ? null : ToLine(p, it);
            if (line is null)
            {
                _cart.Remove(it.Key);   // sản phẩm/biến thể không còn bán, món 2nd đã có người mua → bỏ khỏi giỏ
                continue;
            }
            lines.Add(line);
        }
        return lines;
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
