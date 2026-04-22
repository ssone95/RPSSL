using System.Data;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Application.Services.Game;

public class LeaderboardAdminService(
    IDbConnection dbConnection,
    ICurrentUserContext currentUser,
    ILeaderboardRepository leaderboardRepository,
    ILeaderboardResetRepository leaderboardResetRepository) : ILeaderboardAdminService
{
    public async Task ResetModeAsync(GameMode mode, string? reason, CancellationToken cancellationToken)
    {
        using var transaction = dbConnection.BeginTransaction();
        await leaderboardRepository.ResetModeAsync(mode, cancellationToken);
        await leaderboardResetRepository.CreateAsync(mode, currentUser.UserId, reason, cancellationToken);
        transaction.Commit();
    }
}
