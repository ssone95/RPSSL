using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Users;


namespace RPSSL.Api.Tests.Controllers;

[TestClass]
public class LeaderboardControllerTests
{
    [TestMethod]
    public async Task GetLeaderboard_TopClamped_Returns200()
    {
        var setup = new MockSetup().WithLeaderboardEntries([]);

        var response = await setup.Client.GetAsync("/v2/leaderboard/Pve/500", TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        setup.LeaderboardFacade.Verify(s => s.GetLeaderboardAsync(GameMode.Pve, 100, It.IsAny<CancellationToken>()), Times.Once);
        setup.Dispose();
    }

    [TestMethod]
    public async Task GetLeaderboard_ModeNotProvided_Returns404()
    {
        var setup = new MockSetup();

        var response = await setup.Client.GetAsync("/v2/leaderboard", TestContext.CancellationToken);

        Assert.AreNotEqual(HttpStatusCode.OK, response.StatusCode);
        setup.Dispose();
    }

    [TestMethod]
    public async Task GetLeaderboard_DefaultTop_Uses10()
    {
        var setup = new MockSetup().WithLeaderboardEntries([]);

        var response = await setup.Client.GetAsync("/v2/leaderboard/Pvp", TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        setup.LeaderboardFacade.Verify(s => s.GetLeaderboardAsync(GameMode.Pvp, 10, It.IsAny<CancellationToken>()), Times.Once);
        setup.Dispose();
    }

    [TestMethod]
    public async Task GetLeaderboard_Unauthenticated_Returns401()
    {
        var setup = new MockSetup(anonymous: true);

        var response = await setup.Client.GetAsync("/v2/leaderboard/Pve", TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        setup.Dispose();
    }

    [TestMethod]
    public async Task GetScoreboard_Authenticated_Returns200WithFacadeResult()
    {
        var playerGuid = Guid.NewGuid();
        var gameGuid = Guid.NewGuid();
        var setup = new MockSetup()
            .WithScoreboardMatches([
                new ScoreboardMatchResponseDto(
                    gameGuid,
                    GameMode.Pvp,
                    DateTime.UtcNow,
                    "Win",
                    playerGuid,
                    [
                        new ScoreboardParticipantResponseDto(playerGuid, "alice", "Alice", 1, 9, "Win")
                    ])
            ]);

        var response = await setup.Client.GetAsync("/v2/leaderboard/Pvp/scoreboard", TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        setup.LeaderboardFacade.Verify(s => s.GetScoreboardAsync(GameMode.Pvp, It.IsAny<CancellationToken>()), Times.Once);

        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(TestContext.CancellationToken), cancellationToken: TestContext.CancellationToken);
        var first = body.RootElement[0];
        Assert.AreEqual(gameGuid, first.GetProperty("gameGuid").GetGuid());
        Assert.AreEqual(playerGuid, first.GetProperty("winnerPlayerGuid").GetGuid());
        Assert.AreEqual(playerGuid, first.GetProperty("participants")[0].GetProperty("playerGuid").GetGuid());
        AssertJsonDoesNotExposeInternalId(first);
        setup.Dispose();
    }

    [TestMethod]
    public async Task GetScoreboard_Unauthenticated_Returns401()
    {
        var setup = new MockSetup(anonymous: true);

        var response = await setup.Client.GetAsync("/v2/leaderboard/Pve/scoreboard", TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        setup.Dispose();
    }

    [TestMethod]
    public async Task GetScoreboard_InvalidMode_ReturnsNonOk()
    {
        var setup = new MockSetup();

        var response = await setup.Client.GetAsync("/v2/leaderboard/Nope/scoreboard", TestContext.CancellationToken);

        Assert.AreNotEqual(HttpStatusCode.OK, response.StatusCode);
        setup.Dispose();
    }

    [TestMethod]
    public async Task GetScoreboard_ModeNotProvided_ReturnsNonOk()
    {
        var setup = new MockSetup();

        var response = await setup.Client.GetAsync("/v2/leaderboard/scoreboard", TestContext.CancellationToken);

        Assert.AreNotEqual(HttpStatusCode.OK, response.StatusCode);
        setup.Dispose();
    }

    [TestMethod]
    public async Task ResetLeaderboard_Admin_CallsFacadeReset_Returns204()
    {
        var setup = new MockSetup();

        var response = await setup.Client.PostAsJsonAsync("/v2/leaderboard/reset", new { gameMode = "Pvp", reason = "Season ended" }, TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        setup.LeaderboardFacade.Verify(s => s.ResetModeAsync(GameMode.Pvp, "Season ended", It.IsAny<CancellationToken>()), Times.Once);
        setup.Dispose();
    }

    public TestContext TestContext { get; set; } = null!;

    private class MockSetup : IDisposable
    {
        public Mock<ILeaderboardFacadeService> LeaderboardFacade { get; } = new();
        private readonly WebApplicationFactory<Program> _factory;
        public HttpClient Client { get; }

        public MockSetup(bool anonymous = false)
        {
            LeaderboardFacade.Setup(s => s.GetLeaderboardAsync(It.IsAny<GameMode>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
            LeaderboardFacade.Setup(s => s.GetScoreboardAsync(It.IsAny<GameMode>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
            LeaderboardFacade.Setup(s => s.ResetModeAsync(It.IsAny<GameMode>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _factory = new WebApplicationFactory<Program>()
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
                        if (!anonymous)
                        {
                            services.AddAuthentication("Test")
                                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
                        }
                        services.AddAuthorization(opts =>
                        {
                            opts.AddPolicy("RequireRpsslUser", p => p.RequireAuthenticatedUser());
                            opts.AddPolicy("RequireRpsslAdmin", p => p.RequireAuthenticatedUser());
                        });
                        services.Replace(ServiceDescriptor.Singleton(typeof(ILeaderboardFacadeService), LeaderboardFacade.Object));
                        var ctx = new TestCurrentUserContext();
                        services.AddSingleton<ICurrentUserContext>(ctx);
                        services.AddSingleton<ICurrentUserContextSetter>(ctx);
                    });
                });

            Client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        }

        public MockSetup WithLeaderboardEntries(IReadOnlyList<LeaderboardEntryResponseDto> entries)
        {
            LeaderboardFacade.Setup(s => s.GetLeaderboardAsync(It.IsAny<GameMode>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(entries);
            return this;
        }

        public MockSetup WithScoreboardMatches(IReadOnlyList<ScoreboardMatchResponseDto> matches)
        {
            LeaderboardFacade.Setup(s => s.GetScoreboardAsync(It.IsAny<GameMode>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(matches);
            return this;
        }

        public void Dispose()
        {
            Client.Dispose();
            _factory.Dispose();
        }
    }

    private static void AssertJsonDoesNotExposeInternalId(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                Assert.IsFalse(property.Name.Equals("id", StringComparison.OrdinalIgnoreCase));
                AssertJsonDoesNotExposeInternalId(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
                AssertJsonDoesNotExposeInternalId(item);
        }
    }
}
