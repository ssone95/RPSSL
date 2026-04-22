using RPSSL.Infrastructure.Models.Hub;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface IGameNotifier
{
    Task LobbyUpdatedAsync(Guid gameGuid, LobbyStateDto dto, CancellationToken cancellationToken);
    Task GameStartedAsync(Guid gameGuid, GameStartedDto dto, CancellationToken cancellationToken);
    Task RoundStartedAsync(Guid gameGuid, RoundStartedDto dto, CancellationToken cancellationToken);
    Task RoundResolvedAsync(Guid gameGuid, RoundResolvedDto dto, CancellationToken cancellationToken);
    Task MoveAcknowledgedAsync(string connectionId, MoveAcknowledgedDto dto, CancellationToken cancellationToken);
    Task ParticipantConnectionChangedAsync(Guid gameGuid, ParticipantConnectionChangedDto dto, CancellationToken cancellationToken);
    Task GameCompletedAsync(Guid gameGuid, GameCompletedDto dto, CancellationToken cancellationToken);
    Task GameAbortedAsync(Guid gameGuid, GameAbortedDto dto, CancellationToken cancellationToken);
}

