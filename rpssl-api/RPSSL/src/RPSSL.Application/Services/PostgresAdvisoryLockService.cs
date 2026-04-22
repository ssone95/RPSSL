using System.Data;
using Dapper;
using RPSSL.Infrastructure.Abstractions.Common;

namespace RPSSL.Application.Services;

public class PostgresAdvisoryLockService(IDbConnection dbConnection) : IAdvisoryLockService
{
    public Task AcquireAsync(long lockKey, CancellationToken cancellationToken)
        => dbConnection.ExecuteAsync(
            new CommandDefinition("SELECT pg_advisory_xact_lock(@LockKey)", new { LockKey = lockKey }, cancellationToken: cancellationToken));

    public Task LockRowForUpdateAsync(string sql, object param, CancellationToken cancellationToken)
        => dbConnection.ExecuteAsync(new CommandDefinition(sql, param, cancellationToken: cancellationToken));
}

