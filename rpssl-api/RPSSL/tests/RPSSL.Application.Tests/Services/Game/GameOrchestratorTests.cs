using System.Data;
using Microsoft.Extensions.Options;
using Moq;
using RPSSL.Application.Services.Game;
using RPSSL.Core.Entities.Games;
using RPSSL.Core.Entities.Players;
using RPSSL.Core.Enums;
using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Common;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Models.Configuration;
using RPSSL.Infrastructure.Models.Game.Persistence;
using RPSSL.Infrastructure.Models.Hub;

namespace RPSSL.Application.Tests.Services.Game;

[TestClass]
public class GameOrchestratorTests
{
    [TestMethod]
    [DataRow(GameMode.Pve, (short)2)]
    [DataRow(GameMode.Pvp, (short)2)]
    [DataRow(GameMode.PvpMultiplayer, (short)5)]
    public async Task StartGameAsync_PlayerAlreadyHasActiveGame_ThrowsStructuredConflictException(GameMode mode, short expectedPlayers)
    {
        var playerId = 5;
        var activeGameGuid = Guid.NewGuid();
        var setup = new MockSetup()
            .WithActiveGameForPlayer(playerId, new GameEntity
            {
                Id = 99,
                Guid = activeGameGuid,
                GameMode = (short)GameMode.Pvp,
                Status = (short)GameStatus.Pending,
                TotalRounds = 5
            });

        var ex = await Assert.ThrowsAsync<ActiveGameConflictException>(
            () => setup.GetInstance().StartGameAsync(playerId, mode, expectedPlayers, CancellationToken.None));

        Assert.AreEqual(activeGameGuid, ex.ActiveGame.GameGuid);
        setup.GameRepository.Verify(r => r.CreateAsync(It.IsAny<GameEntity>(), It.IsAny<CancellationToken>()), Times.Never);
        setup.ParticipantRepository.Verify(r => r.AddAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<short>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task StartGameAsync_PlayerLeftNonTerminalGame_ThrowsStructuredConflictException()
    {
        var playerId = 5;
        var activeGameGuid = Guid.NewGuid();
        var setup = new MockSetup()
            .WithActiveGameForPlayer(playerId, new GameEntity
            {
                Id = 99,
                Guid = activeGameGuid,
                GameMode = (short)GameMode.Pvp,
                Status = (short)GameStatus.Pending,
                TotalRounds = 5
            });

        var ex = await Assert.ThrowsAsync<ActiveGameConflictException>(
            () => setup.GetInstance().StartGameAsync(playerId, GameMode.Pve, 2, CancellationToken.None));

        Assert.AreEqual(activeGameGuid, ex.ActiveGame.GameGuid);
        Assert.AreEqual("active_game_exists", ex.Code);
        setup.GameRepository.Verify(r => r.CreateAsync(It.IsAny<GameEntity>(), It.IsAny<CancellationToken>()), Times.Never);
        setup.ParticipantRepository.Verify(r => r.AddAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<short>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task StartGameAsync_PveMode_CreatesGameAndFirstRound()
    {
        var playerId = 5;
        var gameId = 1;
        var setup = new MockSetup()
            .WithNoActiveGame(playerId)
            .WithCreatedGame(gameId, GameMode.Pve, playerId)
            .WithParticipantAdd(gameId)
            .WithParticipants(gameId, [
                new GameParticipantEntity { Id = 1, GameId = gameId, PlayerId = playerId, SeatNumber = 1, IsConnected = true },
                new GameParticipantEntity { Id = 2, GameId = gameId, PlayerId = 1, SeatNumber = 2, IsConnected = true }
            ])
            .WithPlayers(gameId, [
                new PlayerEntity { Id = playerId, Guid = Guid.NewGuid() },
                new PlayerEntity { Id = 1, Guid = Guid.NewGuid() }
            ])
            .WithRoundCreated(gameId, 1);

        var game = await setup.GetInstance().StartGameAsync(playerId, GameMode.Pve, 2, CancellationToken.None);

        Assert.AreEqual(gameId, game.Id);
        setup.RoundRepository.Verify(r => r.CreateAsync(gameId, 1, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task StartGameAsync_PvpMode_CreatesLobbyWithoutRound()
    {
        var playerId = 5;
        var gameId = 2;
        var setup = new MockSetup()
            .WithNoActiveGame(playerId)
            .WithCreatedGame(gameId, GameMode.Pvp, playerId)
            .WithParticipantAdd(gameId);

        await setup.GetInstance().StartGameAsync(playerId, GameMode.Pvp, 2, CancellationToken.None);

        setup.RoundRepository.Verify(r => r.CreateAsync(It.IsAny<int>(), It.IsAny<short>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task JoinAsync_LastSeatFills_AutoStartsGame()
    {
        var joinerPlayerId = 7;
        var joinToken = Guid.NewGuid();
        var gameId = 3;
        var now = DateTime.UtcNow;

        var pendingGame = new GameEntity
        {
            Id = gameId, Guid = Guid.NewGuid(), GameMode = (short)GameMode.Pvp, Status = (short)GameStatus.Pending,
            ExpectedPlayers = 2, LobbyDeadline = now.AddMinutes(2), InitiatorPlayerId = 10
        };

        var setup = new MockSetup()
            .WithNoActiveGame(joinerPlayerId)
            .WithGameByJoinToken(joinToken, pendingGame)
            .WithParticipantAdd(gameId)
            .WithParticipants(gameId, [
                new GameParticipantEntity { Id = 1, GameId = gameId, PlayerId = 10, SeatNumber = 1, IsConnected = true }
            ])
            .WithParticipantsAfterJoin(gameId, [
                new GameParticipantEntity { Id = 1, GameId = gameId, PlayerId = 10, SeatNumber = 1, IsConnected = true },
                new GameParticipantEntity { Id = 2, GameId = gameId, PlayerId = joinerPlayerId, SeatNumber = 2, IsConnected = true }
            ])
            .WithGameStarted(gameId, pendingGame)
            .WithPlayers(gameId, [
                new PlayerEntity { Id = 10, Guid = Guid.NewGuid() },
                new PlayerEntity { Id = joinerPlayerId, Guid = Guid.NewGuid() }
            ])
            .WithRoundCreated(gameId, 1);

        await setup.GetInstance().JoinAsync(joinToken, joinerPlayerId, CancellationToken.None);

        setup.GameRepository.Verify(r => r.StartAsync(gameId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        setup.RoundRepository.Verify(r => r.CreateAsync(gameId, 1, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task JoinAsync_ActiveGameExists_ThrowsStructuredConflictException()
    {
        var joinerPlayerId = 7;
        var joinToken = Guid.NewGuid();
        var activeGameGuid = Guid.NewGuid();
        var setup = new MockSetup()
            .WithActiveGameForPlayer(joinerPlayerId, new GameEntity
            {
                Id = 5,
                Guid = activeGameGuid,
                GameMode = (short)GameMode.Pve,
                Status = (short)GameStatus.Active,
                TotalRounds = 5,
                StartedAt = DateTime.UtcNow
            })
            .WithGameByJoinToken(joinToken, new GameEntity
            {
                Id = 3, Status = (short)GameStatus.Pending, ExpectedPlayers = 2,
                LobbyDeadline = DateTime.UtcNow.AddMinutes(2), InitiatorPlayerId = 10
            });

        var ex = await Assert.ThrowsAsync<ActiveGameConflictException>(
            () => setup.GetInstance().JoinAsync(joinToken, joinerPlayerId, CancellationToken.None));

        Assert.AreEqual(activeGameGuid, ex.ActiveGame.GameGuid);
        setup.ParticipantRepository.Verify(r => r.AddAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<short>(), It.IsAny<CancellationToken>()), Times.Never);
        setup.GameRepository.Verify(r => r.StartAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task ExpireLobbyAsync_GameAlreadyActive_ShortCircuitsWithoutAbort()
    {
        var gameId = 8;
        var setup = new MockSetup()
            .WithGameById(gameId, new GameEntity { Id = gameId, Status = (short)GameStatus.Active });

        await setup.GetInstance().ExpireLobbyAsync(gameId, CancellationToken.None);

        setup.PersistenceService.Verify(s => s.AbortGameAsync(It.IsAny<int>(), It.IsAny<AbortReason>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task ExpireLobbyAsync_PendingGame_AbortsAndBroadcasts()
    {
        var gameGuid = Guid.NewGuid();
        var gameId = 9;
        var setup = new MockSetup()
            .WithGameById(gameId, new GameEntity { Id = gameId, Guid = gameGuid, Status = (short)GameStatus.Pending });

        await setup.GetInstance().ExpireLobbyAsync(gameId, CancellationToken.None);

        setup.PersistenceService.Verify(s => s.AbortGameAsync(gameId, AbortReason.LobbyTimeout, It.IsAny<CancellationToken>()), Times.Once);
        setup.Notifier.Verify(n => n.GameAbortedAsync(gameGuid, It.IsAny<GameAbortedDto>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task ResolveExpiredRoundAsync_AlreadyResolved_ShortCircuits()
    {
        var roundId = 20;
        var setup = new MockSetup()
            .WithRoundById(roundId, new RoundEntity { Id = roundId, State = (short)RoundState.Resolved });

        await setup.GetInstance().ResolveExpiredRoundAsync(roundId, CancellationToken.None);

        setup.PersistenceService.Verify(s => s.ResolveRoundAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task ResolveExpiredRoundAsync_NotLastRound_BroadcastsRoundResolvedAndStartsNext()
    {
        var roundId = 30;
        var gameId = 15;
        var gameGuid = Guid.NewGuid();
        var game = new GameEntity { Id = gameId, Guid = gameGuid, TotalRounds = 5, Status = (short)GameStatus.Active };

        var setup = new MockSetup()
            .WithRoundById(roundId, new RoundEntity { Id = roundId, GameId = gameId, RoundNumber = 1, State = (short)RoundState.WaitingForMoves })
            .WithGameById(gameId, game)
            .WithResolution(gameId, roundId)
            .WithPlayers(gameId, [new PlayerEntity { Id = 2, Guid = Guid.NewGuid() }])
            .WithParticipants(gameId, [new GameParticipantEntity { Id = 1, GameId = gameId, PlayerId = 2, SeatNumber = 1, IsConnected = true }])
            .WithRoundCreated(gameId, 2);

        await setup.GetInstance().ResolveExpiredRoundAsync(roundId, CancellationToken.None);

        setup.Notifier.Verify(n => n.RoundResolvedAsync(gameGuid, It.IsAny<RoundResolvedDto>(), It.IsAny<CancellationToken>()), Times.Once);
        setup.RoundRepository.Verify(r => r.CreateAsync(gameId, 2, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task ResolveExpiredRoundAsync_LastRound_BroadcastsGameCompleted()
    {
        var roundId = 31;
        var gameId = 16;
        var gameGuid = Guid.NewGuid();
        var game = new GameEntity { Id = gameId, Guid = gameGuid, TotalRounds = 1, Status = (short)GameStatus.Active };

        var setup = new MockSetup()
            .WithRoundById(roundId, new RoundEntity { Id = roundId, GameId = gameId, RoundNumber = 1, State = (short)RoundState.WaitingForMoves })
            .WithGameById(gameId, game)
            .WithResolution(gameId, roundId)
            .WithPlayers(gameId, [new PlayerEntity { Id = 2, Guid = Guid.NewGuid() }])
            .WithParticipants(gameId, [new GameParticipantEntity { Id = 1, GameId = gameId, PlayerId = 2, SeatNumber = 1, IsConnected = true }])
            .WithCompletion(gameId);

        await setup.GetInstance().ResolveExpiredRoundAsync(roundId, CancellationToken.None);

        setup.Notifier.Verify(n => n.RoundResolvedAsync(gameGuid, It.IsAny<RoundResolvedDto>(), It.IsAny<CancellationToken>()), Times.Once);
        setup.Notifier.Verify(n => n.GameCompletedAsync(gameGuid, It.IsAny<GameCompletedDto>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task StartGameAsync_MassDisconnectAtRoundStart_AbortsGame()
    {
        var playerId = 5;
        var gameId = 10;
        var gameGuid = Guid.NewGuid();

        var setup = new MockSetup()
            .WithNoActiveGame(playerId)
            .WithCreatedGame(gameId, GameMode.Pve, playerId, gameGuid)
            .WithParticipantAdd(gameId)
            .WithParticipants(gameId, [
                new GameParticipantEntity { Id = 1, GameId = gameId, PlayerId = playerId, SeatNumber = 1, IsConnected = false },
                new GameParticipantEntity { Id = 2, GameId = gameId, PlayerId = 1, SeatNumber = 2, IsConnected = false }
            ]);

        await setup.GetInstance().StartGameAsync(playerId, GameMode.Pve, 2, CancellationToken.None);

        setup.PersistenceService.Verify(s => s.AbortGameAsync(gameId, AbortReason.MassDisconnect, It.IsAny<CancellationToken>()), Times.Once);
        setup.Notifier.Verify(n => n.GameAbortedAsync(gameGuid, It.IsAny<GameAbortedDto>(), It.IsAny<CancellationToken>()), Times.Once);
        setup.RoundRepository.Verify(r => r.CreateAsync(It.IsAny<int>(), It.IsAny<short>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_WithConnectionId_SendsMoveAcknowledged()
    {
        var gameId = 20;
        var playerId = 5;
        var roundId = 1;
        var connectionId = "conn-abc";
        var round = new RoundEntity { Id = roundId, GameId = gameId, RoundNumber = 1, State = (short)RoundState.WaitingForMoves, DeadlineAt = DateTime.UtcNow.AddSeconds(60) };

        var setup = new MockSetup()
            .WithCurrentRound(gameId, round)
            .WithSubmitMove(roundId, playerId)
            .WithParticipants(gameId, [
                new GameParticipantEntity { Id = 1, GameId = gameId, PlayerId = playerId, SeatNumber = 1, LeftAt = null }
            ])
            .WithRoundMoves(roundId, []);

        await setup.GetInstance().SubmitMoveAsync(gameId, 1, playerId, Move.Rock, connectionId, CancellationToken.None);

        setup.Notifier.Verify(n => n.MoveAcknowledgedAsync(connectionId, It.IsAny<MoveAcknowledgedDto>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_WithoutConnectionId_DoesNotSendMoveAcknowledged()
    {
        var gameId = 21;
        var playerId = 5;
        var roundId = 1;
        var round = new RoundEntity { Id = roundId, GameId = gameId, RoundNumber = 1, State = (short)RoundState.WaitingForMoves, DeadlineAt = DateTime.UtcNow.AddSeconds(60) };

        var setup = new MockSetup()
            .WithCurrentRound(gameId, round)
            .WithSubmitMove(roundId, playerId)
            .WithParticipants(gameId, [
                new GameParticipantEntity { Id = 1, GameId = gameId, PlayerId = playerId, SeatNumber = 1, LeftAt = null }
            ])
            .WithRoundMoves(roundId, []);

        await setup.GetInstance().SubmitMoveAsync(gameId, 1, playerId, Move.Rock, string.Empty, CancellationToken.None);

        setup.Notifier.Verify(n => n.MoveAcknowledgedAsync(It.IsAny<string>(), It.IsAny<MoveAcknowledgedDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task HandleParticipantConnectionAsync_Connected_RestoresPresenceAndBroadcasts()
    {
        var gameId = 30;
        var playerId = 5;
        var playerGuid = Guid.NewGuid();
        var gameGuid = Guid.NewGuid();
        var setup = new MockSetup()
            .WithGameById(gameId, new GameEntity { Id = gameId, Guid = gameGuid, Status = (short)GameStatus.Active })
            .WithPlayers(gameId, [new PlayerEntity { Id = playerId, Guid = playerGuid }]);

        await setup.GetInstance().HandleParticipantConnectionAsync(gameId, playerId, true, CancellationToken.None);

        setup.ParticipantRepository.Verify(r => r.RestorePresenceAsync(gameId, playerId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        setup.ParticipantRepository.Verify(r => r.SetConnectionAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
        setup.Notifier.Verify(n => n.ParticipantConnectionChangedAsync(gameGuid,
            It.Is<ParticipantConnectionChangedDto>(d => d.PlayerGuid == playerGuid && d.Connected),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task HandleParticipantConnectionAsync_Disconnected_OnlyUpdatesConnectionAndBroadcasts()
    {
        var gameId = 31;
        var playerId = 5;
        var playerGuid = Guid.NewGuid();
        var gameGuid = Guid.NewGuid();
        var setup = new MockSetup()
            .WithGameById(gameId, new GameEntity { Id = gameId, Guid = gameGuid, Status = (short)GameStatus.Active })
            .WithPlayers(gameId, [new PlayerEntity { Id = playerId, Guid = playerGuid }]);

        await setup.GetInstance().HandleParticipantConnectionAsync(gameId, playerId, false, CancellationToken.None);

        setup.ParticipantRepository.Verify(r => r.RestorePresenceAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
        setup.ParticipantRepository.Verify(r => r.SetConnectionAsync(gameId, playerId, false, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        setup.Notifier.Verify(n => n.ParticipantConnectionChangedAsync(gameGuid,
            It.Is<ParticipantConnectionChangedDto>(d => d.PlayerGuid == playerGuid && !d.Connected),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private class MockSetup
    {
        public Mock<IDbConnection> DbConnection { get; } = new();
        public Mock<IGameRepository> GameRepository { get; } = new();
        public Mock<IGameParticipantRepository> ParticipantRepository { get; } = new();
        public Mock<IRoundRepository> RoundRepository { get; } = new();
        public Mock<IRoundMoveRepository> RoundMoveRepository { get; } = new();
        public Mock<IGamePersistenceService> PersistenceService { get; } = new();
        public Mock<IGameNotifier> Notifier { get; } = new();
        private readonly Mock<IGameClock> _clock = new();
        private readonly Mock<IAdvisoryLockService> _advisoryLock = new();

        private bool _participantsAfterJoinSetup;
        private IReadOnlyList<GameParticipantEntity> _firstParticipants = [];
        private IReadOnlyList<GameParticipantEntity> _afterJoinParticipants = [];

        public MockSetup()
        {
            _clock.Setup(c => c.UtcNow).Returns(DateTime.UtcNow);
            _advisoryLock.Setup(l => l.AcquireAsync(It.IsAny<long>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            DbConnection.Setup(c => c.BeginTransaction()).Returns(Mock.Of<IDbTransaction>());
            DbConnection.Setup(c => c.BeginTransaction(It.IsAny<IsolationLevel>())).Returns(Mock.Of<IDbTransaction>());
            Notifier.Setup(n => n.GameStartedAsync(It.IsAny<Guid>(), It.IsAny<GameStartedDto>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            Notifier.Setup(n => n.RoundStartedAsync(It.IsAny<Guid>(), It.IsAny<RoundStartedDto>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            Notifier.Setup(n => n.RoundResolvedAsync(It.IsAny<Guid>(), It.IsAny<RoundResolvedDto>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            Notifier.Setup(n => n.MoveAcknowledgedAsync(It.IsAny<string>(), It.IsAny<MoveAcknowledgedDto>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            Notifier.Setup(n => n.GameCompletedAsync(It.IsAny<Guid>(), It.IsAny<GameCompletedDto>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            Notifier.Setup(n => n.LobbyUpdatedAsync(It.IsAny<Guid>(), It.IsAny<LobbyStateDto>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            Notifier.Setup(n => n.GameAbortedAsync(It.IsAny<Guid>(), It.IsAny<GameAbortedDto>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            Notifier.Setup(n => n.ParticipantConnectionChangedAsync(It.IsAny<Guid>(), It.IsAny<ParticipantConnectionChangedDto>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            PersistenceService.Setup(s => s.AbortGameAsync(It.IsAny<int>(), It.IsAny<AbortReason>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        }


        public MockSetup WithActiveGameForPlayer(int playerId, GameEntity game)
        {
            ParticipantRepository.Setup(r => r.GetActiveGameForPlayerAsync(playerId, It.IsAny<CancellationToken>())).ReturnsAsync(game);
            return this;
        }

        public MockSetup WithNoActiveGame(int playerId)
        {
            ParticipantRepository.Setup(r => r.GetActiveGameForPlayerAsync(playerId, It.IsAny<CancellationToken>())).ReturnsAsync((GameEntity?)null);
            return this;
        }

        public MockSetup WithCreatedGame(int gameId, GameMode mode, int initiatorPlayerId, Guid? gameGuid = null)
        {
            var game = new GameEntity
            {
                Id = gameId, Guid = gameGuid ?? Guid.NewGuid(), GameMode = (short)mode,
                Status = mode == GameMode.Pve ? (short)GameStatus.Active : (short)GameStatus.Pending,
                TotalRounds = 5, InitiatorPlayerId = initiatorPlayerId, ExpectedPlayers = 2
            };
            GameRepository.Setup(r => r.CreateAsync(It.IsAny<GameEntity>(), It.IsAny<CancellationToken>())).ReturnsAsync(game);
            GameRepository.Setup(r => r.GetByIdAsync(gameId, It.IsAny<CancellationToken>())).ReturnsAsync(game);
            return this;
        }

        public MockSetup WithGameById(int gameId, GameEntity game)
        {
            GameRepository.Setup(r => r.GetByIdAsync(gameId, It.IsAny<CancellationToken>())).ReturnsAsync(game);
            return this;
        }

        public MockSetup WithGameByJoinToken(Guid joinToken, GameEntity game)
        {
            GameRepository.Setup(r => r.GetByJoinTokenAsync(joinToken, It.IsAny<CancellationToken>())).ReturnsAsync(game);
            return this;
        }

        public MockSetup WithGameStarted(int gameId, GameEntity updatedGame)
        {
            GameRepository.Setup(r => r.StartAsync(gameId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);
            var activeGame = new GameEntity { Id = updatedGame.Id, Guid = updatedGame.Guid, GameMode = updatedGame.GameMode, Status = (short)GameStatus.Active, TotalRounds = updatedGame.TotalRounds, InitiatorPlayerId = updatedGame.InitiatorPlayerId, ExpectedPlayers = updatedGame.ExpectedPlayers };
            GameRepository.Setup(r => r.GetByIdAsync(gameId, It.IsAny<CancellationToken>())).ReturnsAsync(activeGame);
            return this;
        }

        public MockSetup WithParticipantAdd(int gameId)
        {
            ParticipantRepository.Setup(r => r.AddAsync(gameId, It.IsAny<int>(), It.IsAny<short>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GameParticipantEntity { GameId = gameId });
            return this;
        }

        public MockSetup WithParticipants(int gameId, IReadOnlyList<GameParticipantEntity> participants)
        {
            _firstParticipants = participants;
            if (!_participantsAfterJoinSetup)
                ParticipantRepository.Setup(r => r.GetForGameAsync(gameId, It.IsAny<CancellationToken>())).ReturnsAsync(participants);
            return this;
        }

        public MockSetup WithParticipantsAfterJoin(int gameId, IReadOnlyList<GameParticipantEntity> afterJoin)
        {
            _afterJoinParticipants = afterJoin;
            _participantsAfterJoinSetup = true;
            ParticipantRepository
                .SetupSequence(r => r.GetForGameAsync(gameId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(_firstParticipants)
                .ReturnsAsync(_afterJoinParticipants)
                .ReturnsAsync(_afterJoinParticipants);
            return this;
        }

        public MockSetup WithPlayers(int gameId, IReadOnlyList<PlayerEntity> players)
        {
            GameRepository.Setup(r => r.GetPlayersForGameAsync(gameId, It.IsAny<CancellationToken>())).ReturnsAsync(players);
            return this;
        }

        public MockSetup WithRoundCreated(int gameId, short roundNumber)
        {
            RoundRepository.Setup(r => r.CreateAsync(gameId, roundNumber, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RoundEntity { Id = 1, GameId = gameId, RoundNumber = roundNumber, DeadlineAt = DateTime.UtcNow.AddSeconds(10) });
            return this;
        }

        public MockSetup WithRoundById(int roundId, RoundEntity round)
        {
            RoundRepository.Setup(r => r.GetByIdAsync(roundId, It.IsAny<CancellationToken>())).ReturnsAsync(round);
            return this;
        }

        public MockSetup WithCurrentRound(int gameId, RoundEntity round)
        {
            RoundRepository.Setup(r => r.GetCurrentAsync(gameId, It.IsAny<CancellationToken>())).ReturnsAsync(round);
            return this;
        }

        public MockSetup WithSubmitMove(int roundId, int playerId)
        {
            RoundMoveRepository.Setup(r => r.SubmitAsync(roundId, playerId, It.IsAny<Move>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RoundMoveEntity { RoundId = roundId, PlayerId = playerId });
            return this;
        }

        public MockSetup WithRoundMoves(int roundId, IReadOnlyList<RoundMoveEntity> moves)
        {
            RoundMoveRepository.Setup(r => r.GetForRoundAsync(roundId, It.IsAny<CancellationToken>())).ReturnsAsync(moves);
            return this;
        }

        public MockSetup WithResolution(int gameId, int roundId)
        {
            var resolution = new RoundResolutionDto(
                roundId,
                false,
                DateTime.UtcNow,
                new Dictionary<int, RoundResults>(),
                new Dictionary<int, short>(),
                new Dictionary<int, Move?>(),
                new Dictionary<int, int>());
            PersistenceService.Setup(s => s.ResolveRoundAsync(gameId, roundId, It.IsAny<CancellationToken>())).ReturnsAsync(resolution);
            return this;
        }

        public MockSetup WithCompletion(int gameId)
        {
            var completion = new GameCompletionDto(
                gameId,
                true,
                new Dictionary<int, MatchResults>(),
                new Dictionary<int, Guid>(),
                new Dictionary<int, int>());
            PersistenceService.Setup(s => s.CompleteGameAsync(gameId, It.IsAny<CancellationToken>())).ReturnsAsync(completion);
            return this;
        }

        public GameOrchestrator GetInstance() =>
            new(
                DbConnection.Object,
                GameRepository.Object,
                ParticipantRepository.Object,
                RoundRepository.Object,
                RoundMoveRepository.Object,
                PersistenceService.Object,
                Notifier.Object,
                _clock.Object,
                _advisoryLock.Object,
                Options.Create(new GameOptions()));
    }
}
