using IchiEShop.Infrastructure.Context;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace IchiEShop.Test.TestSupport;

public static class TestUnitOfWork
{
    public static (TestDbContext ctx, UnitOfWork uow) Create()
    {
        var options = new DbContextOptionsBuilder<IchiEShopDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w =>
            {
                w.Ignore(InMemoryEventId.TransactionIgnoredWarning);
                w.Ignore(CoreEventId.ManyServiceProvidersCreatedWarning);
            })
            .Options;

        var ctx = new TestDbContext(options);
        var appDb = new ApplicationDbContext(new DbFactoryContext(() => ctx));
        return (ctx, new UnitOfWork(appDb));
    }
}
