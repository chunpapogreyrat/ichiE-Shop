using IchiEShop.Application.DTOs;
using IchiEShop.WebMvc.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchiEShop.WebMvc.Areas.Admin.Controllers;

/// <summary>JSON nhẹ cho chuông thông báo ở topbar — gọi bằng fetch từ mọi trang admin.</summary>
public class NotificationsController : AdminBaseController
{
    private readonly ApiClient _api;
    public NotificationsController(ApiClient api) => _api = api;

    [HttpGet]
    public async Task<IActionResult> Summary()
    {
        var n = await _api.GetAsync<NotificationSummaryDto>("api/dashboard/notifications") ?? new NotificationSummaryDto();
        return Json(new
        {
            pendingOrders = n.PendingOrders,
            newContacts = n.NewContacts,
            pendingPosts = n.PendingPosts,
            waitingComments = n.WaitingComments,
            refundsDue = n.RefundsDue,
            pendingConsignments = n.PendingConsignments,
            total = n.Total
        });
    }
}
