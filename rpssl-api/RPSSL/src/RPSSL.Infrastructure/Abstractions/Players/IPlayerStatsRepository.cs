using RPSSL.Core.Entities.Players;
using RPSSL.Core.Enums;

namespace RPSSL.Infrastructure.Abstractions.Players;

public interface IPlayerStatsRepository
{
    Task<PlayerStatsEntity> UpsertAfterGameAsync(int playerId, GameMode mode, MatchResults result, CancellationToken cancellationToken);
}
