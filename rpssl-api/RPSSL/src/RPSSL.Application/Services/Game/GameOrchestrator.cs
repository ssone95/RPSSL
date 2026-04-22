using System.Data;
using Microsoft.Extensions.Options;
using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Entities.Games;
using RPSSL.Core.Entities.Players;
using RPSSL.Core.Enums;
using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Common;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Models.Configuration;
using RPSSL.Infrastructure.Models.Game.Persistence;
using RPSSL.Infrastructure.Models.Hub;

namespace RPSSL.Application.Services.Game;

public class GameOrchestrator(
    IDbConnection dbConnection,
    IGameRepository gameRepository,
    IGameParticipantRepository participantRepository,
    IRoundRepository roundRepository,
    IRoundMoveRepository roundMoveRepository,
    IGamePersistenceService persistenceService,
    IGameNotifier notifier,
    IGameClock clock,
    IAdvisoryLockService advisoryLock,
    IOptions<GameOptions> gameOptions) : IGameOrchestrator
{
    private const int ComputerPlayerId = 1;
    private GameOptions Options => gameOptions.Value;

    public async Task<GameEntity> StartGameAsync(int initiatorPlayerId, GameMode mode, short expectedPlayers, CancellationToken cancellationToken)
    {
        using var transaction = dbConnection.BeginTransaction();

        await advisoryLock.AcquireAsync(initiatorPlayerId, cancellationToken);

        var activeGame = await participantRepository.GetActiveGameForPlayerAsync(initiatorPlayerId, cancellationToken);
        if (activeGame is not null)
            throw new ActiveGameConflictException(BuildActiveGameDto(activeGame));

        var now = clock.UtcNow;

        var entity = new GameEntity
        {
            GameMode = (short)mode,
            TotalRounds = (short)Options.DefaultTotalRounds,
            Status = mode == GameMode.Pve ? (short)GameStatus.Active : (short)GameStatus.Pending,
            ExpectedPlayers = expectedPlayers,
            JoinToken = mode == GameMode.Pve ? null : Guid.NewGuid(),
            LobbyDeadline = mode == GameMode.Pve ? null : now.AddSeconds(Options.LobbyTimeoutSeconds),
            StartedAt = mode == GameMode.Pve ? now : null,
            InitiatorPlayerId = initiatorPlayerId
        };

        var game = await gameRepository.CreateAsync(entity, cancellationToken);

        await participantRepository.AddAsync(game.Id, initiatorPlayerId, 1, cancellationToken);

        if (mode == GameMode.Pve)
            await participantRepository.AddAsync(game.Id, ComputerPlayerId, 2, cancellationToken);

        transaction.Commit();

        if (mode == GameMode.Pve)
            await StartFirstRoundAsync(game, cancellationToken);

        return game;
    }

    public async Task<GameEntity> JoinAsync(Guid joinToken, int joinerPlayerId, CancellationToken cancellationToken)
    {
        using var transaction = dbConnection.BeginTransaction();

        await advisoryLock.AcquireAsync(joinerPlayerId, cancellationToken);

        var game = await gameRepository.GetByJoinTokenAsync(joinToken, cancellationToken)
            ?? throw new NotFoundException("game_not_found");

        if ((GameStatus)game.Status != GameStatus.Pending)
            throw new ConflictException("game_not_pending", "Game is no longer accepting players.");

        if (game.LobbyDeadline.HasValue && clock.UtcNow > game.LobbyDeadline.Value)
            throw new ConflictException("lobby_expired", "Lobby deadline has passed.");

        if (game.InitiatorPlayerId == joinerPlayerId)
            throw new ConflictException("cannot_join_own_game", "Cannot join your own game.");

        var activeGame = await participantRepository.GetActiveGameForPlayerAsync(joinerPlayerId, cancellationToken);
        if (activeGame is not null)
            throw new ActiveGameConflictException(BuildActiveGameDto(activeGame));

        var existingParticipants = await participantRepository.GetForGameAsync(game.Id, cancellationToken);

        if (existingParticipants.Count >= game.ExpectedPlayers)
            throw new ConflictException("lobby_full", "Lobby is full.");

        var seat = (short)(existingParticipants.Max(p => p.SeatNumber) + 1);
        await participantRepository.AddAsync(game.Id, joinerPlayerId, seat, cancellationToken);

        var isFull = existingParticipants.Count + 1 >= game.ExpectedPlayers;

        if (isFull)
            await gameRepository.StartAsync(game.Id, clock.UtcNow, cancellationToken);

        transaction.Commit();

        var updatedGame = await gameRepository.GetByIdAsync(game.Id, cancellationToken)!
            ?? throw new InvalidOperationException("Game disappeared after join.");

        if (isFull)
            await StartFirstRoundAsync(updatedGame, cancellationToken);
        else
            await BroadcastLobbyUpdatedAsync(updatedGame, cancellationToken);

        return updatedGame;
    }

    public async Task LeaveLobbyAsync(int gameId, int playerId, CancellationToken cancellationToken)
    {
        var game = await gameRepository.GetByIdAsync(gameId, cancellationToken)
            ?? throw new NotFoundException("game_not_found");

        await participantRepository.MarkLeftAsync(gameId, playerId, clock.UtcNow, cancellationToken);

        if ((GameStatus)game.Status == GameStatus.Pending)
        {
            await BroadcastLobbyUpdatedAsync(game, cancellationToken);
        }
        else
        {
            await participantRepository.SetConnectionAsync(gameId, playerId, false, clock.UtcNow, cancellationToken);
        }
    }

    public async Task<RoundEntity> SubmitMoveAsync(int gameId, short roundNumber, int playerId, Move move, string connectionId, CancellationToken cancellationToken)
    {
        var round = await roundRepository.GetCurrentAsync(gameId, cancellationToken)
            ?? throw new NotFoundException("round_not_found");

        if (round.RoundNumber != roundNumber)
            throw new ConflictException("wrong_round", "Move submitted for incorrect round number.");

        if ((RoundState)round.State != RoundState.WaitingForMoves)
            throw new ConflictException("round_not_accepting_moves", "Round is not currently accepting moves.");

        if (clock.UtcNow > round.DeadlineAt)
            throw new ConflictException("round_deadline_passed", "Round deadline has passed.");

        await roundMoveRepository.SubmitAsync(round.Id, playerId, move, clock.UtcNow, cancellationToken);

        if (!string.IsNullOrEmpty(connectionId))
            await notifier.MoveAcknowledgedAsync(connectionId, new MoveAcknowledgedDto(roundNumber), cancellationToken);

        var participants = await participantRepository.GetForGameAsync(gameId, cancellationToken);
        var activePlayers = participants.Where(p => p.LeftAt is null && p.PlayerId != ComputerPlayerId).ToList();
        var moves = await roundMoveRepository.GetForRoundAsync(round.Id, cancellationToken);
        var humanMoves = moves.Where(m => m.PlayerId != ComputerPlayerId).ToList();

        if (humanMoves.Count >= activePlayers.Count)
        {
            var game = await gameRepository.GetByIdAsync(gameId, cancellationToken)
                ?? throw new InvalidOperationException($"Game {gameId} not found.");

            var resolution = await persistenceService.ResolveRoundAsync(gameId, round.Id, cancellationToken);
            var players = await gameRepository.GetPlayersForGameAsync(gameId, cancellationToken);
            var updatedParticipants = await participantRepository.GetForGameAsync(gameId, cancellationToken);

            await notifier.RoundResolvedAsync(game.Guid, BuildRoundResolvedDto(resolution, players, updatedParticipants), cancellationToken);

            if (round.RoundNumber >= game.TotalRounds)
            {
                var completion = await persistenceService.CompleteGameAsync(game.Id, cancellationToken);
                await notifier.GameCompletedAsync(game.Guid, BuildGameCompletedDto(completion), cancellationToken);
            }
            else
            {
                await AdvanceToNextRoundAsync(game, round.RoundNumber, cancellationToken);
            }
        }

        return round;
    }

    public async Task ResolveExpiredRoundAsync(int roundId, CancellationToken cancellationToken)
    {
        var round = await roundRepository.GetByIdAsync(roundId, cancellationToken);
        if (round is null || (RoundState)round.State == RoundState.Resolved)
            return;

        var game = await gameRepository.GetByIdAsync(round.GameId, cancellationToken);
        if (game is null) return;

        var resolution = await persistenceService.ResolveRoundAsync(round.GameId, roundId, cancellationToken);
        var players = await gameRepository.GetPlayersForGameAsync(round.GameId, cancellationToken);
        var updatedParticipants = await participantRepository.GetForGameAsync(round.GameId, cancellationToken);

        await notifier.RoundResolvedAsync(game.Guid, BuildRoundResolvedDto(resolution, players, updatedParticipants), cancellationToken);

        if (round.RoundNumber >= game.TotalRounds)
        {
            var completion = await persistenceService.CompleteGameAsync(game.Id, cancellationToken);
            await notifier.GameCompletedAsync(game.Guid, BuildGameCompletedDto(completion), cancellationToken);
        }
        else
        {
            await AdvanceToNextRoundAsync(game, round.RoundNumber, cancellationToken);
        }
    }

    public async Task ExpireLobbyAsync(int gameId, CancellationToken cancellationToken)
    {
        var game = await gameRepository.GetByIdAsync(gameId, cancellationToken);
        if (game is null || (GameStatus)game.Status != GameStatus.Pending)
            return;

        await persistenceService.AbortGameAsync(gameId, AbortReason.LobbyTimeout, cancellationToken);

        await notifier.GameAbortedAsync(game.Guid,
            new GameAbortedDto(AbortReason.LobbyTimeout.ToString(), true),
            cancellationToken);
    }

    public async Task HandleParticipantConnectionAsync(int gameId, int playerId, bool connected, CancellationToken cancellationToken)
    {
        var game = await gameRepository.GetByIdAsync(gameId, cancellationToken);
        if (game is null) return;

        var now = clock.UtcNow;
        if (connected)
            await participantRepository.RestorePresenceAsync(gameId, playerId, now, cancellationToken);
        else
            await participantRepository.SetConnectionAsync(gameId, playerId, false, now, cancellationToken);

        var players = await gameRepository.GetPlayersForGameAsync(gameId, cancellationToken);
        var player = players.FirstOrDefault(p => p.Id == playerId);
        if (player is null) return;

        await notifier.ParticipantConnectionChangedAsync(game.Guid,
            new ParticipantConnectionChangedDto(player.Guid, connected),
            cancellationToken);
    }

    private async Task StartFirstRoundAsync(GameEntity game, CancellationToken cancellationToken)
    {
        var participants = await participantRepository.GetForGameAsync(game.Id, cancellationToken);
        var disconnected = participants.Count(p => !p.IsConnected && p.LeftAt is null);

        if (disconnected * 2 > participants.Count)
        {
            await persistenceService.AbortGameAsync(game.Id, AbortReason.MassDisconnect, cancellationToken);
            await notifier.GameAbortedAsync(game.Guid,
                new GameAbortedDto(AbortReason.MassDisconnect.ToString(), true),
                cancellationToken);
            return;
        }

        var now = clock.UtcNow;
        var deadline = now.AddSeconds(Options.RoundTimeoutSeconds);
        var round = await roundRepository.CreateAsync(game.Id, 1, now, deadline, cancellationToken);

        var connectedGuids = await ConnectedPlayerGuidsAsync(game.Id, cancellationToken);
        var players = await gameRepository.GetPlayersForGameAsync(game.Id, cancellationToken);

        await notifier.GameStartedAsync(game.Guid, BuildGameStartedDto(game, participants, players, round, connectedGuids), cancellationToken);
        await notifier.RoundStartedAsync(game.Guid, new RoundStartedDto(round.RoundNumber, round.DeadlineAt, connectedGuids), cancellationToken);
    }

    private async Task AdvanceToNextRoundAsync(GameEntity game, short completedRoundNumber, CancellationToken cancellationToken)
    {
        var participants = await participantRepository.GetForGameAsync(game.Id, cancellationToken);
        var disconnected = participants.Count(p => !p.IsConnected && p.LeftAt is null);

        if (disconnected * 2 > participants.Count)
        {
            await persistenceService.AbortGameAsync(game.Id, AbortReason.MassDisconnect, cancellationToken);
            await notifier.GameAbortedAsync(game.Guid,
                new GameAbortedDto(AbortReason.MassDisconnect.ToString(), true),
                cancellationToken);
            return;
        }

        var now = clock.UtcNow;
        var deadline = now.AddSeconds(Options.RoundTimeoutSeconds);
        var round = await roundRepository.CreateAsync(game.Id, (short)(completedRoundNumber + 1), now, deadline, cancellationToken);

        var connectedGuids = await ConnectedPlayerGuidsAsync(game.Id, cancellationToken);
        await notifier.RoundStartedAsync(game.Guid, new RoundStartedDto(round.RoundNumber, round.DeadlineAt, connectedGuids), cancellationToken);
    }

    private async Task BroadcastLobbyUpdatedAsync(GameEntity game, CancellationToken cancellationToken)
    {
        var participants = await participantRepository.GetForGameAsync(game.Id, cancellationToken);
        var players = await gameRepository.GetPlayersForGameAsync(game.Id, cancellationToken);

        var participantDtos = BuildParticipantDtos(game, participants, players);

        await notifier.LobbyUpdatedAsync(game.Guid,
            new LobbyStateDto(participantDtos, game.ExpectedPlayers, game.LobbyDeadline),
            cancellationToken);
    }

    private async Task<IReadOnlyList<Guid>> ConnectedPlayerGuidsAsync(int gameId, CancellationToken cancellationToken)
    {
        var participants = await participantRepository.GetForGameAsync(gameId, cancellationToken);
        var players = await gameRepository.GetPlayersForGameAsync(gameId, cancellationToken);
        var playerMap = players.ToDictionary(p => p.Id, p => p.Guid);

        return participants
            .Where(p => p.IsConnected && p.LeftAt is null)
            .Select(p => playerMap.GetValueOrDefault(p.PlayerId))
            .Where(g => g != Guid.Empty)
            .ToList();
    }

    private static IReadOnlyList<ParticipantDto> BuildParticipantDtos(
        GameEntity game,
        IReadOnlyList<GameParticipantEntity> participants,
        IReadOnlyList<PlayerEntity> players)
    {
        var playerMap = players.ToDictionary(p => p.Id, p => p);
        return participants.Select(p =>
        {
            var player = playerMap.GetValueOrDefault(p.PlayerId);
            return new ParticipantDto(
                player?.Guid ?? Guid.Empty,
                player?.DisplayName ?? string.Empty,
                p.SeatNumber,
                p.IsConnected,
                p.TotalScore,
                p.RoundsWon,
                p.RoundsLost,
                p.RoundsDrawn,
                MapParticipantMatchResult(game, p));
        }).ToList();
    }

    private static GameStartedDto BuildGameStartedDto(
        GameEntity game,
        IReadOnlyList<GameParticipantEntity> participants,
        IReadOnlyList<PlayerEntity> players,
        RoundEntity firstRound,
        IReadOnlyList<Guid> connectedGuids)
    {
        return new GameStartedDto(
            game.Guid,
            (GameMode)game.GameMode,
            BuildParticipantDtos(game, participants, players),
            game.TotalRounds,
            new RoundStartedDto(firstRound.RoundNumber, firstRound.DeadlineAt, connectedGuids));
    }

    private static string MapParticipantMatchResult(GameEntity game, GameParticipantEntity participant) =>
        (GameStatus)game.Status == GameStatus.Completed
            ? ((MatchResults)participant.MatchResult).ToString()
            : "Pending";

    private static RoundResolvedDto BuildRoundResolvedDto(
        RoundResolutionDto resolution,
        IReadOnlyList<PlayerEntity> players,
        IReadOnlyList<GameParticipantEntity> participants)
    {
        var playerMap = players.ToDictionary(p => p.Id, p => p);

        var moves = resolution.PlayerResults.Select(kvp =>
        {
            var player = playerMap.GetValueOrDefault(kvp.Key);
            var moveChoice = resolution.PlayerMoveChoices.GetValueOrDefault(kvp.Key);
            var points = resolution.PlayerPoints.GetValueOrDefault(kvp.Key);
            return new PlayerMoveResultDto(
                player?.Guid ?? Guid.Empty,
                player?.DisplayName ?? string.Empty,
                moveChoice,
                points,
                kvp.Value);
        }).ToList();

        var scores = participants.Select(p =>
        {
            var player = playerMap.GetValueOrDefault(p.PlayerId);
            return new RoundScoreDto(
                player?.Guid ?? Guid.Empty,
                resolution.PlayerCumulativeScores.GetValueOrDefault(p.PlayerId, p.TotalScore));
        }).ToList();

        return new RoundResolvedDto((short)resolution.RoundId, moves, scores, resolution.ResolvedAt, resolution.IsDraw);
    }

    private static GameCompletedDto BuildGameCompletedDto(GameCompletionDto completion)
    {
        var outcomes = completion.PlayerMatchResults
            .Select(kvp => new PlayerOutcomeDto(
                completion.PlayerGuids.GetValueOrDefault(kvp.Key),
                kvp.Value,
                completion.PlayerTotalScores.GetValueOrDefault(kvp.Key)))
            .ToList();

        return new GameCompletedDto(outcomes, completion.IsDraw);
    }

    private static ActiveGameDto BuildActiveGameDto(GameEntity game) =>
        new(game.Guid,
            (GameMode)game.GameMode,
            ((GameStatus)game.Status).ToString(),
            game.TotalRounds,
            game.StartedAt);
}
