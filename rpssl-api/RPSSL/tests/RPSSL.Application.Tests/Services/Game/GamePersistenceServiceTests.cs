using System.Data;
using Moq;
using RPSSL.Application.Services.Game;
using RPSSL.Core.Entities.Games;
using RPSSL.Core.Entities.Players;
using RPSSL.Core.Enums;
using RPSSL.Core.Game.Rules;
using RPSSL.Infrastructure.Abstractions.Common;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Players;
using RPSSL.Infrastructure.Models.Game.Choices.DTOs;

namespace RPSSL.Application.Tests.Services.Game;

[TestClass]
public class GamePersistenceServiceTests
{
    [TestMethod]
    public async Task ResolveRoundAsync_PveComputerSeatHasNoMove_DrawsAndSubmitsComputerMove()
    {
        var gameId = 1;
        var roundId = 10;
        var humanPlayerId = 2;
        var humanGuid = Guid.NewGuid();
        var computerGuid = Guid.NewGuid();

        var setup = new MockSetup()
            .WithTransaction()
            .WithGame(gameId, GameMode.Pve)
            .WithRound(gameId, roundId)
            .WithParticipants(gameId, [
                new GameParticipantEntity { Id = 1, GameId = gameId, PlayerId = 1, SeatNumber = 2 },
                new GameParticipantEntity { Id = 2, GameId = gameId, PlayerId = humanPlayerId, SeatNumber = 1 }
            ])
            .WithPlayers(gameId, [
                new PlayerEntity { Id = 1, Guid = computerGuid },
                new PlayerEntity { Id = humanPlayerId, Guid = humanGuid }
            ])
            .WithExistingMoves(roundId, [
                new RoundMoveEntity { Id = 1, RoundId = roundId, PlayerId = humanPlayerId, Move = (short)Move.Rock }
            ])
            .WithComputerRandomChoice(3)
            .WithSubmitMove(roundId, 1, Move.Scissors)
            .WithAllMovesAfterFill(roundId, [
                new RoundMoveEntity { Id = 1, RoundId = roundId, PlayerId = humanPlayerId, Move = (short)Move.Rock },
                new RoundMoveEntity { Id = 2, RoundId = roundId, PlayerId = 1, Move = (short)Move.Scissors }
            ]);

        var result = await setup.GetInstance().ResolveRoundAsync(gameId, roundId, CancellationToken.None);

        setup.RoundMoveRepository.Verify(r => r.SubmitAsync(roundId, 1, Move.Scissors, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.IsNotNull(result);
    }

    [TestMethod]
    public async Task ResolveRoundAsync_MissingHumanMove_RecordsNoMove()
    {
        var gameId = 2;
        var roundId = 20;
        var humanPlayerId = 5;
        var humanGuid = Guid.NewGuid();

        var setup = new MockSetup()
            .WithTransaction()
            .WithGame(gameId, GameMode.Pvp)
            .WithRound(gameId, roundId)
            .WithParticipants(gameId, [
                new GameParticipantEntity { Id = 1, GameId = gameId, PlayerId = 3, SeatNumber = 1 },
                new GameParticipantEntity { Id = 2, GameId = gameId, PlayerId = humanPlayerId, SeatNumber = 2 }
            ])
            .WithPlayers(gameId, [
                new PlayerEntity { Id = 3, Guid = Guid.NewGuid() },
                new PlayerEntity { Id = humanPlayerId, Guid = humanGuid }
            ])
            .WithExistingMoves(roundId, [
                new RoundMoveEntity { Id = 1, RoundId = roundId, PlayerId = 3, Move = (short)Move.Rock }
            ])
            .WithRecordNoMove(roundId, humanPlayerId)
            .WithAllMovesAfterFill(roundId, [
                new RoundMoveEntity { Id = 1, RoundId = roundId, PlayerId = 3, Move = (short)Move.Rock },
                new RoundMoveEntity { Id = 2, RoundId = roundId, PlayerId = humanPlayerId, Move = null }
            ]);

        await setup.GetInstance().ResolveRoundAsync(gameId, roundId, CancellationToken.None);

        setup.RoundMoveRepository.Verify(r => r.RecordNoMoveAsync(roundId, humanPlayerId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task AbortGameAsync_HostLeft_WritesNoStats()
    {
        var gameId = 3;
        var setup = new MockSetup()
            .WithTransaction()
            .WithGame(gameId, GameMode.Pvp);

        await setup.GetInstance().AbortGameAsync(gameId, AbortReason.HostLeft, CancellationToken.None);

        setup.PlayerStatsRepository.Verify(r => r.UpsertAfterGameAsync(It.IsAny<int>(), It.IsAny<GameMode>(), It.IsAny<MatchResults>(), It.IsAny<CancellationToken>()), Times.Never);
        setup.LeaderboardRepository.Verify(r => r.UpsertAfterGameAsync(It.IsAny<int>(), It.IsAny<GameMode>(), It.IsAny<MatchResults>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task AbortGameAsync_LobbyTimeout_WritesLossForNonComputerNonLeftParticipants()
    {
        var gameId = 4;
        var setup = new MockSetup()
            .WithTransaction()
            .WithGame(gameId, GameMode.Pvp)
            .WithParticipantsForAbort(gameId, [
                new GameParticipantEntity { Id = 1, GameId = gameId, PlayerId = 10, LeftAt = null },
                new GameParticipantEntity { Id = 2, GameId = gameId, PlayerId = 11, LeftAt = DateTime.UtcNow }
            ]);

        await setup.GetInstance().AbortGameAsync(gameId, AbortReason.LobbyTimeout, CancellationToken.None);

        setup.PlayerStatsRepository.Verify(r => r.UpsertAfterGameAsync(10, GameMode.Pvp, MatchResults.Loss, It.IsAny<CancellationToken>()), Times.Once);
        setup.PlayerStatsRepository.Verify(r => r.UpsertAfterGameAsync(11, It.IsAny<GameMode>(), It.IsAny<MatchResults>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task AbortGameAsync_AdminReason_WritesNoStats()
    {
        var gameId = 5;
        var setup = new MockSetup()
            .WithTransaction()
            .WithGame(gameId, GameMode.Pve);

        await setup.GetInstance().AbortGameAsync(gameId, AbortReason.Admin, CancellationToken.None);

        setup.PlayerStatsRepository.Verify(r => r.UpsertAfterGameAsync(It.IsAny<int>(), It.IsAny<GameMode>(), It.IsAny<MatchResults>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task CompleteGameAsync_ComputerParticipant_SkipsStatsAndLeaderboard()
    {
        var gameId = 6;
        var setup = new MockSetup()
            .WithTransaction()
            .WithGame(gameId, GameMode.Pve)
            .WithParticipantsForComplete(gameId, [
                new GameParticipantEntity { Id = 1, GameId = gameId, PlayerId = 1, TotalScore = 4 },
                new GameParticipantEntity { Id = 2, GameId = gameId, PlayerId = 7, TotalScore = 6 }
            ]);

        await setup.GetInstance().CompleteGameAsync(gameId, CancellationToken.None);

        setup.PlayerStatsRepository.Verify(r => r.UpsertAfterGameAsync(1, It.IsAny<GameMode>(), It.IsAny<MatchResults>(), It.IsAny<CancellationToken>()), Times.Never);
        setup.PlayerStatsRepository.Verify(r => r.UpsertAfterGameAsync(7, It.IsAny<GameMode>(), It.IsAny<MatchResults>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private class MockSetup
    {
        public Mock<IDbConnection> DbConnection { get; } = new();
        public Mock<IGameRepository> GameRepository { get; } = new();
        public Mock<IGameParticipantRepository> ParticipantRepository { get; } = new();
        public Mock<IRoundRepository> RoundRepository { get; } = new();
        public Mock<IRoundMoveRepository> RoundMoveRepository { get; } = new();
        public Mock<ILeaderboardRepository> LeaderboardRepository { get; } = new();
        public Mock<IPlayerStatsRepository> PlayerStatsRepository { get; } = new();
        private readonly Mock<IRandomChoiceProvider> _randomChoice = new();
        private readonly Mock<IAdvisoryLockService> _advisoryLock = new();

        private IReadOnlyList<RoundMoveEntity>? _firstMoves;
        private IReadOnlyList<RoundMoveEntity>? _allMoves;

        public MockSetup WithTransaction()
        {
            _advisoryLock.Setup(l => l.LockRowForUpdateAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            DbConnection.Setup(c => c.BeginTransaction()).Returns(Mock.Of<IDbTransaction>());
            DbConnection.Setup(c => c.BeginTransaction(It.IsAny<IsolationLevel>())).Returns(Mock.Of<IDbTransaction>());
            return this;
        }

        public MockSetup WithGame(int gameId, GameMode mode)
        {
            var game = new GameEntity { Id = gameId, GameMode = (short)mode, TotalRounds = 5, Status = (short)GameStatus.Active };
            GameRepository.Setup(r => r.GetByIdAsync(gameId, It.IsAny<CancellationToken>())).ReturnsAsync(game);
            GameRepository.Setup(r => r.AbortAsync(gameId, It.IsAny<AbortReason>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);
            GameRepository.Setup(r => r.CompleteAsync(gameId, It.IsAny<bool>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);
            return this;
        }

        public MockSetup WithRound(int gameId, int roundId)
        {
            var round = new RoundEntity { Id = roundId, GameId = gameId, RoundNumber = 1, State = (short)RoundState.WaitingForMoves };
            RoundRepository.Setup(r => r.GetCurrentAsync(gameId, It.IsAny<CancellationToken>())).ReturnsAsync(round);
            RoundRepository.Setup(r => r.SetStateAsync(roundId, It.IsAny<RoundState>(), It.IsAny<DateTime?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);
            return this;
        }

        public MockSetup WithParticipants(int gameId, IReadOnlyList<GameParticipantEntity> participants)
        {
            ParticipantRepository.Setup(r => r.GetForGameAsync(gameId, It.IsAny<CancellationToken>())).ReturnsAsync(participants);
            ParticipantRepository.Setup(r => r.UpdateAggregatesAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<short>(), It.IsAny<short>(), It.IsAny<short>(), It.IsAny<MatchResults>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);
            return this;
        }

        public MockSetup WithParticipantsForAbort(int gameId, IReadOnlyList<GameParticipantEntity> participants)
        {
            ParticipantRepository.Setup(r => r.GetForGameAsync(gameId, It.IsAny<CancellationToken>())).ReturnsAsync(participants);
            PlayerStatsRepository.Setup(r => r.UpsertAfterGameAsync(It.IsAny<int>(), It.IsAny<GameMode>(), It.IsAny<MatchResults>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Core.Entities.Players.PlayerStatsEntity());
            LeaderboardRepository.Setup(r => r.UpsertAfterGameAsync(It.IsAny<int>(), It.IsAny<GameMode>(), It.IsAny<MatchResults>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);
            return this;
        }

        public MockSetup WithParticipantsForComplete(int gameId, IReadOnlyList<GameParticipantEntity> participants)
        {
            ParticipantRepository.Setup(r => r.GetForGameAsync(gameId, It.IsAny<CancellationToken>())).ReturnsAsync(participants);
            ParticipantRepository.Setup(r => r.UpdateAggregatesAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<short>(), It.IsAny<short>(), It.IsAny<short>(), It.IsAny<MatchResults>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);
            PlayerStatsRepository.Setup(r => r.UpsertAfterGameAsync(It.IsAny<int>(), It.IsAny<GameMode>(), It.IsAny<MatchResults>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Core.Entities.Players.PlayerStatsEntity());
            LeaderboardRepository.Setup(r => r.UpsertAfterGameAsync(It.IsAny<int>(), It.IsAny<GameMode>(), It.IsAny<MatchResults>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);
            GameRepository.Setup(r => r.GetPlayersForGameAsync(gameId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(participants.Select(p => new PlayerEntity { Id = p.PlayerId, Guid = Guid.NewGuid() }).ToList());
            return this;
        }

        public MockSetup WithPlayers(int gameId, IReadOnlyList<PlayerEntity> players)
        {
            GameRepository.Setup(r => r.GetPlayersForGameAsync(gameId, It.IsAny<CancellationToken>())).ReturnsAsync(players);
            return this;
        }

        public MockSetup WithExistingMoves(int roundId, IReadOnlyList<RoundMoveEntity> moves)
        {
            _firstMoves = moves;
            return this;
        }

        public MockSetup WithAllMovesAfterFill(int roundId, IReadOnlyList<RoundMoveEntity> moves)
        {
            _allMoves = moves;
            RoundMoveRepository
                .SetupSequence(r => r.GetForRoundAsync(roundId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(_firstMoves!)
                .ReturnsAsync(_allMoves!);
            RoundMoveRepository.Setup(r => r.ScoreMoveAsync(It.IsAny<int>(), It.IsAny<short>(), It.IsAny<RoundResults>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);
            return this;
        }

        public MockSetup WithComputerRandomChoice(int moveId)
        {
            _randomChoice.Setup(r => r.GetRandomChoice(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RandomGameChoiceDto { Id = moveId, Name = ((Move)moveId).ToString() });
            return this;
        }

        public MockSetup WithSubmitMove(int roundId, int playerId, Move move)
        {
            RoundMoveRepository.Setup(r => r.SubmitAsync(roundId, playerId, move, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RoundMoveEntity { RoundId = roundId, PlayerId = playerId, Move = (short)move });
            return this;
        }

        public MockSetup WithRecordNoMove(int roundId, int playerId)
        {
            RoundMoveRepository.Setup(r => r.RecordNoMoveAsync(roundId, playerId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RoundMoveEntity { RoundId = roundId, PlayerId = playerId });
            return this;
        }

        public GamePersistenceService GetInstance() =>
            new(
                DbConnection.Object,
                GameRepository.Object,
                ParticipantRepository.Object,
                RoundRepository.Object,
                RoundMoveRepository.Object,
                LeaderboardRepository.Object,
                PlayerStatsRepository.Object,
                _randomChoice.Object,
                _advisoryLock.Object,
                new MoveProcessingEngine(),
                new RoundScoringEngine());
    }
}

