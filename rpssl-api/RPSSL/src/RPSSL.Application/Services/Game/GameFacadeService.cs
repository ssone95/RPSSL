using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Entities.Games;
using RPSSL.Core.Enums;
using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Common;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Players;
using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Application.Services.Game;

public class GameFacadeService(
    ICurrentUserContext currentUser,
    IPlayerProfileService playerProfileService,
    IGameOrchestrator orchestrator,
    IGameRepository gameRepository,
    IGameParticipantRepository participantRepository,
    IRoundRepository roundRepository,
    IApiUrlBuilder apiUrlBuilder) : IGameFacadeService
{
    public async Task<GameDto> StartPveAsync(CancellationToken cancellationToken)
    {
        var player = await ResolvePlayablePlayerAsync(cancellationToken);
        var game = await orchestrator.StartGameAsync(player.Id, GameMode.Pve, 2, cancellationToken);
        return MapToGameDto(game);
    }

    public async Task<LobbyDto> StartPvpAsync(CancellationToken cancellationToken)
    {
        var player = await ResolvePlayablePlayerAsync(cancellationToken);
        var game = await orchestrator.StartGameAsync(player.Id, GameMode.Pvp, 2, cancellationToken);
        return new LobbyDto(game.Guid, game.JoinToken!.Value, apiUrlBuilder.BuildJoinUrl(game.JoinToken.Value), game.LobbyDeadline!.Value);
    }

    public async Task<LobbyDto> StartMultiplayerAsync(short expectedPlayers, CancellationToken cancellationToken)
    {
        var player = await ResolvePlayablePlayerAsync(cancellationToken);
        var game = await orchestrator.StartGameAsync(player.Id, GameMode.PvpMultiplayer, expectedPlayers, cancellationToken);
        return new LobbyDto(game.Guid, game.JoinToken!.Value, apiUrlBuilder.BuildJoinUrl(game.JoinToken.Value), game.LobbyDeadline!.Value);
    }

    public async Task<JoinResultDto> JoinAsync(Guid joinToken, CancellationToken cancellationToken)
    {
        var player = await ResolvePlayablePlayerAsync(cancellationToken);
        var game = await orchestrator.JoinAsync(joinToken, player.Id, cancellationToken);

        if ((GameStatus)game.Status == GameStatus.Active)
            return new JoinResultDto(MapToGameDto(game), null);

        var lobby = new LobbyDto(game.Guid, game.JoinToken!.Value, apiUrlBuilder.BuildJoinUrl(game.JoinToken.Value), game.LobbyDeadline!.Value);
        return new JoinResultDto(null, lobby);
    }

    public async Task LeaveAsync(Guid gameGuid, CancellationToken cancellationToken)
    {
        var player = await playerProfileService.EnsureProfileAsync(currentUser.UserId, currentUser.Username, cancellationToken);
        var game = await gameRepository.GetByGuidAsync(gameGuid, cancellationToken)
            ?? throw new NotFoundException("game_not_found");
        await orchestrator.LeaveLobbyAsync(game.Id, player.Id, cancellationToken);
    }

    public async Task SubmitMoveAsync(Guid gameGuid, short roundNumber, Move move, CancellationToken cancellationToken)
    {
        var player = await playerProfileService.EnsureProfileAsync(currentUser.UserId, currentUser.Username, cancellationToken);
        var game = await gameRepository.GetByGuidAsync(gameGuid, cancellationToken)
            ?? throw new NotFoundException("game_not_found");
        await orchestrator.SubmitMoveAsync(game.Id, roundNumber, player.Id, move, string.Empty, cancellationToken);
    }

    public async Task<GameStateDto> GetStateAsync(Guid gameGuid, CancellationToken cancellationToken)
    {
        var game = await gameRepository.GetByGuidAsync(gameGuid, cancellationToken)
            ?? throw new NotFoundException("game_not_found");

        var participants = await participantRepository.GetForGameAsync(game.Id, cancellationToken);
        var players = await gameRepository.GetPlayersForGameAsync(game.Id, cancellationToken);
        var guidMap = players.ToDictionary(p => p.Id, p => p.Guid);
        var nameMap = players.ToDictionary(p => p.Id, p => p.DisplayName);

        var participantDtos = participants
            .Where(p => p.LeftAt is null)
            .OrderBy(p => p.SeatNumber)
            .Select(p => new ParticipantStateDto(
                guidMap.TryGetValue(p.PlayerId, out var g) ? g : Guid.Empty,
                nameMap.TryGetValue(p.PlayerId, out var n) ? n : null,
                p.SeatNumber,
                p.IsConnected,
                p.TotalScore,
                p.RoundsWon,
                p.RoundsLost,
                p.RoundsDrawn,
                MapParticipantMatchResult(game, p)))
            .ToList();

        CurrentRoundDto? currentRound = null;
        if ((GameStatus)game.Status == GameStatus.Active)
        {
            var round = await roundRepository.GetCurrentAsync(game.Id, cancellationToken);
            if (round is not null && (RoundState)round.State == RoundState.WaitingForMoves)
                currentRound = new CurrentRoundDto(round.RoundNumber, round.DeadlineAt);
        }

        return new GameStateDto(
            game.Guid,
            (GameMode)game.GameMode,
            ((GameStatus)game.Status).ToString(),
            game.TotalRounds,
            game.ExpectedPlayers,
            game.JoinToken,
            game.JoinToken.HasValue ? apiUrlBuilder.BuildJoinUrl(game.JoinToken.Value) : null,
            game.LobbyDeadline,
            participantDtos,
            currentRound);
    }

    private async Task<Core.Entities.Players.PlayerEntity> ResolvePlayablePlayerAsync(CancellationToken cancellationToken)
    {
        var player = await playerProfileService.EnsureProfileAsync(currentUser.UserId, currentUser.Username, cancellationToken);
        await playerProfileService.GuardPlayableAsync(player.Id, cancellationToken);
        return player;
    }

    private static GameDto MapToGameDto(Core.Entities.Games.GameEntity game) =>
        new(game.Guid,
            (GameMode)game.GameMode,
            ((GameStatus)game.Status).ToString(),
            game.TotalRounds,
            game.JoinToken,
            game.LobbyDeadline,
            game.StartedAt);

    private static string MapParticipantMatchResult(Core.Entities.Games.GameEntity game, GameParticipantEntity participant) =>
        (GameStatus)game.Status == GameStatus.Completed
            ? ((MatchResults)participant.MatchResult).ToString()
            : "Pending";
}
