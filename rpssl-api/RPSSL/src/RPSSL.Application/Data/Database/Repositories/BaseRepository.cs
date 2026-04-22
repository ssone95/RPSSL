using System.Data;
using Dapper;
using RPSSL.Application.Data.Database.Abstractions;
using RPSSL.Core.Entities.Common;

namespace RPSSL.Application.Data.Database.Repositories;

public abstract class BaseRepository<T>(IDbConnection dbConnection) : IBaseRepository<T>
    where T : BaseAuditableEntity
{
    protected readonly IDbConnection DbConnection = dbConnection;

    protected virtual string TableName
    {
        get
        {
            var typeName = typeof(T).Name.EndsWith("Entity")
                ? typeof(T).Name[..^"Entity".Length]
                : typeof(T).Name;

            return string.Concat(typeName.Select((c, i) =>
                i > 0 && char.IsUpper(c) ? "_" + char.ToLower(c) : char.ToLower(c).ToString())) + "s";
        }
    }

    public abstract Task<T> AddAsync(T entity, CancellationToken cancellationToken = default);
    public abstract Task<T> UpdateAsync(T entity, CancellationToken cancellationToken = default);

    public virtual async Task<T> DeleteAsync(T entity, CancellationToken cancellationToken = default)
    {
        var sql = $"""
            UPDATE {TableName} SET is_inactive = true, updated_at = @UpdatedAt WHERE id = @Id;
            SELECT * FROM {TableName} WHERE id = @Id;
            """;

        entity.UpdatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<T>(new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }

    public virtual async Task<T> FindByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var sql = $"SELECT * FROM {TableName} WHERE id = @Id AND is_inactive = false;";

        var result = await DbConnection.QuerySingleOrDefaultAsync<T>(new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
        return result!;
    }

    public virtual async Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var sql = $"SELECT * FROM {TableName} WHERE is_inactive = false;";

        return await DbConnection.QueryAsync<T>(new CommandDefinition(sql, cancellationToken: cancellationToken));
    }

    public virtual async Task<IEnumerable<T>> GetPagedAsync(int lastId, int pageSize, CancellationToken cancellationToken = default)
    {
        var sql = $"SELECT * FROM {TableName} WHERE id > @LastId AND is_inactive = false ORDER BY id LIMIT @PageSize;";

        return await DbConnection.QueryAsync<T>(new CommandDefinition(sql, new { LastId = lastId, PageSize = pageSize }, cancellationToken: cancellationToken));
    }
}