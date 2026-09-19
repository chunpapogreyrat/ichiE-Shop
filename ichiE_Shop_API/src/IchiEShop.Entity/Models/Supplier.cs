namespace IchiEShop.Entity.Models;

public class Supplier
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? ContactGroup { get; set; }
    public string? Address { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Country { get; set; }
    public DateTime? ContractExpiry { get; set; }
    public string Status { get; set; } = "Active";
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
