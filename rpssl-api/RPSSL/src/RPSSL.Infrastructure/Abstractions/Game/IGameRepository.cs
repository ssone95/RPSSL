using RPSSL.Core.Entities.Games;
using RPSSL.Core.Entities.Players;
using RPSSL.Core.Enums;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface IGameRepository
{
    Task<GameEntity> CreateAsync(GameEntity entity, CancellationToken cancellationToken);
    Task<GameEntity?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<GameEntity?> GetByGuidAsync(Guid guid, CancellationToken cancellationToken);
    Task<GameEntity?> GetByJoinTokenAsync(Guid joinToken, CancellationToken cancellationToken);
    Task<IReadOnlyList<GameEntity>> GetExpiredLobbiesAsync(DateTime nowUtc, CancellationToken cancellationToken);
    Task<int> StartAsync(int gameId, DateTime startedAt, CancellationToken cancellationToken);
    Task<int> AbortAsync(int gameId, AbortReason reason, CancellationToken cancellationToken);
    Task<int> CompleteAsync(int gameId, bool isDraw, DateTime completedAt, CancellationToken cancellationToken);
    Task<IReadOnlyList<PlayerEntity>> GetPlayersForGameAsync(int gameId, CancellationToken cancellationToken);
}
