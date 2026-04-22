using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Enums;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface ILeaderboardFacadeService
{
    Task<IReadOnlyList<LeaderboardEntryResponseDto>> GetLeaderboardAsync(GameMode mode, int top, CancellationToken cancellationToken);
    Task<IReadOnlyList<ScoreboardMatchResponseDto>> GetScoreboardAsync(GameMode mode, CancellationToken cancellationToken);
    Task ResetModeAsync(GameMode mode, string? reason, CancellationToken cancellationToken);
}
