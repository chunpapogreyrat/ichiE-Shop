using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

public class RevenueServiceTests
{
    private static readonly DateTime AsOf = new(2026, 9, 15);

    private static void SeedOrder(TestDbContext ctx, DateTime createdAt, string status, decimal total, bool deleted = false)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        ctx.Set<Order>().Add(new Order
        {
            OrderCode = "T-" + uid,
            RecipientName = "Test",
            RecipientPhone = "0900000000",
            ShippingAddress = "Addr",
            Subtotal = total,
            GrandTotal = total,
            OrderStatus = status,
            CreatedAt = createdAt,
            IsDeleted = deleted,
            RowVersion = new byte[8]
        });
        ctx.SaveChanges();
    }

    [Fact]
    public async Task GetReport_NoOrders_ReturnsContinuousZeroMonths()
    {
        var (_, uow) = TestUnitOfWork.Create();

        var report = await new RevenueService(uow).GetReportAsync(3, AsOf);

        Assert.Equal(new[] { (2026, 7), (2026, 8), (2026, 9) }, report.Months.Select(m => (m.Year, m.Month)).ToArray());
        Assert.All(report.Months, m => { Assert.Equal(0m, m.Revenue); Assert.Null(m.GrowthPercent); });
        Assert.Equal(0m, report.TotalRevenue);
        Assert.Equal(0m, report.AverageOrderValue);
    }

    [Fact]
    public async Task GetReport_OnlyCompletedCountsAsRevenue_CancelledAndDeletedIgnored()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedOrder(ctx, new DateTime(2026, 9, 2), "Completed", 1_000_000m);
        SeedOrder(ctx, new DateTime(2026, 9, 3), "Completed", 500_000m);
        SeedOrder(ctx, new DateTime(2026, 9, 4), "Cancelled", 9_000_000m);
        SeedOrder(ctx, new DateTime(2026, 9, 5), "Completed", 7_000_000m, deleted: true);

        var report = await new RevenueService(uow).GetReportAsync(1, AsOf);

        var sep = Assert.Single(report.Months);
        Assert.Equal(1_500_000m, sep.Revenue);
        Assert.Equal(2, sep.CompletedOrders);
        Assert.Equal(3, sep.TotalOrders);            // Completed×2 + Cancelled (đơn xóa mềm bị loại)
        Assert.Equal(750_000m, report.AverageOrderValue);
        Assert.Equal(0m, report.PipelineRevenue);
    }

    [Fact]
    public async Task GetReport_GrowthIsMonthOverMonth_AndNullWhenPreviousIsZero()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedOrder(ctx, new DateTime(2026, 6, 10), "Completed", 1_000_000m);   // tháng trước cửa sổ, chỉ dùng tính growth
        SeedOrder(ctx, new DateTime(2026, 7, 10), "Completed", 1_500_000m);   // +50%
        // tháng 8: không có doanh thu → -100%
        SeedOrder(ctx, new DateTime(2026, 9, 10), "Completed", 2_000_000m);   // prev = 0 → null

        var report = await new RevenueService(uow).GetReportAsync(3, AsOf);

        Assert.Equal(50m, report.Months[0].GrowthPercent);
        Assert.Equal(-100m, report.Months[1].GrowthPercent);
        Assert.Null(report.Months[2].GrowthPercent);
        // Tháng 6 nằm ngoài cửa sổ 3 tháng nên không cộng vào tổng.
        Assert.Equal(3_500_000m, report.TotalRevenue);
    }

    [Fact]
    public async Task GetReport_PipelineCountsOpenOrdersInWindowOnly()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedOrder(ctx, new DateTime(2026, 9, 1), "Pending", 100_000m);
        SeedOrder(ctx, new DateTime(2026, 9, 2), "Confirmed", 200_000m);
        SeedOrder(ctx, new DateTime(2026, 9, 3), "Delivering", 300_000m);
        SeedOrder(ctx, new DateTime(2026, 9, 4), "Completed", 400_000m);
        SeedOrder(ctx, new DateTime(2025, 1, 4), "Pending", 999_000m);        // ngoài cửa sổ

        var report = await new RevenueService(uow).GetReportAsync(3, AsOf);

        Assert.Equal(600_000m, report.PipelineRevenue);
        Assert.Equal(3, report.PipelineOrders);
        Assert.Equal(400_000m, report.TotalRevenue);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(999, 24)]
    public async Task GetReport_ClampsMonthsRange(int input, int expected)
    {
        var (_, uow) = TestUnitOfWork.Create();

        var report = await new RevenueService(uow).GetReportAsync(input, AsOf);

        Assert.Equal(expected, report.Months.Count);
    }
}
