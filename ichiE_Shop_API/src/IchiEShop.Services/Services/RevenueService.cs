using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class RevenueService : IRevenueService
{
    private static readonly string[] PipelineStatuses = { "Pending", "Confirmed", "Delivering" };

    private readonly IUnitOfWork _uow;
    public RevenueService(IUnitOfWork uow) => _uow = uow;

    public async Task<RevenueReportDto> GetReportAsync(int months = 12, DateTime? asOf = null)
    {
        months = Math.Clamp(months, 1, 24);
        var now = asOf ?? DateTime.UtcNow;
        var lastMonth = new DateTime(now.Year, now.Month, 1);
        var firstMonth = lastMonth.AddMonths(-(months - 1));
        // Lấy thêm 1 tháng đứng trước cửa sổ để tính tăng trưởng của tháng đầu tiên.
        var from = firstMonth.AddMonths(-1);
        var to = lastMonth.AddMonths(1);

        var orders = _uow.Repository<Order>().Entities.AsNoTracking();

        var monthly = await orders
            .Where(o => o.CreatedAt >= from && o.CreatedAt < to)
            .GroupBy(o => new { o.CreatedAt.Year, o.CreatedAt.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Revenue = g.Where(o => o.OrderStatus == "Completed").Sum(o => (decimal?)o.GrandTotal) ?? 0m,
                Completed = g.Count(o => o.OrderStatus == "Completed"),
                Total = g.Count()
            })
            .ToListAsync();

        var byMonth = monthly.ToDictionary(x => (x.Year, x.Month));

        (decimal revenue, int completed, int total) Get(DateTime m) =>
            byMonth.TryGetValue((m.Year, m.Month), out var x) ? (x.Revenue, x.Completed, x.Total) : (0m, 0, 0);

        var report = new RevenueReportDto { MonthsCount = months };
        var prev = Get(firstMonth.AddMonths(-1)).revenue;

        for (var m = firstMonth; m <= lastMonth; m = m.AddMonths(1))
        {
            var (revenue, completed, total) = Get(m);
            report.Months.Add(new RevenueMonthDto
            {
                Year = m.Year,
                Month = m.Month,
                Revenue = revenue,
                CompletedOrders = completed,
                TotalOrders = total,
                GrowthPercent = prev > 0 ? Math.Round((revenue - prev) / prev * 100m, 1) : null
            });
            prev = revenue;
        }

        // Số liệu tổng quan cùng cửa sổ thời gian với bảng để các con số khớp nhau.
        report.TotalRevenue = report.Months.Sum(m => m.Revenue);
        report.CompletedOrders = report.Months.Sum(m => m.CompletedOrders);
        report.TotalOrders = report.Months.Sum(m => m.TotalOrders);
        report.AverageOrderValue = report.CompletedOrders > 0
            ? Math.Round(report.TotalRevenue / report.CompletedOrders, 0)
            : 0m;

        var pipeline = await orders
            .Where(o => o.CreatedAt >= firstMonth && o.CreatedAt < to && PipelineStatuses.Contains(o.OrderStatus))
            .GroupBy(_ => 1)
            .Select(g => new { Sum = g.Sum(o => o.GrandTotal), Count = g.Count() })
            .FirstOrDefaultAsync();
        report.PipelineRevenue = pipeline?.Sum ?? 0m;
        report.PipelineOrders = pipeline?.Count ?? 0;

        return report;
    }
}
