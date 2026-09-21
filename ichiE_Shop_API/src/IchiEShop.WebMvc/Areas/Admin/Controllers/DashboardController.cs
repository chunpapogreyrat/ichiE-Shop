using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.WebMvc.Models;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

public class DashboardController : AdminBaseController
{
    private readonly ApiClient _api;

    public DashboardController(ApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index()
    {
        var paged = await _api.GetAsync<PagedResult<ProductDto>>("api/products?pageSize=1");
        var orders = await _api.GetAsync<PagedResult<OrderAdminListDto>>("api/orders?pageSize=1");
        var pendingBlog = await _api.GetAsync<PagedResult<BlogAdminListDto>>("api/blog/admin?status=Pending&pageSize=1");
        var pending2nd = await _api.GetAsync<PagedResult<ConsignmentAdminDto>>("api/consignment/admin?status=PendingPricing&pageSize=1");
        var newContact = await _api.GetAsync<PagedResult<ContactRequestDto>>("api/contact/admin?status=New&pageSize=1");
        var vm = new DashboardVm
        {
            ProductCount = paged?.TotalItems ?? 0,
            OrderCount = orders?.TotalItems ?? 0,
            PendingBlogCount = pendingBlog?.TotalItems ?? 0,
            PendingConsignmentCount = pending2nd?.TotalItems ?? 0,
            NewContactCount = newContact?.TotalItems ?? 0
        };

        return View(vm);
    }
}
