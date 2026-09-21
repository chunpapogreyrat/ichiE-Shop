namespace IchiEShop.Application.DTOs;

public class SeriesDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? Icon { get; set; }
    public bool IsActive { get; set; }
}
