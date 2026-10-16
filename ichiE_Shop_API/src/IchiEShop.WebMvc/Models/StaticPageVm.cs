using IchiEShop.Application.DTOs;

namespace IchiEShop.WebMvc.Models;

public class StaticPageVm
{
    public StaticPageDto Page { get; set; } = new();
    /// <summary>Các trang tĩnh khác đang bật — cột bên "Trang khác".</summary>
    public List<StaticPageDto> Others { get; set; } = new();
}
