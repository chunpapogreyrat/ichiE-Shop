using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Catalog.Application.Interfaces;

/// <summary>
/// Unit of Work + Repository của Catalog service (CSDL <c>IchiE_Catalog</c>) — cùng mẫu và cùng tên hàm với Core để code
/// dịch vụ sản phẩm / danh mục chuyển sang nguyên vẹn.
/// </summary>
public interface IUnitOfWork
{
    IRepository<T> Repository<T>() where T : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
}

public interface IRepository<T> where T : class
{
    DbSet<T> Entities { get; }
    Task<T?> FindAsync(params object[] keyValues);
    Task InsertAsync(T entity, bool saveChanges = true);
    Task UpdateAsync(T entity, bool saveChanges = true);
    Task DeleteAsync(T entity, bool saveChanges = true);
}

/// <summary>Phát sự kiện cho service khác qua Transactional Outbox — gọi TRƯỚC SaveChanges lưu thay đổi tương ứng.</summary>
public interface IIntegrationEvents
{
    Task PublishAsync<T>(T message) where T : class;
}
