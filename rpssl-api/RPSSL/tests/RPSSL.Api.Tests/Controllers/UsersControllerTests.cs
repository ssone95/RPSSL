using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Users;


namespace RPSSL.Api.Tests.Controllers;

[TestClass]
public class UsersControllerTests
{
    [TestMethod]
    public async Task GetMe_NoActiveGame_ReturnsActiveGameNull()
    {
        var setup = new MockSetup().WithMeDto(
            new MeDto(new UserDto(Guid.NewGuid(), "testuser", null, false), null, null));

        var response = await setup.Client.GetAsync("/v2/users/me", TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.CancellationToken);
        Assert.IsTrue(body.Contains("\"activeGame\":null") || body.Contains("\"ActiveGame\":null"), "activeGame should be null");
        setup.Dispose();
    }

    [TestMethod]
    public async Task GetMe_HasActiveGame_ReturnsActiveGamePopulated()
    {
        var gameGuid = Guid.NewGuid();
        var activeGame = new ActiveGameDto(gameGuid, Core.Enums.GameMode.Pve, "Active", 5, null);
        var setup = new MockSetup().WithMeDto(
            new MeDto(new UserDto(Guid.NewGuid(), "testuser", null, false), null, activeGame));

        var response = await setup.Client.GetAsync("/v2/users/me", TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.CancellationToken);
        Assert.Contains(gameGuid.ToString(), body, "Response should contain the game guid");
        setup.Dispose();
    }

    [TestMethod]
    public async Task GetMe_BannedUser_Returns403()
    {
        var setup = new MockSetup().WithGetMeThrows(new ForbiddenException("user_banned"));

        var response = await setup.Client.GetAsync("/v2/users/me", TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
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

        public MockSetup WithMeDto(MeDto dto)
        {
            UserFacade.Setup(s => s.GetMeAsync(It.IsAny<CancellationToken>())).ReturnsAsync(dto);
            return this;
        }

        public MockSetup WithGetMeThrows(Exception ex)
        {
            UserFacade.Setup(s => s.GetMeAsync(It.IsAny<CancellationToken>())).ThrowsAsync(ex);
            return this;
        }

        public void Dispose()
        {
            Client.Dispose();
            _factory.Dispose();
        }
    }
}
