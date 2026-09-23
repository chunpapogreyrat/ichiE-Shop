using IchiEShop.Application.DTOs;

namespace IchiEShop.WebMvc.Models;

public class ProfileVm
{
    public AuthResponseDto Me { get; set; } = null!;
    public List<OrderSummaryDto> Orders { get; set; } = new();
    public int TotalOrders { get; set; }
    public int ShippingOrders { get; set; }
    public int CompletedOrders { get; set; }
}
