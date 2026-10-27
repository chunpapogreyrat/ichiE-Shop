using IchiEShop.Application.Common;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

/// <summary>Sprint B7 (ĐATN FR-07 "báo cáo", CNPM FR-13): top sản phẩm bán chạy + tồn kho thấp trong báo cáo doanh thu.</summary>
public class RevenueTopLowStockTests
{
    private static readonly DateTime AsOf = new(2026, 9, 15);

    private static CatalogProduct SeedProduct(TestDbContext ctx, string name, int stock, int sold = 0, bool deleted = false)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var p = new CatalogProduct
        {
            Id = TestIds.Next(),
            Name = name, Slug = "p-" + uid, SKU = "SKU-" + uid, CategoryId = 1, Price = 100_000m,
            StockQuantity = stock, SoldCount = sold, IsDeleted = deleted, RowVersion = new byte[8]
        };
        ctx.Set<CatalogProduct>().Add(p);
        ctx.SaveChanges();
        return p;
    }

    private static void SeedOrder(TestDbContext ctx, DateTime createdAt, string status, params (CatalogProduct P, int Qty, decimal Price)[] lines)
    {
        var uid = Guid.NewGuid().ToString("N")[..8];
        var order = new Order
        {
            OrderCode = "T-" + uid, RecipientName = "Test", RecipientPhone = "0900000000", ShippingAddress = "Addr",
            OrderStatus = status, CreatedAt = createdAt, RowVersion = new byte[8],
            Items = lines.Select(l => new OrderItem
            {
                ProductId = l.P.Id, ProductName = l.P.Name, SKU = l.P.SKU, Quantity = l.Qty, UnitPrice = l.Price, LineTotal = l.Qty * l.Price
            }).ToList()
        };
        order.Subtotal = order.GrandTotal = order.Items.Sum(i => i.LineTotal);
        ctx.Set<Order>().Add(order);
        ctx.SaveChanges();
    }

    [Fact]
    public async Task TopProducts_OnlyCompletedOrdersInWindow_SortedByQuantity()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var a = SeedProduct(ctx, "A", 50);
        var b = SeedProduct(ctx, "B", 50);
        var c = SeedProduct(ctx, "C", 50);
        SeedOrder(ctx, new DateTime(2026, 9, 1), "Completed", (a, 1, 100m), (b, 3, 50m));
        SeedOrder(ctx, new DateTime(2026, 8, 1), "Completed", (a, 1, 100m));
        SeedOrder(ctx, new DateTime(2026, 9, 2), "Pending", (c, 10, 10m));       // chưa hoàn tất → không tính
        SeedOrder(ctx, new DateTime(2026, 9, 3), "Cancelled", (c, 10, 10m));     // đã hủy → không tính
        SeedOrder(ctx, new DateTime(2025, 1, 1), "Completed", (c, 99, 10m));     // ngoài cửa sổ 12 tháng → không tính

        var report = await new RevenueService(uow).GetReportAsync(12, AsOf);

        Assert.Equal(new[] { "B", "A" }, report.TopProducts.Select(p => p.ProductName).ToArray());
        Assert.Equal(3, report.TopProducts[0].QuantitySold);
        Assert.Equal(150m, report.TopProducts[0].Revenue);
        Assert.Equal(2, report.TopProducts[1].QuantitySold);
        Assert.Equal(200m, report.TopProducts[1].Revenue);
    }

    [Fact]
    public async Task TopProducts_LimitedToTen()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        for (var i = 1; i <= 12; i++)
            SeedOrder(ctx, new DateTime(2026, 9, 1), "Completed", (SeedProduct(ctx, "P" + i, 50), i, 10m));

        var report = await new RevenueService(uow).GetReportAsync(12, AsOf);

        Assert.Equal(RevenueService.TopProductCount, report.TopProducts.Count);
        Assert.Equal("P12", report.TopProducts[0].ProductName);
    }

    [Fact]
    public async Task LowStock_AtOrBelowThreshold_IncludingOutOfStock_LowestFirst_ExcludesDeleted()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        SeedProduct(ctx, "Plenty", InventoryRules.LowStockThreshold + 1);
        SeedProduct(ctx, "Edge", InventoryRules.LowStockThreshold);
        SeedProduct(ctx, "Out", 0);
        SeedProduct(ctx, "Two", 2);
        SeedProduct(ctx, "Gone", 0, deleted: true);

        var report = await new RevenueService(uow).GetReportAsync(12, AsOf);

        Assert.Equal(InventoryRules.LowStockThreshold, report.LowStockThreshold);
        Assert.Equal(new[] { "Out", "Two", "Edge" }, report.LowStock.Select(p => p.Name).ToArray());
    }

    [Fact]
    public void Dashboard_UsesSameThreshold() =>
        Assert.Equal(InventoryRules.LowStockThreshold, DashboardService.LowStockThreshold);
}
