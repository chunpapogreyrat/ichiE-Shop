namespace IchiEShop.Application.DTOs;

public class OrderItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public int? VariantId { get; set; }
    public int? ConsignmentItemId { get; set; }
    public string? VariantName { get; set; }
    public string? SKU { get; set; }
    public string? ImageUrl { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}
