namespace IchiEShop.Application.DTOs;

public class ContactRequestDto
{
    public int Id { get; set; }
    public string? Code { get; set; }
    public string FullName { get; set; } = null!;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Subject { get; set; }
    public string Message { get; set; } = null!;
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}
