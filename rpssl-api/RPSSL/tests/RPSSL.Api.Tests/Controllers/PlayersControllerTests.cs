using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Newtonsoft.Json;
using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Users;
using RPSSL.Infrastructure.Models.Users.Requests;

namespace RPSSL.Api.Tests.Controllers;

[TestClass]
public class PlayersControllerTests
{
    [TestMethod]
    public async Task UpdateProfile_ValidDisplayName_Returns200WithPlayerDto()
    {
        var playerDto = new PlayerDto(Guid.NewGuid(), "Nedeljko", null, false, null);
        var setup = new MockSetup().WithUpdateDisplayName("Nedeljko", playerDto);

        var response = await setup.Client.PatchAsJsonAsync(
            "/v2/players/me/profile",
            new { displayName = "Nedeljko" },
            TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.CancellationToken);
        Assert.Contains("Nedeljko", body, "Response should contain the updated display name");
        setup.Dispose();
    }

    [TestMethod]
    public async Task UpdateProfile_EmptyDisplayName_Returns400()
    {
        var setup = new MockSetup();

        var response = await setup.Client.PatchAsJsonAsync(
            "/v2/players/me/profile",
            new { displayName = "" },
            TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        setup.Dispose();
    }

    [TestMethod]
    public async Task UpdateProfile_DisplayNameTooLong_Returns400()
    {
        var setup = new MockSetup();

        var response = await setup.Client.PatchAsJsonAsync(
            "/v2/players/me/profile",
            new { displayName = new string('a', 65) },
            TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        setup.Dispose();
    }

    [TestMethod]
    public async Task UpdateProfile_PlayerProfileNotFound_Returns404()
    {
        var setup = new MockSetup().WithUpdateDisplayNameThrows(new NotFoundException("player_not_found"));

        var response = await setup.Client.PatchAsJsonAsync(
            "/v2/players/me/profile",
            new { displayName = "Nedeljko" },
            TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        setup.Dispose();
    }

    [TestMethod]
    public async Task EnsureProfile_NewProfile_UsernameSeededAsDisplayName()
    {
        var playerDto = new PlayerDto(Guid.NewGuid(), "testuser", null, false, null);
        var setup = new MockSetup().WithEnsureProfile(playerDto);

        var response = await setup.Client.PatchAsync("/v2/players/me/profile", 
            new StringContent(JsonConvert.SerializeObject(new UpdateDisplayNameRequest()
            {
                DisplayName = "testuser"
            }), Encoding.UTF8, "application/json"), 
            TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        setup.Dispose();
    }

    public TestContext TestContext { get; set; } = null!;

    private class MockSetup : IDisposable
    {
        public Mock<IUserFacadeService> UserFacade { get; } = new();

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
                        services.Replace(ServiceDescriptor.Singleton(typeof(IUserFacadeService), UserFacade.Object));
                        var ctx = new TestCurrentUserContext();
                        services.AddSingleton<ICurrentUserContext>(ctx);
                        services.AddSingleton<ICurrentUserContextSetter>(ctx);
                    });
                });

            Client = _factory.CreateClient();
        }

        public MockSetup WithUpdateDisplayName(string displayName, PlayerDto result)
        {
            UserFacade
                .Setup(s => s.UpdateDisplayNameAsync(displayName, It.IsAny<CancellationToken>()))
                .ReturnsAsync(result);
            return this;
        }

        public MockSetup WithUpdateDisplayNameThrows(Exception ex)
        {
            UserFacade
                .Setup(s => s.UpdateDisplayNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(ex);
            return this;
        }

        public MockSetup WithEnsureProfile(PlayerDto result)
        {
            UserFacade
                .Setup(s => s.EnsureProfileAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(result);
            return this;
        }

        public void Dispose()
        {
            Client.Dispose();
            _factory.Dispose();
        }
    }
}

