using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

/// <summary>Trang tĩnh công khai (CNPM FR-12): chính sách, điều khoản, hướng dẫn — nội dung do admin soạn.</summary>
public class PageController : Controller
{
    private readonly ApiClient _api;
    private readonly NavDataService _nav;

    public PageController(ApiClient api, NavDataService nav)
    {
        _api = api;
        _nav = nav;
    }

    [HttpGet("Page/{slug}")]
    public async Task<IActionResult> Index(string slug)
    {
        var page = await _api.GetAsync<StaticPageDto>($"api/pages/{Uri.EscapeDataString(slug)}");
        if (page is null) return NotFound();   // trang tắt hoặc không tồn tại → trang 404 của thiết kế

        var others = (await _nav.GetPublishedPagesAsync()).Where(p => p.Id != page.Id).ToList();
        return View(new StaticPageVm { Page = page, Others = others });
    }
}
