namespace IchiEShop.Entity.Models;

public class ContactRequest
{
    public int Id { get; set; }
    public string? Code { get; set; }
    public string FullName { get; set; } = null!;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Subject { get; set; }
    public string Message { get; set; } = null!;
    public string Status { get; set; } = "New";
    public string? AssignedTo { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public ApplicationUser? AssignedUser { get; set; }
}
