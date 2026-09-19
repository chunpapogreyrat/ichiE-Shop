using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Controllers;

public class CartController : Controller
{
    private readonly CartService _cart;
    private readonly ApiClient _api;

    public CartController(CartService cart, ApiClient api)
    {
        _cart = cart;
        _api = api;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new CartVm();
        foreach (var it in _cart.GetItems())
        {
            var p = await _api.GetAsync<ProductDetailDto>($"api/products/{it.ProductId}");
            if (p is null) continue;
            vm.Lines.Add(new CartLine
            {
                ProductId = p.Id,
                Name = p.Name,
                Image = p.PrimaryImageUrl,
                Price = p.SalePrice ?? p.Price,
                Quantity = it.Quantity
            });
        }
        return View(vm);
    }

    [HttpPost]
    public IActionResult Add(int productId, int quantity = 1)
    {
        _cart.Add(productId, quantity);
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Update(int productId, int quantity)
    {
        _cart.Update(productId, quantity);
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Remove(int productId)
    {
        _cart.Remove(productId);
        return RedirectToAction("Index");
    }
}
