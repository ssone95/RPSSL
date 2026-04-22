using RPSSL.Core.Entities.Games;
using RPSSL.Core.Enums;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface IRoundRepository
{
    Task<RoundEntity> CreateAsync(int gameId, short roundNumber, DateTime startedAt, DateTime deadlineAt, CancellationToken cancellationToken);
    Task<RoundEntity?> GetCurrentAsync(int gameId, CancellationToken cancellationToken);
    Task<RoundEntity?> GetByIdAsync(int roundId, CancellationToken cancellationToken);
    Task<IReadOnlyList<RoundEntity>> GetExpiredActiveRoundsAsync(DateTime nowUtc, CancellationToken cancellationToken);
    Task<int> SetStateAsync(int roundId, RoundState newState, DateTime? resolvedAt, bool isDraw, CancellationToken cancellationToken);
}