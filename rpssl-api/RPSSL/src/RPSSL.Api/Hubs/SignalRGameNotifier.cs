using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Models.Hub;

namespace RPSSL.Api.Hubs;

public class SignalRGameNotifier(
    IHubContext<GameHub> hubContext,
    ILogger<SignalRGameNotifier> logger) : IGameNotifier
{
    private static string GroupName(Guid gameGuid) => $"game:{gameGuid}";

    public Task LobbyUpdatedAsync(Guid gameGuid, LobbyStateDto dto, CancellationToken cancellationToken)
        => SendToGroupAsync(gameGuid, GroupName(gameGuid), dto, cancellationToken);

    public Task GameStartedAsync(Guid gameGuid, GameStartedDto dto, CancellationToken cancellationToken)
        => SendToGroupAsync(gameGuid, GroupName(gameGuid), dto, cancellationToken);

    public Task RoundStartedAsync(Guid gameGuid, RoundStartedDto dto, CancellationToken cancellationToken)
        => SendToGroupAsync(gameGuid, GroupName(gameGuid), dto, cancellationToken);

    public Task RoundResolvedAsync(Guid gameGuid, RoundResolvedDto dto, CancellationToken cancellationToken)
        => SendToGroupAsync(gameGuid, GroupName(gameGuid), dto, cancellationToken);

    public Task MoveAcknowledgedAsync(string connectionId, MoveAcknowledgedDto dto, CancellationToken cancellationToken)
        => SendToClientAsync(connectionId, dto, cancellationToken);

    public Task ParticipantConnectionChangedAsync(Guid gameGuid, ParticipantConnectionChangedDto dto, CancellationToken cancellationToken)
        => SendToGroupAsync(gameGuid, GroupName(gameGuid), dto, cancellationToken);

    public Task GameCompletedAsync(Guid gameGuid, GameCompletedDto dto, CancellationToken cancellationToken)
        => SendToGroupAsync(gameGuid, GroupName(gameGuid), dto, cancellationToken);

    public Task GameAbortedAsync(Guid gameGuid, GameAbortedDto dto, CancellationToken cancellationToken)
        => SendToGroupAsync(gameGuid, GroupName(gameGuid), dto, cancellationToken);

    private Task SendToGroupAsync(Guid gameGuid, string groupName, BaseHubDto dto,
        CancellationToken cancellationToken)
    {
        logger.LogTrace("Sending {EventType} to group {GroupName} for game {GameGuid} with data: {Data}",
            dto.EventType, groupName, gameGuid, JsonSerializer.Serialize(dto));
        
        return  hubContext.Clients.Group(groupName).SendAsync(dto.EventType, dto, cancellationToken);
    }

    private Task SendToClientAsync(string connectionId, BaseHubDto dto,
        CancellationToken cancellationToken)
    {
        logger.LogTrace("Sending {EventType} to connection {ConnectionId} with data: {Data}",
            dto.EventType, connectionId, JsonSerializer.Serialize(dto));
        
        return hubContext.Clients.Client(connectionId).SendAsync(dto.EventType, dto, cancellationToken);
    }
}

