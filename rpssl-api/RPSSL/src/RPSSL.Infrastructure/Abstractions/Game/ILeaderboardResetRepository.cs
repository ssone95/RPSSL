using RPSSL.Core.Entities.Leaderboard;
using RPSSL.Core.Enums;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface ILeaderboardResetRepository
{
    Task<LeaderboardResetEntity> CreateAsync(GameMode mode, int byUserId, string? reason, CancellationToken cancellationToken);
}
