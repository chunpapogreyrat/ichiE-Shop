using IchiEShop.Application.Common;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

public class ContactServiceTests
{
    // ───────────────────────── helpers ─────────────────────────

    private static ContactRequest SeedContact(IchiEShop.Test.TestSupport.TestDbContext ctx,
        string status = "New", DateTime? resolvedAt = null)
    {
        var contact = new ContactRequest
        {
            FullName = "Nguyễn Văn A",
            Message = "Tôi cần hỗ trợ.",
            Status = status,
            CreatedAt = DateTime.UtcNow,
            ResolvedAt = resolvedAt
        };
        ctx.Set<ContactRequest>().Add(contact);
        ctx.SaveChanges();
        return contact;
    }



    // ───────────────────────── GetByIdAsync ─────────────────────

    [Fact]
    public async Task GetByIdAsync_NotFound_ReturnsNull()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new ContactService(uow);

        var result = await svc.GetByIdAsync(9999);

        Assert.Null(result);
    }

    // ───────────────────────── UpdateStatusAsync ─────────────────

    [Fact]
    public async Task UpdateStatusAsync_ToProcessing_SetsStatus()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var contact = SeedContact(ctx, "New");
        var svc = new ContactService(uow);

        var result = await svc.UpdateStatusAsync(contact.Id, "Processing");

        Assert.NotNull(result);
        Assert.Equal("Processing", result.Status);
        Assert.Null(result.ResolvedAt);
    }

    [Fact]
    public async Task UpdateStatusAsync_ToResolved_SetsResolvedAt()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var contact = SeedContact(ctx, "New");
        var svc = new ContactService(uow);

        var result = await svc.UpdateStatusAsync(contact.Id, "Resolved");

        Assert.NotNull(result);
        Assert.Equal("Resolved", result.Status);
        Assert.NotNull(result.ResolvedAt);
    }

    [Fact]
    public async Task UpdateStatusAsync_LeaveResolved_ClearsResolvedAt()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var contact = SeedContact(ctx, "Resolved", resolvedAt: DateTime.UtcNow.AddHours(-1));
        var svc = new ContactService(uow);

        var result = await svc.UpdateStatusAsync(contact.Id, "New");

        Assert.NotNull(result);
        Assert.Equal("New", result.Status);
        Assert.Null(result.ResolvedAt);
    }

    [Fact]
    public async Task UpdateStatusAsync_InvalidStatus_Throws()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var contact = SeedContact(ctx, "New");
        var svc = new ContactService(uow);

        await Assert.ThrowsAsync<BusinessException>(() =>
            svc.UpdateStatusAsync(contact.Id, "INVALID_STATUS"));
    }

    [Fact]
    public async Task UpdateStatusAsync_LowercaseInput_NormalizesCanonical()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var contact = SeedContact(ctx, "New");
        var svc = new ContactService(uow);

        var result = await svc.UpdateStatusAsync(contact.Id, "processing");

        Assert.NotNull(result);
        Assert.Equal("Processing", result.Status);
    }

    // ───────────────────────── GetPagedAsync ─────────────────────

    [Fact]
    public async Task GetPagedAsync_FilterByStatus_ReturnsOnlyMatching()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        // Seed 3 New + 1 Processing
        for (int i = 0; i < 3; i++) SeedContact(ctx, "New");
        SeedContact(ctx, "Processing");
        var svc = new ContactService(uow);

        var result = await svc.GetPagedAsync(new Application.DTOs.ContactQueryParams
        {
            Status = "New",
            Page = 1,
            PageSize = 20
        });

        Assert.Equal(3, result.TotalItems);
        Assert.All(result.Items, c => Assert.Equal("New", c.Status));
    }
}
