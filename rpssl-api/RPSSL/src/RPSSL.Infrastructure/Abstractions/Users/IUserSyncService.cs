using RPSSL.Core.Entities.Users;

namespace RPSSL.Infrastructure.Abstractions.Users;

public interface IUserSyncService
{
    Task<UserEntity> SyncCurrentUserAsync(CancellationToken cancellationToken);
}

