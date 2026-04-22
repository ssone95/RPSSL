using Moq;
using RPSSL.Application.Services.Game;
using RPSSL.Core.Entities.Games;
using RPSSL.Core.Entities.Players;
using RPSSL.Core.Enums;
using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Common;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Players;
using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Application.Tests.Services.Game;

[TestClass]
public class GameFacadeServiceTests
{
    [TestMethod]
    [DataRow(FacadeOperation.StartPve)]
    [DataRow(FacadeOperation.StartPvp)]
    [DataRow(FacadeOperation.StartMultiplayer)]
    [DataRow(FacadeOperation.Join)]
    public async Task GameplayEntryPoint_ActiveSuspension_BlocksBeforeOrchestrator(FacadeOperation operation)
    {
        var player = new PlayerEntity { Id = 11, UserId = 5, Guid = Guid.NewGuid() };
        var suspendedUntil = DateTime.UtcNow.AddMinutes(5);
        var setup = new MockSetup()
            .WithCurrentUser(5, "alice")
            .WithEnsuredProfile(5, "alice", player)
            .WithGuardThrows(player.Id, new PlayerSuspendedException(suspendedUntil));

        await Assert.ThrowsAsync<PlayerSuspendedException>(
            () => InvokeOperationAsync(setup.GetInstance(), operation));

        setup.Orchestrator.Verify(o => o.StartGameAsync(It.IsAny<int>(), It.IsAny<GameMode>(), It.IsAny<short>(), It.IsAny<CancellationToken>()), Times.Never);
        setup.Orchestrator.Verify(o => o.JoinAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task StartPveAsync_PlayablePlayer_CallsOrchestrator()
    {
        var player = new PlayerEntity { Id = 12, UserId = 6, Guid = Guid.NewGuid() };
        var game = new GameEntity
        {
            Id = 20,
            Guid = Guid.NewGuid(),
            GameMode = (short)GameMode.Pve,
            Status = (short)GameStatus.Active,
            TotalRounds = 5,
            ExpectedPlayers = 2
        };
        var setup = new MockSetup()
            .WithCurrentUser(6, "bob")
            .WithEnsuredProfile(6, "bob", player)
            .WithPlayableGuard(player.Id)
            .WithStartGame(player.Id, GameMode.Pve, 2, game);

        var result = await setup.GetInstance().StartPveAsync(CancellationToken.None);

        Assert.AreEqual(game.Guid, result.GameGuid);
        setup.PlayerProfileService.Verify(s => s.GuardPlayableAsync(player.Id, It.IsAny<CancellationToken>()), Times.Once);
        setup.Orchestrator.Verify(o => o.StartGameAsync(player.Id, GameMode.Pve, 2, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task GetStateAsync_PendingGame_MapsParticipantMatchResultPending()
    {
        var gameGuid = Guid.NewGuid();
        var playerGuid = Guid.NewGuid();
        var game = new GameEntity
        {
            Id = 30,
            Guid = gameGuid,
            GameMode = (short)GameMode.Pvp,
            Status = (short)GameStatus.Pending,
            TotalRounds = 5,
            ExpectedPlayers = 2
        };
        var participant = new GameParticipantEntity { Id = 1, GameId = game.Id, PlayerId = 12, SeatNumber = 1, MatchResult = (short)MatchResults.Win };
        var player = new PlayerEntity { Id = 12, Guid = playerGuid, DisplayName = "alice" };
        var setup = new MockSetup()
            .WithGameByGuid(gameGuid, game)
            .WithParticipants(game.Id, [participant])
            .WithPlayers(game.Id, [player]);

        var result = await setup.GetInstance().GetStateAsync(gameGuid, CancellationToken.None);

        Assert.AreEqual("Pending", result.Participants.Single().MatchResult);
    }

    [TestMethod]
    public async Task GetStateAsync_CompletedGame_MapsParticipantMatchResult()
    {
        var gameGuid = Guid.NewGuid();
        var playerGuid = Guid.NewGuid();
        var game = new GameEntity
        {
            Id = 31,
            Guid = gameGuid,
            GameMode = (short)GameMode.Pvp,
            Status = (short)GameStatus.Completed,
            TotalRounds = 5,
            ExpectedPlayers = 2
        };
        var participant = new GameParticipantEntity { Id = 1, GameId = game.Id, PlayerId = 12, SeatNumber = 1, MatchResult = (short)MatchResults.Loss };
        var player = new PlayerEntity { Id = 12, Guid = playerGuid, DisplayName = "alice" };
        var setup = new MockSetup()
            .WithGameByGuid(gameGuid, game)
            .WithParticipants(game.Id, [participant])
            .WithPlayers(game.Id, [player]);

        var result = await setup.GetInstance().GetStateAsync(gameGuid, CancellationToken.None);

        Assert.AreEqual("Loss", result.Participants.Single().MatchResult);
    }

    private static async Task InvokeOperationAsync(GameFacadeService service, FacadeOperation operation)
    {
        switch (operation)
        {
            case FacadeOperation.StartPve:
                await service.StartPveAsync(CancellationToken.None);
                break;
            case FacadeOperation.StartPvp:
                await service.StartPvpAsync(CancellationToken.None);
                break;
            case FacadeOperation.StartMultiplayer:
                await service.StartMultiplayerAsync(4, CancellationToken.None);
                break;
            case FacadeOperation.Join:
                await service.JoinAsync(Guid.NewGuid(), CancellationToken.None);
                break;
        }
    }

    public enum FacadeOperation
    {
        StartPve,
        StartPvp,
        StartMultiplayer,
        Join
    }

    private class MockSetup
    {
        public Mock<ICurrentUserContext> CurrentUser { get; } = new();
        public Mock<IPlayerProfileService> PlayerProfileService { get; } = new();
        public Mock<IGameOrchestrator> Orchestrator { get; } = new();
        public Mock<IGameRepository> GameRepository { get; } = new();
        public Mock<IGameParticipantRepository> ParticipantRepository { get; } = new();
        public Mock<IRoundRepository> RoundRepository { get; } = new();
        public Mock<IApiUrlBuilder> ApiUrlBuilder { get; } = new();

        public MockSetup WithCurrentUser(int userId, string username)
        {
            CurrentUser.Setup(c => c.UserId).Returns(userId);
            CurrentUser.Setup(c => c.Username).Returns(username);
            return this;
        }

        public MockSetup WithEnsuredProfile(int userId, string displayName, PlayerEntity player)
        {
            PlayerProfileService
                .Setup(s => s.EnsureProfileAsync(userId, displayName, It.IsAny<CancellationToken>()))
                .ReturnsAsync(player);
            return this;
        }

        public MockSetup WithGuardThrows(int playerId, Exception exception)
        {
            PlayerProfileService
                .Setup(s => s.GuardPlayableAsync(playerId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(exception);
            return this;
        }

        public MockSetup WithPlayableGuard(int playerId)
        {
            PlayerProfileService
                .Setup(s => s.GuardPlayableAsync(playerId, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            return this;
        }

        public MockSetup WithStartGame(int playerId, GameMode mode, short expectedPlayers, GameEntity game)
        {
            Orchestrator
                .Setup(o => o.StartGameAsync(playerId, mode, expectedPlayers, It.IsAny<CancellationToken>()))
                .ReturnsAsync(game);
            return this;
        }

        public MockSetup WithGameByGuid(Guid gameGuid, GameEntity game)
        {
            GameRepository
                .Setup(r => r.GetByGuidAsync(gameGuid, It.IsAny<CancellationToken>()))
                .ReturnsAsync(game);
            return this;
        }

        public MockSetup WithParticipants(int gameId, IReadOnlyList<GameParticipantEntity> participants)
        {
            ParticipantRepository
                .Setup(r => r.GetForGameAsync(gameId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(participants);
            return this;
        }

        public MockSetup WithPlayers(int gameId, IReadOnlyList<PlayerEntity> players)
        {
            GameRepository
                .Setup(r => r.GetPlayersForGameAsync(gameId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(players);
            return this;
        }

        public GameFacadeService GetInstance() =>
            new(CurrentUser.Object,
                PlayerProfileService.Object,
                Orchestrator.Object,
                GameRepository.Object,
                ParticipantRepository.Object,
                RoundRepository.Object,
                ApiUrlBuilder.Object);
    }
}

