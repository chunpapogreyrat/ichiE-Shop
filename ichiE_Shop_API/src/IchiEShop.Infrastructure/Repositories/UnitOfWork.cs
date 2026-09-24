using IchiEShop.Application.Interfaces.Common;
using IchiEShop.Application.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore.Storage;

namespace IchiEShop.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork, IDisposable
{
    private readonly Dictionary<string, object> _repositories = new();
    private IDbContextTransaction? _transaction;

    public IApplicationDbContext ApplicationDbContext { get; private set; }

    public UnitOfWork(IApplicationDbContext applicationDbContext)
        => ApplicationDbContext = applicationDbContext;

    public IRepository<T> Repository<T>() where T : class
    {
        var typeName = typeof(T).Name;
        lock (_repositories)
        {
            if (_repositories.TryGetValue(typeName, out var existing))
                return (IRepository<T>)existing;

            var repository = new Repository<T>(ApplicationDbContext);
            _repositories.Add(typeName, repository);
            return repository;
        }
    }

    public async Task BeginTransactionAsync()
        => _transaction ??= await ApplicationDbContext.DbContext.Database.BeginTransactionAsync();

    public async Task CommitTransactionAsync()
    {
        await ApplicationDbContext.DbContext.SaveChangesAsync();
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

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => await ApplicationDbContext.DbContext.SaveChangesAsync(cancellationToken);

    public void Dispose()
    {
        // Không chạm ApplicationDbContext.DbContext ở đây: getter tạo context lười, nên nếu request lỗi trước khi
        // dùng DB (vd BusinessException khi validate) thì Dispose sẽ dựng context từ scope đang bị hủy → ObjectDisposedException.
        // Vòng đời DbContext do DI (AddDbContext, scoped) quản lý.
        _transaction?.Dispose();
        GC.SuppressFinalize(this);
    }
}
