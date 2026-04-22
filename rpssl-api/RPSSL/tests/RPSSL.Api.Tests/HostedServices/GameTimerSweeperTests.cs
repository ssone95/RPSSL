using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using RPSSL.Api.HostedServices;
using RPSSL.Core.Entities.Games;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Models.Configuration;

namespace RPSSL.Api.Tests.HostedServices;

[TestClass]
public class GameTimerSweeperTests
{
    [TestMethod]
    public async Task Tick_ExpiredLobby_CallsExpireLobbyAsync()
    {
        var gameId = 7;
        var expiredGame = new GameEntity { Id = gameId, Guid = Guid.NewGuid(), Status = (short)GameStatus.Pending };
        var setup = new MockSetup()
            .WithExpiredLobbies([expiredGame])
            .WithNoExpiredRounds();

        await setup.RunOneTick(CancellationToken.None);

        setup.Orchestrator.Verify(o => o.ExpireLobbyAsync(gameId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Tick_ExpiredRound_CallsResolveExpiredRoundAsync()
    {
        var roundId = 42;
        var expiredRound = new RoundEntity { Id = roundId, GameId = 1, RoundNumber = 1, State = (short)RoundState.WaitingForMoves };
        var setup = new MockSetup()
            .WithNoExpiredLobbies()
            .WithExpiredRounds([expiredRound]);

        await setup.RunOneTick(CancellationToken.None);

        setup.Orchestrator.Verify(o => o.ResolveExpiredRoundAsync(roundId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Tick_NoExpiredItems_NeitherMethodCalled()
    {
        var setup = new MockSetup()
            .WithNoExpiredLobbies()
            .WithNoExpiredRounds();

        await setup.RunOneTick(CancellationToken.None);

        setup.Orchestrator.Verify(o => o.ExpireLobbyAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        setup.Orchestrator.Verify(o => o.ResolveExpiredRoundAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task Tick_ExpireLobbyThrows_DoesNotPropagateException()
    {
        var expiredGame = new GameEntity { Id = 1, Guid = Guid.NewGuid(), Status = (short)GameStatus.Pending };
        var setup = new MockSetup()
            .WithExpiredLobbies([expiredGame])
            .WithNoExpiredRounds()
            .WithExpireLobbyThrowing();

        await setup.RunOneTick(CancellationToken.None);
    }

    [TestMethod]
    public async Task Tick_ResolveRoundThrows_DoesNotPropagateException()
    {
        var expiredRound = new RoundEntity { Id = 1, GameId = 1, RoundNumber = 1 };
        var setup = new MockSetup()
            .WithNoExpiredLobbies()
            .WithExpiredRounds([expiredRound])
            .WithResolveRoundThrowing();

        await setup.RunOneTick(CancellationToken.None);
    }

    [TestMethod]
    public async Task Tick_ClockNowUsedForBothPasses()
    {
        var frozenNow = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var setup = new MockSetup(frozenNow)
            .WithNoExpiredLobbies()
            .WithNoExpiredRounds();

        await setup.RunOneTick(CancellationToken.None);

        setup.GameRepository.Verify(r => r.GetExpiredLobbiesAsync(frozenNow, It.IsAny<CancellationToken>()), Times.Once);
        setup.RoundRepository.Verify(r => r.GetExpiredActiveRoundsAsync(frozenNow, It.IsAny<CancellationToken>()), Times.Once);
    }

    private class MockSetup
    {
        public Mock<IGameOrchestrator> Orchestrator { get; } = new();
        public Mock<IGameRepository> GameRepository { get; } = new();
        public Mock<IRoundRepository> RoundRepository { get; } = new();
        private readonly Mock<IGameClock> _clock = new();
        private readonly Mock<IServiceScopeFactory> _scopeFactory = new();

        public MockSetup(DateTime? frozenNow = null)
        {
            _clock.Setup(c => c.UtcNow).Returns(frozenNow ?? DateTime.UtcNow);

            Orchestrator.Setup(o => o.ExpireLobbyAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            Orchestrator.Setup(o => o.ResolveExpiredRoundAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var provider = new Mock<IServiceProvider>();
            provider.Setup(p => p.GetService(typeof(IRoundRepository))).Returns(RoundRepository.Object);
            provider.Setup(p => p.GetService(typeof(IGameRepository))).Returns(GameRepository.Object);
            provider.Setup(p => p.GetService(typeof(IGameOrchestrator))).Returns(Orchestrator.Object);
            provider.Setup(p => p.GetService(typeof(IGameClock))).Returns(_clock.Object);

            var scope = new Mock<IServiceScope>();
            scope.Setup(s => s.ServiceProvider).Returns(provider.Object);
            scope.As<IAsyncDisposable>().Setup(s => s.DisposeAsync()).Returns(ValueTask.CompletedTask);

            _scopeFactory.Setup(f => f.CreateScope()).Returns(scope.Object);
        }

        public MockSetup WithExpiredLobbies(IReadOnlyList<GameEntity> lobbies)
        {
            GameRepository.Setup(r => r.GetExpiredLobbiesAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(lobbies);
            return this;
        }

        public MockSetup WithNoExpiredLobbies()
            => WithExpiredLobbies([]);

        public MockSetup WithExpiredRounds(IReadOnlyList<RoundEntity> rounds)
        {
            RoundRepository.Setup(r => r.GetExpiredActiveRoundsAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(rounds);
            return this;
        }

        public MockSetup WithNoExpiredRounds()
            => WithExpiredRounds([]);

        public MockSetup WithExpireLobbyThrowing()
        {
            Orchestrator.Setup(o => o.ExpireLobbyAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("lobby error"));
            return this;
        }

        public MockSetup WithResolveRoundThrowing()
        {
            Orchestrator.Setup(o => o.ResolveExpiredRoundAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("round error"));
            return this;
        }

        public async Task RunOneTick(CancellationToken cancellationToken)
        {
            var options = Options.Create(new GameOptions
            {
                TimerSweeperIntervalMs = 100,
                TimerSweeperParallelism = 4
            });

            var sut = new GameTimerSweeperService(
                _scopeFactory.Object,
                options,
                NullLogger<GameTimerSweeperService>.Instance);

            await sut.RunTickAsync(cancellationToken);
        }
    }
}



