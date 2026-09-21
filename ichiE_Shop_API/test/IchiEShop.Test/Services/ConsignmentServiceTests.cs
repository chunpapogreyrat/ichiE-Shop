using IchiEShop.Application.Common;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

public class ConsignmentServiceTests
{
    // ───────────────────────── helpers ─────────────────────────

    private static ConsignmentItem SeedItem(IchiEShop.Test.TestSupport.TestDbContext ctx,
        string status = "PendingPricing", decimal? usedPrice = null)
    {
        var item = new ConsignmentItem
        {
            Name = "Gundam Test Model",
            Condition = "good",
            Status = status,
            UsedPrice = usedPrice,
            CreatedAt = DateTime.UtcNow
        };
        ctx.Set<ConsignmentItem>().Add(item);
        ctx.SaveChanges();
        return item;
    }

    // ───────────────────────── ApproveAsync ─────────────────────

    [Fact]
    public async Task ApproveAsync_SetsPriceAndSelling()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var item = SeedItem(ctx, "PendingPricing", usedPrice: null);
        var svc = new ConsignmentService(uow);

        var result = await svc.ApproveAsync(item.Id, 500_000m);

        Assert.NotNull(result);
        Assert.Equal(500_000m, result.UsedPrice);
        Assert.Equal("Selling", result.Status);
    }

    [Fact]
    public async Task ApproveAsync_ZeroPrice_Throws()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var item = SeedItem(ctx);
        var svc = new ConsignmentService(uow);

        await Assert.ThrowsAsync<BusinessException>(() =>
            svc.ApproveAsync(item.Id, 0m));
    }

    [Fact]
    public async Task ApproveAsync_NotFound_ReturnsNull()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new ConsignmentService(uow);

        var result = await svc.ApproveAsync(9999, 100_000m);

        Assert.Null(result);
    }

    // ───────────────────────── UpdateStatusAsync ─────────────────

    [Fact]
    public async Task UpdateStatusAsync_SellingWithoutPrice_Throws()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var item = SeedItem(ctx, "PendingPricing", usedPrice: null);
        var svc = new ConsignmentService(uow);

        var ex = await Assert.ThrowsAsync<BusinessException>(() =>
            svc.UpdateStatusAsync(item.Id, "Selling"));

        Assert.Contains("định giá", ex.Message);
    }

    [Fact]
    public async Task UpdateStatusAsync_ToRejected_Works()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var item = SeedItem(ctx, "PendingPricing");
        var svc = new ConsignmentService(uow);

        var result = await svc.UpdateStatusAsync(item.Id, "Rejected");

        Assert.NotNull(result);
        Assert.Equal("Rejected", result.Status);
    }

    [Fact]
    public async Task UpdateStatusAsync_InvalidStatus_Throws()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var item = SeedItem(ctx);
        var svc = new ConsignmentService(uow);

        await Assert.ThrowsAsync<BusinessException>(() =>
            svc.UpdateStatusAsync(item.Id, "INVALID"));
    }
}
