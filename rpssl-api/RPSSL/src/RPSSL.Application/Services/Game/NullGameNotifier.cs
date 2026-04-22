using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Models.Hub;

namespace RPSSL.Application.Services.Game;

public class NullGameNotifier : IGameNotifier
{
    public Task LobbyUpdatedAsync(Guid gameGuid, LobbyStateDto dto, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task GameStartedAsync(Guid gameGuid, GameStartedDto dto, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task RoundStartedAsync(Guid gameGuid, RoundStartedDto dto, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task RoundResolvedAsync(Guid gameGuid, RoundResolvedDto dto, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task MoveAcknowledgedAsync(string connectionId, MoveAcknowledgedDto dto, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task ParticipantConnectionChangedAsync(Guid gameGuid, ParticipantConnectionChangedDto dto, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task GameCompletedAsync(Guid gameGuid, GameCompletedDto dto, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task GameAbortedAsync(Guid gameGuid, GameAbortedDto dto, CancellationToken cancellationToken) => Task.CompletedTask;
}

