using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

public class HomeController : Controller
{
    private readonly ApiClient _api;
    public HomeController(ApiClient api) => _api = api;

    public async Task<IActionResult> Index()
    {
        var paged = await _api.GetAsync<PagedResult<ProductDto>>("api/products?pageSize=8&sort=newest");
        return View(paged?.Items ?? new List<ProductDto>());
    }

    public IActionResult About() => View();

    [HttpGet]
    public IActionResult Contact() => View(new ContactVm());

    [HttpPost]
    public async Task<IActionResult> Contact(ContactVm vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var (ok, data, error) = await _api.PostAsync<ContactRequestDto>("api/contact",
            new { fullName = vm.FullName, email = vm.Email, phone = vm.Phone, subject = vm.Subject, message = vm.Message });
        if (!ok) { ModelState.AddModelError(string.Empty, error ?? "Gửi liên hệ thất bại."); return View(vm); }
        TempData["ContactCode"] = data?.Code ?? "OK";
        return RedirectToAction(nameof(Contact));
    }

    public IActionResult Error() => View();
}
