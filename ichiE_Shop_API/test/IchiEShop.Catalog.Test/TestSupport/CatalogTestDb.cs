using IchiEShop.Catalog.Domain;
using IchiEShop.Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace IchiEShop.Catalog.Test.TestSupport;

/// <summary>CSDL Catalog trên EF InMemory cho test đơn vị (RowVersion do SQL Server sinh nên nới ra cho InMemory).</summary>
public class CatalogTestDb : CatalogDbContext
{
    private CatalogTestDb(DbContextOptions<CatalogDbContext> options) : base(options) { }

    public static CatalogTestDb Create() => new(new DbContextOptionsBuilder<CatalogDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
        .Options);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<Product>(e => e.Property(x => x.RowVersion).IsRequired(false));
    }
}

public static class TestUnitOfWork
{
    public static (CatalogTestDb ctx, UnitOfWork uow) Create()
    {
        var ctx = CatalogTestDb.Create();
        return (ctx, new UnitOfWork(ctx));
    }
}
