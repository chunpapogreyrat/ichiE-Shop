namespace IchiEShop.Entity.Models;

public class Review
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string? UserId { get; set; }
    public string? AuthorName { get; set; }
    public int Rating { get; set; }
    public string? Content { get; set; }
    public string Status { get; set; } = "Approved";
    public DateTime CreatedAt { get; set; }
    public Product Product { get; set; } = null!;
    public ApplicationUser? User { get; set; }
}
