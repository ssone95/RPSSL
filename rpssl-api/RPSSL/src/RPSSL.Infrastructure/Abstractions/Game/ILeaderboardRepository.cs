using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Entities.Leaderboard;
using RPSSL.Core.Enums;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface ILeaderboardRepository
{
    Task<IReadOnlyList<LeaderboardEntryDto>> GetTopAsync(GameMode mode, int top, CancellationToken cancellationToken);
    Task<IReadOnlyList<ScoreboardMatchDto>> GetScoreboardAsync(GameMode mode, int top, CancellationToken cancellationToken);
    Task<int> UpsertAfterGameAsync(int playerId, GameMode mode, MatchResults result, int pointsDelta, CancellationToken cancellationToken);
    Task<int> ResetModeAsync(GameMode mode, CancellationToken cancellationToken);
}
