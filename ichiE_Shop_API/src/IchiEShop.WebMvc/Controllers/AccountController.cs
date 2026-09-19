using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

[Authorize]
public class AccountController : Controller
{
    private readonly ApiClient _api;
    public AccountController(ApiClient api) => _api = api;

    public async Task<IActionResult> MyOrders()
    {
        var orders = await _api.GetAsync<List<OrderSummaryDto>>("api/orders/mine") ?? new List<OrderSummaryDto>();
        return View(orders);
    }

    public async Task<IActionResult> Profile()
    {
        var me = await _api.GetAsync<AuthResponseDto>("api/auth/me");
        if (me is null) return RedirectToAction("Login", "Auth");
        return View(me);
    }

    public async Task<IActionResult> OrderDetail(string? code, string? id = null)
    {
        var actualCode = !string.IsNullOrWhiteSpace(code) ? code : id;
        if (string.IsNullOrWhiteSpace(actualCode)) return NotFound();
        var order = await _api.GetAsync<OrderDto>($"api/orders/{actualCode}");
        if (order is null) return NotFound();
        return View(order);
    }
}
