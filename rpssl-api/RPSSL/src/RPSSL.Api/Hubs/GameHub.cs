using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using RPSSL.Api.AppConfiguration.Authorization;
using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Enums;
using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Common;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Players;
using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Api.Hubs;

[Authorize(Policy = RpsslPolicies.RequireUser)]
public class GameHub(
    IUserSyncService userSyncService,
    IPlayerRepository playerRepository,
    IGameRepository gameRepository,
    IGameParticipantRepository participantRepository,
    IGameOrchestrator orchestrator,
    IGameFacadeService gameFacadeService,
    IConnectionRegistry registry,
    ILogger<GameHub> logger) : Hub
{
    private const string UserIdKey = "UserId";
    private const string PlayerIdKey = "PlayerId";

    public override async Task OnConnectedAsync()
    {
        var ct = Context.ConnectionAborted;
        var user = await userSyncService.SyncCurrentUserAsync(ct);
        var player = await playerRepository.GetByUserIdAsync(user.Id, ct);

        Context.Items[UserIdKey] = user.Id;
        Context.Items[PlayerIdKey] = player?.Id;
        
        logger.LogDebug("User {UserId} connected with connection ID {ConnectionId}. Player ID: {PlayerId}",
            user.Id, Context.ConnectionId, player?.Id);

        await base.OnConnectedAsync();
    }

    public async Task<GameStateDto> JoinGameGroup(Guid gameGuid)
    {
        logger.LogInformation("Attempting to join game group for game {GameGuid} with connection ID {ConnectionId}",
            gameGuid, Context.ConnectionId);
        
        var ct = Context.ConnectionAborted;
        var playerId = Context.Items[PlayerIdKey] as int?
            ?? throw new ForbiddenException("player_not_found");

        var game = await gameRepository.GetByGuidAsync(gameGuid, ct)
            ?? throw new NotFoundException("game_not_found");

        if ((GameStatus)game.Status is GameStatus.Completed or GameStatus.Aborted)
            throw new ConflictException("game_terminal", "Cannot join a completed or aborted game.");

        var participants = await participantRepository.GetForGameAsync(game.Id, ct);
        if (participants.All(p => p.PlayerId != playerId))
            throw new ForbiddenException("not_a_participant");

        logger.LogInformation("Joining game {GameId} for player {PlayerId}", game.Id, playerId);

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(gameGuid), ct);
        registry.Register(Context.ConnectionId, game.Id, playerId);

        await orchestrator.HandleParticipantConnectionAsync(game.Id, playerId, true, ct);

        logger.LogInformation("Joined game {GameId} for player {PlayerId}", game.Id, playerId);
        return await gameFacadeService.GetStateAsync(gameGuid, ct);
    }

    public async Task LeaveGameGroup(Guid gameGuid)
    {
        var ct = Context.ConnectionAborted;
        var playerId = Context.Items[PlayerIdKey] as int?
            ?? throw new ForbiddenException("player_not_found");

        var game = await gameRepository.GetByGuidAsync(gameGuid, ct)
            ?? throw new NotFoundException("game_not_found");
        
        logger.LogInformation("Leaving game {GameId} for player {PlayerId}", game.Id, playerId);

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(gameGuid), ct);
        await orchestrator.HandleParticipantConnectionAsync(game.Id, playerId, false, ct);
        
        logger.LogInformation("Left game {GameId} for player {PlayerId}", game.Id, playerId);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var entries = registry.GetEntries(Context.ConnectionId);

        foreach (var (gameId, playerId) in entries)
        {
            try
            {
                logger.LogTrace("Handling disconnection for game {GameId} and player {PlayerId}", gameId, playerId);
                await orchestrator.HandleParticipantConnectionAsync(gameId, playerId, false, CancellationToken.None);
                logger.LogTrace("Handled disconnection for game {GameId} and player {PlayerId}", gameId, playerId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error handling participant disconnection for game {GameId} and player {PlayerId}", gameId, playerId);
            }
        }

        registry.Unregister(Context.ConnectionId);
        logger.LogDebug("Connection {ConnectionId} disconnected and unregistered from all games. Exception: {ExceptionMessage}",
            Context.ConnectionId, exception?.Message);

        await base.OnDisconnectedAsync(exception);
    }

    private static string GroupName(Guid gameGuid) => $"game:{gameGuid}";
}
