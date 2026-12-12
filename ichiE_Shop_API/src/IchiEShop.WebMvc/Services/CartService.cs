using IchiEShop.Application.Common;
using IchiEShop.WebMvc.Models;
using Microsoft.AspNetCore.DataProtection;

namespace IchiEShop.WebMvc.Services;

/// <summary>
/// Giỏ hàng + mã giảm giá đang áp, lưu trong cookie <c>ichie_cart</c> đã mã hóa bằng Data Protection (R28).
/// Trước đây nằm trong Session bộ nhớ của MVC → khởi động lại server / recycle Application Pool là khách mất giỏ;
/// giờ giỏ còn qua các lần khởi động lại và giữ 30 ngày. MVC vẫn không đụng CSDL (giỏ của khách vãng lai không có
/// tài khoản để gắn vào). Khóa Data Protection phải được lưu bền (máy dev: hồ sơ người dùng; IIS: "Load User Profile"
/// — xem docs/trien-khai.md §5), nếu không cookie cũ không giải mã được và khách thấy giỏ trống.
/// </summary>
public class CartService
{
    public const string CookieName = "ichie_cart";
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    private readonly IHttpContextAccessor _ctx;
    private readonly IDataProtector _protector;
    private CartCookieFormat.State? _state;   // đọc một lần mỗi request (scoped)

    public CartService(IHttpContextAccessor ctx, IDataProtectionProvider dataProtection)
    {
        _ctx = ctx;
        _protector = dataProtection.CreateProtector("IchiEShop.Cart.v1");
    }

    private HttpContext Http => _ctx.HttpContext!;

    private CartCookieFormat.State State
    {
        get
        {
            if (_state is not null) return _state;
            var raw = Http.Request.Cookies[CookieName];
            if (string.IsNullOrEmpty(raw)) return _state = CartCookieFormat.Empty;
            try
            {
                _state = CartCookieFormat.Deserialize(_protector.Unprotect(raw));
            }
            catch (System.Security.Cryptography.CryptographicException)
            {
                // Cookie bị sửa, hoặc khóa Data Protection đã đổi → bỏ giỏ cũ, không làm lỗi trang.
                _state = CartCookieFormat.Empty;
                if (!Http.Response.HasStarted) Http.Response.Cookies.Delete(CookieName);   // đọc lần đầu trong view → có thể đã gửi header
            }
            return _state;
        }
    }

    private void Save(CartCookieFormat.State state)
    {
        _state = state;
        if (state.Lines.Count == 0 && state.CouponCode is null)
        {
            Http.Response.Cookies.Delete(CookieName);
            return;
        }
        Http.Response.Cookies.Append(CookieName, _protector.Protect(CartCookieFormat.Serialize(state)), new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = Http.Request.IsHttps,
            Expires = DateTimeOffset.UtcNow.Add(Lifetime)
        });
    }

    private static CartItem ToItem(CartCookieFormat.Line l) => new()
    {
        ProductId = l.ProductId, VariantId = l.VariantId, ConsignmentItemId = l.ConsignmentItemId, Quantity = l.Quantity
    };

    private static CartCookieFormat.Line ToLine(CartItem i) => new(i.ProductId, i.VariantId, i.ConsignmentItemId, i.Quantity);

    public List<CartItem> GetItems() => State.Lines.Select(ToItem).ToList();

    private void SaveItems(List<CartItem> items) => Save(State with { Lines = items.Select(ToLine).ToList() });

    /// <summary>Thêm vào giỏ. Hàng 2nd (consignmentItemId) là 1 chiếc duy nhất nên luôn giữ số lượng 1.</summary>
    public void Add(int productId, int qty, int? variantId = null, int? consignmentItemId = null)
    {
        var items = GetItems();
        var key = CartItem.MakeKey(productId, variantId, consignmentItemId);
        var it = items.FirstOrDefault(x => x.Key == key);
        if (it is null && items.Count >= CartCookieFormat.MaxLines) return;   // giỏ đầy (50 dòng) — giữ cookie dưới giới hạn trình duyệt
        if (consignmentItemId.HasValue)
        {
            if (it is null) items.Add(new CartItem { ProductId = productId, ConsignmentItemId = consignmentItemId, Quantity = 1 });
        }
        // Kẹp 1–99/dòng, cộng dồn bằng long: trước đây thêm 2.147.483.647 rồi thêm tiếp → tràn int, giỏ âm (audit 2026-10-16).
        else if (it is null) items.Add(new CartItem { ProductId = productId, VariantId = variantId, Quantity = InputRules.ClampQuantity(qty) });
        else it.Quantity = InputRules.ClampQuantity((long)it.Quantity + Math.Max(1, qty));
        SaveItems(items);
    }

    public void Update(string key, int qty)
    {
        var items = GetItems();
        var it = items.FirstOrDefault(x => x.Key == key);
        if (it is null) return;
        if (qty <= 0) items.Remove(it); else it.Quantity = it.ConsignmentItemId.HasValue ? 1 : InputRules.ClampQuantity(qty);
        SaveItems(items);
    }

    public void Remove(string key) { var items = GetItems(); items.RemoveAll(x => x.Key == key); SaveItems(items); }
    public int QuantityOf(string key) => GetItems().FirstOrDefault(x => x.Key == key)?.Quantity ?? 0;
    public void Clear() => Save(CartCookieFormat.Empty);
    public int Count() => State.Lines.Sum(x => x.Quantity);

    // Mã giảm giá đang áp dụng cho giỏ hàng (lưu cùng cookie, dùng chung cho Cart/Index + prefill Checkout)
    public string? GetCouponCode() => State.CouponCode;
    public void SetCouponCode(string? code) =>
        Save(State with { CouponCode = string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToUpperInvariant() });
}
