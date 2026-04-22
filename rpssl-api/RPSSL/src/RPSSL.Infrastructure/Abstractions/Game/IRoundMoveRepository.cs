using RPSSL.Core.Entities.Games;
using RPSSL.Core.Enums;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface IRoundMoveRepository
{
    Task<RoundMoveEntity> SubmitAsync(int roundId, int playerId, Move move, DateTime submittedAt, CancellationToken cancellationToken);
    Task<RoundMoveEntity> RecordNoMoveAsync(int roundId, int playerId, CancellationToken cancellationToken);
    Task<int> ScoreMoveAsync(int roundMoveId, short pointsEarned, RoundResults result, CancellationToken cancellationToken);
    Task<IReadOnlyList<RoundMoveEntity>> GetForRoundAsync(int roundId, CancellationToken cancellationToken);
}
