namespace IchiEShop.Entity.Models;

public class ConsignmentImage
{
    public int Id { get; set; }
    public int ConsignmentItemId { get; set; }
    public string ImageUrl { get; set; } = null!;
    public int Position { get; set; }
    public ConsignmentItem Item { get; set; } = null!;
}
