namespace IchiEShop.WebMvc.Models;

public class CartLine
{
    public int ProductId { get; set; }
    public string Name { get; set; } = "";
    public string? Image { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal => Price * Quantity;
}

public class CartVm
{
    public List<CartLine> Lines { get; set; } = new();
    public decimal Subtotal => Lines.Sum(l => l.LineTotal);
}
