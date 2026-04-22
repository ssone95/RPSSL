using RPSSL.Core.Entities.Players;

namespace RPSSL.Infrastructure.Abstractions.Players;

public interface IPlayerProfileService
{
    Task<PlayerEntity> EnsureProfileAsync(int userId, string? displayName, CancellationToken cancellationToken);
    Task GuardPlayableAsync(int playerId, CancellationToken cancellationToken);
}

