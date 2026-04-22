using RPSSL.Core.Entities.Users;

namespace RPSSL.Infrastructure.Abstractions.Users;

public interface IUserRepository
{
    Task<UserEntity?> GetByExternalIdAsync(Guid externalId, CancellationToken cancellationToken);
    Task<UserEntity?> GetByGuidAsync(Guid guid, CancellationToken cancellationToken);
    Task<UserEntity> UpsertAsync(UserEntity entity, CancellationToken cancellationToken);
    Task<UserEntity> SetBanAsync(int id, bool banned, string? reason, int? bannedByUserId, CancellationToken cancellationToken);
    Task<UserEntity> SetInactiveAsync(int id, bool inactive, CancellationToken cancellationToken);
}
