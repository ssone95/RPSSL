using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Entities.Games;
using RPSSL.Core.Entities.Players;
using RPSSL.Core.Entities.Users;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Players;
using RPSSL.Infrastructure.Abstractions.Users;
using RPSSL.Infrastructure.Models.Hub;

namespace RPSSL.Api.Tests.Hubs;

[TestClass]
public class GameHubTests
{
    [TestMethod]
    public async Task RoundStarted_TwoClientsInSameGroup_BothReceiveEvent()
    {
        var gameGuid = Guid.NewGuid();
        var setup = new MockSetup(gameGuid);

        var client1 = setup.CreateHubConnection();
        var client2 = setup.CreateHubConnection();

        var received1 = new TaskCompletionSource<RoundStartedDto>();
        var received2 = new TaskCompletionSource<RoundStartedDto>();

        client1.On<RoundStartedDto>("RoundStarted", dto => received1.TrySetResult(dto));
        client2.On<RoundStartedDto>("RoundStarted", dto => received2.TrySetResult(dto));

        await client1.StartAsync(TestContext.CancellationToken);
        await client2.StartAsync(TestContext.CancellationToken);

        await client1.InvokeAsync("JoinGameGroup", gameGuid, TestContext.CancellationToken);
        await client2.InvokeAsync("JoinGameGroup", gameGuid, TestContext.CancellationToken);

        var notifier = setup.Factory.Services.GetRequiredService<IGameNotifier>();
        var dto = new RoundStartedDto(1, DateTime.UtcNow.AddSeconds(30), []);
        await notifier.RoundStartedAsync(gameGuid, dto, TestContext.CancellationToken);

        var timeout = Task.Delay(TimeSpan.FromSeconds(5), TestContext.CancellationToken);
        await Task.WhenAll(
            Task.WhenAny(received1.Task, timeout),
            Task.WhenAny(received2.Task, timeout));

        Assert.IsTrue(received1.Task.IsCompletedSuccessfully, "Client 1 did not receive RoundStarted");
        Assert.IsTrue(received2.Task.IsCompletedSuccessfully, "Client 2 did not receive RoundStarted");
        Assert.AreEqual(dto.RoundNumber, received1.Task.Result.RoundNumber);
        Assert.AreEqual(dto.RoundNumber, received2.Task.Result.RoundNumber);

        await client1.DisposeAsync();
        await client2.DisposeAsync();
        setup.Dispose();
    }

    [TestMethod]
    public async Task RoundResolved_TwoClientsInSameGroup_BothReceiveEvent()
    {
        var gameGuid = Guid.NewGuid();
        var setup = new MockSetup(gameGuid);

        var client1 = setup.CreateHubConnection();
        var client2 = setup.CreateHubConnection();

        var received1 = new TaskCompletionSource<RoundResolvedDto>();
        var received2 = new TaskCompletionSource<RoundResolvedDto>();

        client1.On<RoundResolvedDto>("RoundResolved", dto => received1.TrySetResult(dto));
        client2.On<RoundResolvedDto>("RoundResolved", dto => received2.TrySetResult(dto));

        await client1.StartAsync(TestContext.CancellationToken);
        await client2.StartAsync(TestContext.CancellationToken);

        await client1.InvokeAsync("JoinGameGroup", gameGuid, TestContext.CancellationToken);
        await client2.InvokeAsync("JoinGameGroup", gameGuid, TestContext.CancellationToken);

        var notifier = setup.Factory.Services.GetRequiredService<IGameNotifier>();
        var dto = new RoundResolvedDto(1, [], [], DateTime.UtcNow, false);
        await notifier.RoundResolvedAsync(gameGuid, dto, TestContext.CancellationToken);

        var timeout = Task.Delay(TimeSpan.FromSeconds(5), TestContext.CancellationToken);
        await Task.WhenAll(
            Task.WhenAny(received1.Task, timeout),
            Task.WhenAny(received2.Task, timeout));

        Assert.IsTrue(received1.Task.IsCompletedSuccessfully, "Client 1 did not receive RoundResolved");
        Assert.IsTrue(received2.Task.IsCompletedSuccessfully, "Client 2 did not receive RoundResolved");

        await client1.DisposeAsync();
        await client2.DisposeAsync();
        setup.Dispose();
    }

    [TestMethod]
    public async Task LobbyUpdated_JoinedClient_ReceivesLobbyStateEvent()
    {
        var gameGuid = Guid.NewGuid();
        var setup = new MockSetup(gameGuid);
        var client = setup.CreateHubConnection();
        var received = new TaskCompletionSource<LobbyStateDto>();

        client.On<LobbyStateDto>("LobbyState", dto => received.TrySetResult(dto));

        await client.StartAsync(TestContext.CancellationToken);
        await client.InvokeAsync("JoinGameGroup", gameGuid, TestContext.CancellationToken);

        var notifier = setup.Factory.Services.GetRequiredService<IGameNotifier>();
        var dto = new LobbyStateDto([], 2, DateTime.UtcNow.AddMinutes(5));
        await notifier.LobbyUpdatedAsync(gameGuid, dto, TestContext.CancellationToken);

        var timeout = Task.Delay(TimeSpan.FromSeconds(5), TestContext.CancellationToken);
        await Task.WhenAny(received.Task, timeout);

        Assert.IsTrue(received.Task.IsCompletedSuccessfully, "Client did not receive LobbyState");

        await client.DisposeAsync();
        setup.Dispose();
    }

    [TestMethod]
    public async Task JoinGameGroup_LeftParticipant_RestoresPresenceAndReturnsStateWithoutAddingParticipant()
    {
        var gameGuid = Guid.NewGuid();
        var setup = new MockSetup(
            gameGuid,
            participants:
            [
                new GameParticipantEntity { Id = 1, GameId = 1, PlayerId = 20, SeatNumber = 1, IsConnected = false, LeftAt = DateTime.UtcNow },
                new GameParticipantEntity { Id = 2, GameId = 1, PlayerId = 21, SeatNumber = 2, IsConnected = true }
            ]);
        var client = setup.CreateHubConnection();

        await client.StartAsync(TestContext.CancellationToken);

        var state = await client.InvokeAsync<GameStateDto>("JoinGameGroup", gameGuid, TestContext.CancellationToken);

        Assert.AreEqual(gameGuid, state.GameGuid);
        setup.ParticipantRepository.Verify(r => r.AddAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<short>(), It.IsAny<CancellationToken>()), Times.Never);
        setup.Orchestrator.Verify(o => o.HandleParticipantConnectionAsync(1, 20, true, It.IsAny<CancellationToken>()), Times.Once);

        await client.DisposeAsync();
        setup.Dispose();
    }

    [TestMethod]
    public async Task JoinGameGroup_NonParticipant_RejectsWithoutAddingParticipant()
    {
        var gameGuid = Guid.NewGuid();
        var setup = new MockSetup(
            gameGuid,
            expectedPlayers: 3,
            participants:
            [
                new GameParticipantEntity { Id = 1, GameId = 1, PlayerId = 21, SeatNumber = 1, IsConnected = true }
            ]);
        var client = setup.CreateHubConnection();

        await client.StartAsync(TestContext.CancellationToken);

        await Assert.ThrowsAsync<HubException>(
            () => client.InvokeAsync<GameStateDto>("JoinGameGroup", gameGuid, TestContext.CancellationToken));

        setup.ParticipantRepository.Verify(r => r.AddAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<short>(), It.IsAny<CancellationToken>()), Times.Never);
        setup.Orchestrator.Verify(o => o.HandleParticipantConnectionAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);

        await client.DisposeAsync();
        setup.Dispose();
    }

    [TestMethod]
    public async Task JoinGameGroup_TerminalGame_RejectsParticipant()
    {
        var gameGuid = Guid.NewGuid();
        var setup = new MockSetup(gameGuid, status: GameStatus.Completed);
        var client = setup.CreateHubConnection();

        await client.StartAsync(TestContext.CancellationToken);

        await Assert.ThrowsAsync<HubException>(
            () => client.InvokeAsync<GameStateDto>("JoinGameGroup", gameGuid, TestContext.CancellationToken));

        setup.Orchestrator.Verify(o => o.HandleParticipantConnectionAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);

        await client.DisposeAsync();
        setup.Dispose();
    }

    public TestContext TestContext { get; set; } = null!;

    private class MockSetup : IDisposable
    {
        private static readonly Guid PlayerGuid1 = Guid.NewGuid();
        private static readonly Guid PlayerGuid2 = Guid.NewGuid();

        public WebApplicationFactory<Program> Factory { get; }
        public Mock<IGameParticipantRepository> ParticipantRepository { get; }
        public Mock<IGameOrchestrator> Orchestrator { get; }

        public MockSetup(
            Guid gameGuid,
            GameStatus status = GameStatus.Active,
            short expectedPlayers = 2,
            IReadOnlyList<GameParticipantEntity>? participants = null)
        {
            var userSync = new Mock<IUserSyncService>();
            userSync.Setup(s => s.SyncCurrentUserAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserEntity { Id = 10, Username = "testuser" });

            var playerRepo = new Mock<IPlayerRepository>();
            playerRepo.Setup(r => r.GetByUserIdAsync(10, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PlayerEntity { Id = 20, Guid = PlayerGuid1, UserId = 10 });

            var game = new GameEntity
            {
                Id = 1,
                Guid = gameGuid,
                Status = (short)status,
                GameMode = (short)GameMode.Pvp,
                TotalRounds = 5,
                ExpectedPlayers = expectedPlayers
            };

            var gameRepo = new Mock<IGameRepository>();
            gameRepo.Setup(r => r.GetByGuidAsync(gameGuid, It.IsAny<CancellationToken>()))
                .ReturnsAsync(game);
            gameRepo.Setup(r => r.GetPlayersForGameAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<PlayerEntity>
                {
                    new() { Id = 20, Guid = PlayerGuid1, UserId = 10, DisplayName = "Player1" },
                    new() { Id = 21, Guid = PlayerGuid2, UserId = 11, DisplayName = "Player2" }
                });

            participants ??= new List<GameParticipantEntity>
            {
                new() { Id = 1, GameId = 1, PlayerId = 20, SeatNumber = 1, IsConnected = true },
                new() { Id = 2, GameId = 1, PlayerId = 21, SeatNumber = 2, IsConnected = true }
            };

            ParticipantRepository = new Mock<IGameParticipantRepository>();
            ParticipantRepository.Setup(r => r.GetForGameAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(participants);

            Orchestrator = new Mock<IGameOrchestrator>();
            Orchestrator.Setup(o => o.HandleParticipantConnectionAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var gameFacade = new Mock<IGameFacadeService>();
            gameFacade.Setup(f => f.GetStateAsync(gameGuid, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GameStateDto(gameGuid, GameMode.Pvp, status.ToString(), 5, expectedPlayers, null, null, null, [], null));

            Factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.ConfigureAppConfiguration((_, config) =>
                    {
                        config.AddInMemoryCollection(new Dictionary<string, string?>
                        {
                            ["Cors:PolicyName"] = "TestPolicy",
                            ["Cors:AllowedOrigins:0"] = "*",
                            ["DistributedRandom:BaseUrl"] = "https://codechallenge.boohma.com"
                        });
                    });

                    builder.ConfigureTestServices(services =>
                    {
                        services.AddAuthentication("Test")
                            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });

                        services.AddAuthorization(options =>
                        {
                            options.AddPolicy("RequireRpsslUser", policy => policy.RequireAuthenticatedUser());
                            options.AddPolicy("RequireRpsslAdmin", policy => policy.RequireAuthenticatedUser());
                        });

                        services.Replace(ServiceDescriptor.Singleton(typeof(IUserSyncService), userSync.Object));
                        services.Replace(ServiceDescriptor.Singleton(typeof(IPlayerRepository), playerRepo.Object));
                        services.Replace(ServiceDescriptor.Singleton(typeof(IGameRepository), gameRepo.Object));
                        services.Replace(ServiceDescriptor.Singleton(typeof(IGameParticipantRepository), ParticipantRepository.Object));
                        services.Replace(ServiceDescriptor.Singleton(typeof(IGameOrchestrator), Orchestrator.Object));
                        services.Replace(ServiceDescriptor.Singleton(typeof(IGameFacadeService), gameFacade.Object));

                        services.AddSignalR(options => options.EnableDetailedErrors = true);

                        services.Configure<Microsoft.AspNetCore.SignalR.HubOptions>(options =>
                            options.EnableDetailedErrors = true);
                    });
                });
        }

        public HubConnection CreateHubConnection()
        {
            var httpClient = Factory.CreateDefaultClient();

            return new HubConnectionBuilder()
                .WithUrl($"{httpClient.BaseAddress}hubs/game", options =>
                {
                    options.HttpMessageHandlerFactory = _ => Factory.Server.CreateHandler();
                    options.Headers["Authorization"] = "Bearer test-token";
                })
                .Build();
        }

        public void Dispose() => Factory.Dispose();
    }

    private class TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.Name, "testuser"),
                new Claim("preferred_username", "testuser"),
                new Claim("sub", Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.Role, "rpsls-user")
            };
            var identity = new ClaimsIdentity(claims, "Test");
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, "Test");
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
