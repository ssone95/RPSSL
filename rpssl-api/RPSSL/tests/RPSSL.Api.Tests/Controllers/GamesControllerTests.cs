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
using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Api.Tests.Controllers;

[TestClass]
public class GamesControllerTests
{
    [TestMethod]
    public async Task PostPve_PlayerAlreadyHasActiveGame_Returns409WithActiveGame()
    {
        var activeGameGuid = Guid.NewGuid();
        var setup = new MockSetup()
            .WithStartPveThrows(new ActiveGameConflictException(new ActiveGameDto(activeGameGuid, GameMode.Pvp, "Pending", 5, null)));

        var response = await setup.Client.PostAsync("/v2/games/pve", null, TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.CancellationToken));
        Assert.AreEqual("active_game_exists", body.RootElement.GetProperty("error").GetString());
        Assert.AreEqual(activeGameGuid, body.RootElement.GetProperty("activeGame").GetProperty("gameGuid").GetGuid());
        setup.Dispose();
    }

    [TestMethod]
    public async Task Join_PlayerAlreadyHasActiveGame_Returns409WithActiveGame()
    {
        var activeGameGuid = Guid.NewGuid();
        var setup = new MockSetup()
            .WithJoinThrows(new ActiveGameConflictException(new ActiveGameDto(activeGameGuid, GameMode.Pve, "Active", 5, DateTime.UtcNow)));

        var response = await setup.Client.PostAsync($"/v2/games/join/{Guid.NewGuid()}", null, TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.CancellationToken));
        Assert.AreEqual("active_game_exists", body.RootElement.GetProperty("error").GetString());
        Assert.AreEqual(activeGameGuid, body.RootElement.GetProperty("activeGame").GetProperty("gameGuid").GetGuid());
        setup.Dispose();
    }

    [TestMethod]
    public async Task PostPve_PlayerSuspended_Returns403WithSuspendedUntil()
    {
        var suspendedUntil = DateTime.UtcNow.AddMinutes(10);
        var setup = new MockSetup()
            .WithStartPveThrows(new PlayerSuspendedException(suspendedUntil));

        var response = await setup.Client.PostAsync("/v2/games/pve", null, TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.CancellationToken));
        Assert.AreEqual("player_suspended", body.RootElement.GetProperty("error").GetString());
        Assert.AreEqual("player_suspended", body.RootElement.GetProperty("message").GetString());
        Assert.AreEqual(suspendedUntil, body.RootElement.GetProperty("suspendedUntil").GetDateTime());
        setup.Dispose();
    }

    [TestMethod]
    public async Task Join_PlayerSuspended_Returns403WithSuspendedUntil()
    {
        var suspendedUntil = DateTime.UtcNow.AddMinutes(10);
        var setup = new MockSetup()
            .WithJoinThrows(new PlayerSuspendedException(suspendedUntil));

        var response = await setup.Client.PostAsync($"/v2/games/join/{Guid.NewGuid()}", null, TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.CancellationToken));
        Assert.AreEqual("player_suspended", body.RootElement.GetProperty("error").GetString());
        Assert.AreEqual("player_suspended", body.RootElement.GetProperty("message").GetString());
        Assert.AreEqual(suspendedUntil, body.RootElement.GetProperty("suspendedUntil").GetDateTime());
        setup.Dispose();
    }

    [TestMethod]
    public async Task PostPve_Success_Returns200WithGameDto()
    {
        var setup = new MockSetup()
            .WithStartPveReturns(new GameDto(Guid.NewGuid(), GameMode.Pve, "Active", 5, null, null, null));

        var response = await setup.Client.PostAsync("/v2/games/pve", null, TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        setup.Dispose();
    }

    [TestMethod]
    public async Task SubmitMove_DuplicateMove_Returns409()
    {
        var gameGuid = Guid.NewGuid();
        var setup = new MockSetup()
            .WithSubmitMoveThrows(new ConflictException("move_already_submitted", "Move already submitted."));

        var response = await setup.Client.PostAsJsonAsync($"/v2/games/{gameGuid}/rounds/1/move",
            new { move = "Rock" }, TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        setup.Dispose();
    }

    public TestContext TestContext { get; set; } = null!;

    private class MockSetup : IDisposable
    {
        public Mock<IGameFacadeService> GameFacade { get; } = new();
        private readonly WebApplicationFactory<Program> _factory;
        public HttpClient Client { get; }

        public MockSetup()
        {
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
                        services.AddAuthentication("Test")
                            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
                        services.AddAuthorization(opts =>
                        {
                            opts.AddPolicy("RequireRpsslUser", p => p.RequireAuthenticatedUser());
                            opts.AddPolicy("RequireRpsslAdmin", p => p.RequireAuthenticatedUser());
                        });
                        services.Replace(ServiceDescriptor.Singleton(typeof(IGameFacadeService), GameFacade.Object));
                        var ctx = new TestCurrentUserContext();
                        services.AddSingleton<ICurrentUserContext>(ctx);
                        services.AddSingleton<ICurrentUserContextSetter>(ctx);
                    });
                });
            Client = _factory.CreateClient();
        }

        public MockSetup WithStartPveReturns(GameDto dto)
        {
            GameFacade.Setup(s => s.StartPveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(dto);
            return this;
        }

        public MockSetup WithStartPveThrows(Exception ex)
        {
            GameFacade.Setup(s => s.StartPveAsync(It.IsAny<CancellationToken>())).ThrowsAsync(ex);
            return this;
        }

        public MockSetup WithSubmitMoveThrows(Exception ex)
        {
            GameFacade.Setup(s => s.SubmitMoveAsync(It.IsAny<Guid>(), It.IsAny<short>(), It.IsAny<Move>(), It.IsAny<CancellationToken>())).ThrowsAsync(ex);
            return this;
        }

        public MockSetup WithJoinThrows(Exception ex)
        {
            GameFacade.Setup(s => s.JoinAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ThrowsAsync(ex);
            return this;
        }

        public void Dispose()
        {
            Client.Dispose();
            _factory.Dispose();
        }
    }
}
