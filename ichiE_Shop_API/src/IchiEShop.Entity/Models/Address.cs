namespace IchiEShop.Entity.Models;

public class Address
{
    public int Id { get; set; }
    public string UserId { get; set; } = null!;
    public string RecipientName { get; set; } = null!;
    public string? Phone { get; set; }
    public string? Province { get; set; }
    public string? District { get; set; }
    public string? Ward { get; set; }
    public string AddressLine { get; set; } = null!;
    public bool IsDefault { get; set; }
    public ApplicationUser? User { get; set; }
}
