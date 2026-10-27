using IchiEShop.Catalog.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace IchiEShop.Catalog.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly CatalogDbContext _db;
    private IDbContextTransaction? _transaction;

    public UnitOfWork(CatalogDbContext db) => _db = db;

    public IRepository<T> Repository<T>() where T : class => new Repository<T>(_db);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => _db.SaveChangesAsync(cancellationToken);

    public async Task BeginTransactionAsync() => _transaction ??= await _db.Database.BeginTransactionAsync();

    public async Task CommitTransactionAsync()
    {
        await _db.SaveChangesAsync();
        if (_transaction is null) return;
        await _transaction.CommitAsync();
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task RollbackTransactionAsync()
    {
        if (_transaction is null) return;
        await _transaction.RollbackAsync();
        await _transaction.DisposeAsync();
        _transaction = null;
    }
}

public sealed class Repository<T> : IRepository<T> where T : class
{
    private readonly CatalogDbContext _db;
    public Repository(CatalogDbContext db) => _db = db;

    public DbSet<T> Entities => _db.Set<T>();

    public async Task<T?> FindAsync(params object[] keyValues) => await Entities.FindAsync(keyValues);

    public async Task InsertAsync(T entity, bool saveChanges = true)
    {
        await Entities.AddAsync(entity);
        if (saveChanges) await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(T entity, bool saveChanges = true)
    {
        Entities.Update(entity);
        if (saveChanges) await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(T entity, bool saveChanges = true)
    {
        Entities.Remove(entity);
        if (saveChanges) await _db.SaveChangesAsync();
    }
}
