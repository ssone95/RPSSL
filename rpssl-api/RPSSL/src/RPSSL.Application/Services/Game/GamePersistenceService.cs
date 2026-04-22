using System.Data;
using RPSSL.Core.Enums;
using RPSSL.Core.Game.Players;
using RPSSL.Core.Game.Rules;
using RPSSL.Infrastructure.Abstractions.Common;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Players;
using RPSSL.Infrastructure.Models.Game.Persistence;

namespace RPSSL.Application.Services.Game;

public class GamePersistenceService(
    IDbConnection dbConnection,
    IGameRepository gameRepository,
    IGameParticipantRepository participantRepository,
    IRoundRepository roundRepository,
    IRoundMoveRepository roundMoveRepository,
    ILeaderboardRepository leaderboardRepository,
    IPlayerStatsRepository playerStatsRepository,
    IRandomChoiceProvider randomChoiceProvider,
    IAdvisoryLockService advisoryLock,
    MoveProcessingEngine moveEngine,
    RoundScoringEngine scoringEngine) : IGamePersistenceService
{
    private const int ComputerPlayerId = 1;

    public async Task<RoundResolutionDto> ResolveRoundAsync(int gameId, int roundId, CancellationToken cancellationToken)
    {
        using var transaction = dbConnection.BeginTransaction();

        await advisoryLock.LockRowForUpdateAsync("SELECT id FROM games WHERE id = @GameId FOR UPDATE", new { GameId = gameId }, cancellationToken);

        var game = await gameRepository.GetByIdAsync(gameId, cancellationToken)
            ?? throw new InvalidOperationException($"Game {gameId} not found.");

        var round = await roundRepository.GetCurrentAsync(gameId, cancellationToken)
            ?? throw new InvalidOperationException($"No current round for game {gameId}.");

        var participants = await participantRepository.GetForGameAsync(gameId, cancellationToken);
        var existingMoves = await roundMoveRepository.GetForRoundAsync(roundId, cancellationToken);
        var players = await gameRepository.GetPlayersForGameAsync(gameId, cancellationToken);

        var playerIdToGuid = players.ToDictionary(p => p.Id, p => p.Guid);
        var guidToPlayerId = players.ToDictionary(p => p.Guid, p => p.Id);

        foreach (var participant in participants.Where(p => p.LeftAt is null))
        {
            var hasMove = existingMoves.Any(m => m.PlayerId == participant.PlayerId && m.RoundId == round.Id);
            if (hasMove) continue;

            if (participant.PlayerId == ComputerPlayerId && (GameMode)game.GameMode == GameMode.Pve)
            {
                var choice = await randomChoiceProvider.GetRandomChoice(cancellationToken);
                await roundMoveRepository.SubmitAsync(roundId, ComputerPlayerId, (Move)choice.Id, DateTime.UtcNow, cancellationToken);
            }
            else
            {
                await roundMoveRepository.RecordNoMoveAsync(roundId, participant.PlayerId, cancellationToken);
            }
        }

        var allMoves = await roundMoveRepository.GetForRoundAsync(roundId, cancellationToken);

        var playerMoves = allMoves
            .Where(m => m.Move.HasValue && playerIdToGuid.ContainsKey(m.PlayerId))
            .Select(m => new PlayerMove(playerIdToGuid[m.PlayerId], (Move)m.Move!.Value))
            .ToList();

        var roundStats = moveEngine.PlayRound(game.Guid, round.Guid, playerMoves);
        var scores = scoringEngine.ScoreRoundResults(roundStats);

        var playerResults = new Dictionary<int, RoundResults>();
        var playerPoints = new Dictionary<int, short>();
        var playerMoveChoices = new Dictionary<int, Move?>();
        var playerCumulativeScores = new Dictionary<int, int>();

        foreach (var move in allMoves)
        {
            playerMoveChoices[move.PlayerId] = move.Move.HasValue ? (Move?)move.Move.Value : null;

            var moveGuid = playerIdToGuid.GetValueOrDefault(move.PlayerId);
            var scoreEntry = scores.Value?.FirstOrDefault(s => s.PlayerId == moveGuid);
            var points = (short)(scoreEntry?.Score ?? 0);

            var matchingResults = roundStats.Value?
                .Where(r => r.PlayerId == moveGuid)
                .Select(r => r.Result)
                .ToList();

            var result = matchingResults?.Any(r => r == RoundResults.Win) == true
                ? RoundResults.Win
                : matchingResults?.Any(r => r == RoundResults.Draw) == true
                    ? RoundResults.Draw
                    : RoundResults.Loss;

            await roundMoveRepository.ScoreMoveAsync(move.Id, points, result, cancellationToken);

            playerResults[move.PlayerId] = result;
            playerPoints[move.PlayerId] = points;
        }

        var isDraw = playerResults.Values.All(r => r == RoundResults.Draw);
        var resolvedAt = DateTime.UtcNow;

        await roundRepository.SetStateAsync(roundId, RoundState.Resolved, resolvedAt, isDraw, cancellationToken);

        foreach (var participant in participants)
        {
            if (!playerPoints.TryGetValue(participant.PlayerId, out var pts)) continue;

            var result = playerResults.GetValueOrDefault(participant.PlayerId, RoundResults.Loss);
            var newScore = participant.TotalScore + pts;
            var rw = (short)(participant.RoundsWon + (result == RoundResults.Win ? 1 : 0));
            var rl = (short)(participant.RoundsLost + (result == RoundResults.Loss ? 1 : 0));
            var rd = (short)(participant.RoundsDrawn + (result == RoundResults.Draw ? 1 : 0));

            await participantRepository.UpdateAggregatesAsync(participant.Id, newScore, rw, rl, rd, MatchResults.Draw, cancellationToken);

            playerCumulativeScores[participant.PlayerId] = newScore;
        }

        transaction.Commit();

        return new RoundResolutionDto(roundId, isDraw, resolvedAt, playerResults, playerPoints, playerMoveChoices, playerCumulativeScores);
    }

    public async Task<GameCompletionDto> CompleteGameAsync(int gameId, CancellationToken cancellationToken)
    {
        using var transaction = dbConnection.BeginTransaction();

        var participants = await participantRepository.GetForGameAsync(gameId, cancellationToken);
        var players = await gameRepository.GetPlayersForGameAsync(gameId, cancellationToken);

        var playerGuids = players.ToDictionary(p => p.Id, p => p.Guid);
        var maxScore = participants.Max(p => p.TotalScore);
        var isDraw = participants.Count(p => p.TotalScore == maxScore) > 1;

        var matchResults = new Dictionary<int, MatchResults>();
        var playerTotalScores = new Dictionary<int, int>();

        foreach (var participant in participants)
        {
            var result = isDraw
                ? MatchResults.Draw
                : participant.TotalScore == maxScore
                    ? MatchResults.Win
                    : MatchResults.Loss;

            matchResults[participant.PlayerId] = result;
            playerTotalScores[participant.PlayerId] = participant.TotalScore;

            await participantRepository.UpdateAggregatesAsync(
                participant.Id,
                participant.TotalScore,
                participant.RoundsWon,
                participant.RoundsLost,
                participant.RoundsDrawn,
                result,
                cancellationToken);
        }

        await gameRepository.CompleteAsync(gameId, isDraw, DateTime.UtcNow, cancellationToken);

        foreach (var participant in participants.Where(p => p.PlayerId != ComputerPlayerId))
        {
            var result = matchResults[participant.PlayerId];
            var pointsDelta = result == MatchResults.Win ? 3 : result == MatchResults.Draw ? 1 : 0;

            var game = await gameRepository.GetByIdAsync(gameId, cancellationToken)!;
            var mode = (GameMode)game!.GameMode;

            await playerStatsRepository.UpsertAfterGameAsync(participant.PlayerId, mode, result, cancellationToken);
            await leaderboardRepository.UpsertAfterGameAsync(participant.PlayerId, mode, result, pointsDelta, cancellationToken);
        }

        transaction.Commit();

        return new GameCompletionDto(gameId, isDraw, matchResults, playerGuids, playerTotalScores);
    }

    public async Task AbortGameAsync(int gameId, AbortReason reason, CancellationToken cancellationToken)
    {
        using var transaction = dbConnection.BeginTransaction();

        await gameRepository.AbortAsync(gameId, reason, cancellationToken);

        var writeStats = reason is AbortReason.LobbyTimeout or AbortReason.MassDisconnect or AbortReason.PlayerAbandoned;

        if (writeStats)
        {
            var game = await gameRepository.GetByIdAsync(gameId, cancellationToken)
                ?? throw new InvalidOperationException($"Game {gameId} not found.");
            var mode = (GameMode)game.GameMode;

            var participants = await participantRepository.GetForGameAsync(gameId, cancellationToken);

            foreach (var participant in participants.Where(p => p.PlayerId != ComputerPlayerId && p.LeftAt is null))
            {
                await playerStatsRepository.UpsertAfterGameAsync(participant.PlayerId, mode, MatchResults.Loss, cancellationToken);
                await leaderboardRepository.UpsertAfterGameAsync(participant.PlayerId, mode, MatchResults.Loss, 0, cancellationToken);
            }
        }

        transaction.Commit();
    }
}

