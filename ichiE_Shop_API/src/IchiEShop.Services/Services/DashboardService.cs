using IchiEShop.UserDirectory;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class DashboardService : IDashboardService
{
    /// <summary>Tồn kho ≤ ngưỡng này (và &gt; 0) được tính là "sắp hết hàng".</summary>
    public const int LowStockThreshold = IchiEShop.Application.Common.InventoryRules.LowStockThreshold;

    private const int RecentOrderCount = 5;
    private const string CustomerRole = "Customer";

    private readonly IUnitOfWork _uow;
    private readonly IRevenueService _revenue;
    private readonly IOrderService _orders;

    public DashboardService(IUnitOfWork uow, IRevenueService revenue, IOrderService orders)
    {
        _uow = uow;
        _revenue = revenue;
        _orders = orders;
    }

    public async Task<NotificationSummaryDto> GetNotificationsAsync() => new()
    {
        PendingOrders = await _uow.Repository<Order>().Entities.CountAsync(o => o.OrderStatus == "Pending"),
        RefundsDue = await _uow.Repository<Order>().Entities.CountAsync(o =>
            o.OrderStatus == PaymentStatuses.CancelledOrder && o.PaymentStatus == PaymentStatuses.Paid),
        NewContacts = await _uow.Repository<ContactRequest>().Entities.CountAsync(c => c.Status == "New"),
        PendingPosts = await _uow.Repository<BlogPost>().Entities.CountAsync(p => p.Status == "Pending"),
        WaitingComments = await _uow.Repository<ProductComment>().Entities.CountAsync(ProductCommentService.WaitingThread),
        PendingConsignments = await _uow.Repository<ConsignmentItem>().Entities.CountAsync(c => c.Status == "PendingPricing")
    };

    public async Task<DashboardSummaryDto> GetSummaryAsync(bool includeRevenue, DateTime? asOf = null)
    {
        var now = asOf ?? DateTime.UtcNow;
        var today = now.Date;
        var summary = new DashboardSummaryDto { LowStockThreshold = LowStockThreshold };

        if (includeRevenue)
        {
            var month = (await _revenue.GetReportAsync(1, now)).Months.Single();
            summary.RevenueThisMonth = month.Revenue;
            summary.CompletedOrdersThisMonth = month.CompletedOrders;
        }

        var orders = _uow.Repository<Order>().Entities.AsNoTracking();
        summary.PendingOrders = await orders.CountAsync(o => o.OrderStatus == "Pending");
        summary.OrdersToday = await orders.CountAsync(o => o.CreatedAt >= today && o.CreatedAt < today.AddDays(1));

        var products = _uow.Repository<CatalogProduct>().Entities.AsNoTracking();   // bản sao danh mục (G4)
        summary.ProductsInStock = await products.CountAsync(p => p.StockQuantity > 0);
        summary.LowStockProducts = await products.CountAsync(p => p.StockQuantity > 0 && p.StockQuantity <= LowStockThreshold);

        await FillCustomersAsync(summary, now);
        summary.CategoryShares = await GetCategorySharesAsync();
        summary.RecentOrders = (await _orders.GetPagedAsync(new OrderQueryParams { Page = 1, PageSize = RecentOrderCount })).Items.ToList();
        summary.Notifications = await GetNotificationsAsync();
        return summary;
    }

    private async Task FillCustomersAsync(DashboardSummaryDto summary, DateTime now)
    {
        // Tài khoản ở Identity service; Core đếm trên bản sao UserDirectory (cập nhật bằng sự kiện — microservice G2).
        var customers = _uow.Repository<UserAccount>().Entities.AsNoTracking().Where(u => u.Role == CustomerRole);
        summary.Customers = await customers.CountAsync();
        var since = now.AddDays(-30);
        summary.NewCustomers30Days = await customers.CountAsync(u => u.CreatedAt >= since);
    }

    /// <summary>
    /// % đơn (trừ đơn đã hủy) có chứa ít nhất một sản phẩm thuộc từng danh mục — nên tổng các % có thể vượt 100
    /// (một đơn có thể gồm nhiều nhóm hàng), đúng ý nghĩa "tỉ trọng đơn theo nhóm sản phẩm" của thiết kế.
    /// </summary>
    private async Task<List<CategoryShareDto>> GetCategorySharesAsync()
    {
        var lines = await _uow.Repository<OrderItem>().Entities.AsNoTracking()
            .Where(i => i.ProductId != null && i.Order.OrderStatus != "Cancelled")
            .Select(i => new { i.OrderId, ProductId = i.ProductId!.Value })
            .ToListAsync();

        var totalOrders = await _uow.Repository<Order>().Entities.AsNoTracking()
            .CountAsync(o => o.OrderStatus != "Cancelled");

        // IgnoreQueryFilters: dòng đơn của sản phẩm đã xóa mềm vẫn thuộc về danh mục cũ của nó.
        var productIds = lines.Select(l => l.ProductId).Distinct().ToList();
        var categoryOf = await _uow.Repository<CatalogProduct>().Entities.IgnoreQueryFilters().AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .Select(p => new { p.Id, p.CategoryId })
            .ToDictionaryAsync(p => p.Id, p => p.CategoryId);

        var ordersPerCategory = lines
            .Where(l => categoryOf.ContainsKey(l.ProductId))
            .GroupBy(l => categoryOf[l.ProductId])
            .ToDictionary(g => g.Key, g => g.Select(l => l.OrderId).Distinct().Count());

        var categories = await _uow.Repository<CatalogCategory>().Entities.AsNoTracking()
            .OrderBy(c => c.Position).ThenBy(c => c.Id).ToListAsync();

        return categories
            .Select(c =>
            {
                var n = ordersPerCategory.GetValueOrDefault(c.Id);
                return new CategoryShareDto
                {
                    CategoryId = c.Id,
                    Title = c.Title,
                    Orders = n,
                    Percent = totalOrders == 0 ? 0 : (int)Math.Round(n * 100.0 / totalOrders)
                };
            })
            .OrderByDescending(s => s.Percent).ThenBy(s => s.CategoryId)
            .ToList();
    }
}
