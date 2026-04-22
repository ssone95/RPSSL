using RPSSL.Core.Entities.Games;
using RPSSL.Core.Enums;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface IGameOrchestrator
{
    Task<GameEntity> StartGameAsync(int initiatorPlayerId, GameMode mode, short expectedPlayers, CancellationToken cancellationToken);
    Task<GameEntity> JoinAsync(Guid joinToken, int joinerPlayerId, CancellationToken cancellationToken);
    Task LeaveLobbyAsync(int gameId, int playerId, CancellationToken cancellationToken);
    Task<RoundEntity> SubmitMoveAsync(int gameId, short roundNumber, int playerId, Move move, string connectionId, CancellationToken cancellationToken);
    Task ResolveExpiredRoundAsync(int roundId, CancellationToken cancellationToken);
    Task ExpireLobbyAsync(int gameId, CancellationToken cancellationToken);
    Task HandleParticipantConnectionAsync(int gameId, int playerId, bool connected, CancellationToken cancellationToken);
}

