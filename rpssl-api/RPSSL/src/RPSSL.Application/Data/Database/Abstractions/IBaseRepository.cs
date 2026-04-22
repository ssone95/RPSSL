using RPSSL.Core.Entities.Common;

namespace RPSSL.Application.Data.Database.Abstractions;

public interface IBaseRepository<T> where T: BaseAuditableEntity
{
    public Task<T> AddAsync(T entity, CancellationToken cancellationToken = default);
    public Task<T> UpdateAsync(T entity, CancellationToken cancellationToken = default);
    public Task<T> DeleteAsync(T entity, CancellationToken cancellationToken = default);
    public Task<T> FindByIdAsync(int id, CancellationToken cancellationToken = default);
    public Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default);
    // public abstract Task<IEnumerable<T>> GetAllAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
    public Task<IEnumerable<T>> GetPagedAsync(int lastId, int pageSize, CancellationToken cancellationToken = default);
}