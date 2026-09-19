using System.Linq.Expressions;

namespace IchiEShop.Application.Interfaces.Services;

public interface IDataService<TEntity> where TEntity : class, new()
{
    Task<IList<TEntity>> GetAllAsync();
    Task<IEnumerable<TEntity>> GetAllAsync(Expression<Func<TEntity, bool>> predicate);
    Task<TEntity> GetOneAsync(int? id);
    Task AddAsync(TEntity entity);
    Task UpdateAsync(TEntity entity);
    Task DeleteAsync(int? id);
    Task DeleteAsync(TEntity entity);
}
