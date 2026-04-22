using RPSSL.Core.Entities.Players;

namespace RPSSL.Infrastructure.Abstractions.Players;

public interface IPlayerRepository
{
    Task<PlayerEntity?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<PlayerEntity?> GetByUserIdAsync(int userId, CancellationToken cancellationToken);
    Task<PlayerEntity?> GetByGuidAsync(Guid guid, CancellationToken cancellationToken);
    Task<PlayerEntity> CreateForUserAsync(int userId, string? displayName, CancellationToken cancellationToken);
    Task<PlayerEntity> UpdateDisplayNameAsync(int id, string displayName, CancellationToken cancellationToken);
    Task<PlayerEntity> SetSuspensionAsync(int id, bool suspended, DateTime? until, string? reason, int? bySuperUserId, CancellationToken cancellationToken);
    Task<PlayerEntity> SetInactiveAsync(int id, bool inactive, CancellationToken cancellationToken);
}
