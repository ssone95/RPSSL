using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Models.Game.Persistence;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface IGamePersistenceService
{
    Task<RoundResolutionDto> ResolveRoundAsync(int gameId, int roundId, CancellationToken cancellationToken);
    Task<GameCompletionDto> CompleteGameAsync(int gameId, CancellationToken cancellationToken);
    Task AbortGameAsync(int gameId, AbortReason reason, CancellationToken cancellationToken);
}

