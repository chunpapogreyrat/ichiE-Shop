namespace IchiEShop.Entity.Models;

public class Wishlist
{
    public string UserId { get; set; } = null!;
    public int ProductId { get; set; }
    public DateTime CreatedAt { get; set; }
    public ApplicationUser? User { get; set; }
    public Product? Product { get; set; }
}
