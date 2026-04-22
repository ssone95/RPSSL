using RPSSL.Core.Enums;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface ILeaderboardAdminService
{
    Task ResetModeAsync(GameMode mode, string? reason, CancellationToken cancellationToken);
}

