namespace IchiEShop.Application.DTOs;

public class BannerDto
{
    public int Id { get; set; }
    public string ImageUrl { get; set; } = null!;
    public string? Alt { get; set; }
    public string? LinkUrl { get; set; }
    public int Position { get; set; }
    public bool IsActive { get; set; }
}
