using IchiEShop.Inventory.Application.Interfaces;
using IchiEShop.Inventory.Domain;
using IchiEShop.Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace IchiEShop.Inventory.Test.Services;

/// <summary>CSDL Inventory trên EF InMemory cho test đơn vị (RowVersion do SQL Server sinh nên nới ra cho InMemory).</summary>
public class InventoryTestDb : InventoryDbContext
{
    private InventoryTestDb(DbContextOptions<InventoryDbContext> options) : base(options) { }

    public static InventoryTestDb Create() => new(new DbContextOptionsBuilder<InventoryDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
        .Options);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<InventoryProduct>(e => e.Property(x => x.RowVersion).IsRequired(false));
    }

    public InventoryProduct AddProduct(int id, int quantity = 10, int? supplierId = null, params (int Id, string Label, int Qty, bool Active)[] variants)
    {
        var p = new InventoryProduct
        {
            ProductId = id, Name = "SP " + id, Sku = "SKU-" + id, SupplierId = supplierId, Quantity = variants.Length == 0 ? quantity : 0,
            RowVersion = new byte[8]
        };
        foreach (var v in variants)
            p.Variants.Add(new InventoryVariant { VariantId = v.Id, Label = v.Label, Quantity = v.Qty, IsActive = v.Active });
        Products.Add(p);
        SaveChanges();
        return p;
    }
}

/// <summary>Ghi lại các lần báo "tồn đã đổi" (thay outbox).</summary>
public class RecordingNotifier : IStockNotifier
{
    public List<(int ProductId, int Total, long Version)> Changes { get; } = new();

    public Task StockChangedAsync(InventoryProduct product)
    {
        Changes.Add((product.ProductId, product.TotalQuantity, product.Version));
        return Task.CompletedTask;
    }
}
