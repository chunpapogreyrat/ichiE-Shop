using IchiEShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Infrastructure.Context;

public class DbFactoryContext
{
    private DbContext? _dbContext;
    private readonly Func<IchiEShopDbContext> _instanceFunc;

    public DbContext DbContext => _dbContext ??= _instanceFunc.Invoke();

    public DbFactoryContext(Func<IchiEShopDbContext> dbContextFactory)
        => _instanceFunc = dbContextFactory;
}
