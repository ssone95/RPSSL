using RPSSL.Core.Entities.Players;
using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Players;

namespace RPSSL.Application.Services.Players;

public class PlayerProfileService(
    IPlayerRepository playerRepository,
    IGameClock clock) : IPlayerProfileService
{
    public async Task<PlayerEntity> EnsureProfileAsync(int userId, string? displayName, CancellationToken cancellationToken)
    {
        var existing = await playerRepository.GetByUserIdAsync(userId, cancellationToken);
        if (existing is not null)
            return existing;

        return await playerRepository.CreateForUserAsync(userId, displayName, cancellationToken);
    }

    public async Task GuardPlayableAsync(int playerId, CancellationToken cancellationToken)
    {
        var player = await playerRepository.GetByIdAsync(playerId, cancellationToken)
            ?? throw new NotFoundException("player_not_found");

        if (player.Inactive)
            throw new ForbiddenException("player_inactive");

        if (player.IsSuspended)
        {
            if (player.SuspendedUntil.HasValue && player.SuspendedUntil.Value <= clock.UtcNow)
            {
                await playerRepository.SetSuspensionAsync(player.Id, false, null, null, null, cancellationToken);
                return;
            }

            throw new PlayerSuspendedException(player.SuspendedUntil);
        }
    }
}

