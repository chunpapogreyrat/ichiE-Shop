namespace IchiEShop.Application.DTOs;

public class CreateReviewDto
{
    public int ProductId { get; set; }
    public string? AuthorName { get; set; }
    public int Rating { get; set; }
    public string? Content { get; set; }
}
