using RPSSL.Core.Entities.Games;
using RPSSL.Core.Enums;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface IGameParticipantRepository
{
    Task<GameParticipantEntity> AddAsync(int gameId, int playerId, short seat, CancellationToken cancellationToken);
    Task<GameEntity?> GetActiveGameForPlayerAsync(int playerId, CancellationToken cancellationToken);
    Task<int> MarkLeftAsync(int gameId, int playerId, DateTime leftAt, CancellationToken cancellationToken);
    Task<int> RestorePresenceAsync(int gameId, int playerId, DateTime atUtc, CancellationToken cancellationToken);
    Task<int> SetConnectionAsync(int gameId, int playerId, bool connected, DateTime atUtc, CancellationToken cancellationToken);
    Task<int> UpdateAggregatesAsync(int participantId, int totalScore, short roundsWon, short roundsLost, short roundsDrawn, MatchResults result, CancellationToken cancellationToken);
    Task<IReadOnlyList<GameParticipantEntity>> GetForGameAsync(int gameId, CancellationToken cancellationToken);
}
