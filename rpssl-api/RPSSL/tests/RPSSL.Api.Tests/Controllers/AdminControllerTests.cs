using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using RPSSL.Core.Entities.Users;
using RPSSL.Core.Enums;

using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Users;


namespace RPSSL.Api.Tests.Controllers;

[TestClass]
public class AdminControllerTests
{
    [TestMethod]
    public async Task ResetLeaderboard_NonAdmin_Returns403()
    {
        var setup = new MockSetup(isAdmin: false);

        var response = await setup.Client.PostAsJsonAsync("/v2/leaderboard/reset",
            new { gameMode = "Pve", reason = "test" }, TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        setup.Dispose();
    }

    [TestMethod]
    public async Task BanUser_NonAdmin_Returns403()
    {
        var setup = new MockSetup(isAdmin: false);

        var response = await setup.Client.PostAsJsonAsync($"/v2/admin/users/{Guid.NewGuid()}/ban",
            new { reason = "spam" }, TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
        setup.Dispose();
    }

    [TestMethod]
    public async Task BanUser_Admin_Returns204()
    {
        var targetGuid = Guid.NewGuid();
        var setup = new MockSetup(isAdmin: true);

        var response = await setup.Client.PostAsJsonAsync($"/v2/admin/users/{targetGuid}/ban",
            new { reason = "violations" }, TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        setup.Dispose();
    }

    public TestContext TestContext { get; set; } = null!;

    private class MockSetup : IDisposable
    {
        public Mock<ILeaderboardAdminService> AdminService { get; } = new();
        private readonly Mock<IAdminFacadeService> _adminFacade = new();
        
        private readonly WebApplicationFactory<Program> _factory;

        public HttpClient Client { get; }

        public MockSetup(bool isAdmin)
        {
            AdminService.Setup(s => s.ResetModeAsync(It.IsAny<GameMode>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            _adminFacade.Setup(s => s.BanUserAsync(It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            _adminFacade.Setup(s => s.UnbanUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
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
                        services.AddAuthentication("Test")
                            .AddScheme<AuthenticationSchemeOptions, RoleAwareTestAuthHandler>("Test", opts => opts.ClaimsIssuer = isAdmin ? "admin" : "user");
                        services.AddAuthorization(opts =>
                        {
                            opts.AddPolicy("RequireRpsslUser", p => p.RequireAuthenticatedUser().RequireRole("rpsls-user"));
                            opts.AddPolicy("RequireRpsslAdmin", p => p.RequireAuthenticatedUser().RequireRole("rpsls-admin"));
                        });
                        services.Replace(ServiceDescriptor.Singleton(typeof(ILeaderboardAdminService), AdminService.Object));
                        services.Replace(ServiceDescriptor.Singleton(typeof(IAdminFacadeService), _adminFacade.Object));
                        var ctx = new TestCurrentUserContext();
                        services.AddSingleton<ICurrentUserContext>(ctx);
                        services.AddSingleton<ICurrentUserContextSetter>(ctx);
                        
                    });
                });

            Client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        }

        public void Dispose()
        {
            Client.Dispose();
            _factory.Dispose();
        }
    }

    private class RoleAwareTestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var isAdmin = Options.ClaimsIssuer == "admin";
            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, "testuser"),
                new("preferred_username", "testuser"),
                new("sub", Guid.NewGuid().ToString()),
                new(ClaimTypes.Role, "rpsls-user")
            };
            if (isAdmin)
                claims.Add(new Claim(ClaimTypes.Role, "rpsls-admin"));

            var identity = new ClaimsIdentity(claims, "Test");
            var principal = new ClaimsPrincipal(identity);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "Test")));
        }
    }
}

