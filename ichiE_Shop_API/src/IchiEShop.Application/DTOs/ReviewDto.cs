namespace IchiEShop.Application.DTOs;

public class ReviewDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string? AuthorName { get; set; }
    public int Rating { get; set; }
    public string? Content { get; set; }
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}
