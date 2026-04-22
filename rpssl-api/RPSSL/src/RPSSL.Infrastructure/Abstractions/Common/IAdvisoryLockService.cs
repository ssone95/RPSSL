namespace RPSSL.Infrastructure.Abstractions.Common;

public interface IAdvisoryLockService
{
    Task AcquireAsync(long lockKey, CancellationToken cancellationToken);
    Task LockRowForUpdateAsync(string sql, object param, CancellationToken cancellationToken);
}

