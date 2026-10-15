namespace IchiEShop.WebMvc.Models;

/// <summary>Một dòng giỏ hàng trong session. Cùng sản phẩm nhưng khác biến thể / khác món 2nd là các dòng riêng.</summary>
public class CartItem
{
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    public int? ConsignmentItemId { get; set; }
    public int Quantity { get; set; }

    /// <summary>Khóa dòng dùng cho tăng/giảm/xóa: "productId:variantId:consignmentItemId" (phần trống để rỗng).</summary>
    public string Key => MakeKey(ProductId, VariantId, ConsignmentItemId);

    public static string MakeKey(int productId, int? variantId, int? consignmentItemId) =>
        $"{productId}:{variantId}:{consignmentItemId}";
}
