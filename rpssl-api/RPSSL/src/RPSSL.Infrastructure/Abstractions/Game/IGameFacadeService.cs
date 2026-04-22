using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Enums;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface IGameFacadeService
{
    Task<GameDto> StartPveAsync(CancellationToken cancellationToken);
    Task<LobbyDto> StartPvpAsync(CancellationToken cancellationToken);
    Task<LobbyDto> StartMultiplayerAsync(short expectedPlayers, CancellationToken cancellationToken);
    Task<JoinResultDto> JoinAsync(Guid joinToken, CancellationToken cancellationToken);
    Task LeaveAsync(Guid gameGuid, CancellationToken cancellationToken);
    Task SubmitMoveAsync(Guid gameGuid, short roundNumber, Move move, CancellationToken cancellationToken);
    Task<GameStateDto> GetStateAsync(Guid gameGuid, CancellationToken cancellationToken);
}

