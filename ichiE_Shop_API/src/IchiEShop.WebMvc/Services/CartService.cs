using System.Text.Json;
using IchiEShop.Application.Common;
using IchiEShop.WebMvc.Models;

namespace IchiEShop.WebMvc.Services;

public class CartService
{
    private const string Key = "cart";
    private const string CouponKey = "cart_coupon";
    private readonly IHttpContextAccessor _ctx;
    public CartService(IHttpContextAccessor ctx) => _ctx = ctx;
    private ISession Session => _ctx.HttpContext!.Session;

    public List<CartItem> GetItems()
    {
        var json = Session.GetString(Key);
        return string.IsNullOrEmpty(json) ? new() : (JsonSerializer.Deserialize<List<CartItem>>(json) ?? new());
    }
    private void Save(List<CartItem> items) => Session.SetString(Key, JsonSerializer.Serialize(items));

    /// <summary>Thêm vào giỏ. Hàng 2nd (consignmentItemId) là 1 chiếc duy nhất nên luôn giữ số lượng 1.</summary>
    public void Add(int productId, int qty, int? variantId = null, int? consignmentItemId = null)
    {
        var items = GetItems();
        var key = CartItem.MakeKey(productId, variantId, consignmentItemId);
        var it = items.FirstOrDefault(x => x.Key == key);
        if (consignmentItemId.HasValue)
        {
            if (it is null) items.Add(new CartItem { ProductId = productId, ConsignmentItemId = consignmentItemId, Quantity = 1 });
        }
        // Kẹp 1–99/dòng, cộng dồn bằng long: trước đây thêm 2.147.483.647 rồi thêm tiếp → tràn int, giỏ âm (audit 2026-10-16).
        else if (it is null) items.Add(new CartItem { ProductId = productId, VariantId = variantId, Quantity = InputRules.ClampQuantity(qty) });
        else it.Quantity = InputRules.ClampQuantity((long)it.Quantity + Math.Max(1, qty));
        Save(items);
    }
    public void Update(string key, int qty)
    {
        var items = GetItems();
        var it = items.FirstOrDefault(x => x.Key == key);
        if (it is null) return;
        if (qty <= 0) items.Remove(it); else it.Quantity = it.ConsignmentItemId.HasValue ? 1 : InputRules.ClampQuantity(qty);
        Save(items);
    }
    public void Remove(string key) { var items = GetItems(); items.RemoveAll(x => x.Key == key); Save(items); }
    public void Clear() { Session.Remove(Key); Session.Remove(CouponKey); }
    public int Count() => GetItems().Sum(x => x.Quantity);

    // Mã giảm giá đang áp dụng cho giỏ hàng (lưu song song với item, dùng chung cho Cart/Index + prefill Checkout)
    public string? GetCouponCode() => Session.GetString(CouponKey);
    public void SetCouponCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) Session.Remove(CouponKey);
        else Session.SetString(CouponKey, code.Trim().ToUpperInvariant());
    }
}
