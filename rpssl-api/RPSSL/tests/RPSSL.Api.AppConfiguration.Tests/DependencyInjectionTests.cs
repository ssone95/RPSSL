using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RPSSL.Core.Game.Rules;
using RPSSL.Infrastructure.Abstractions.External;
using RPSSL.Infrastructure.Abstractions.Game;

namespace RPSSL.Api.AppConfiguration.Tests;

[TestClass]
public class DependencyInjectionTests
{
    private static ServiceProvider BuildProvider()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DistributedRandom:BaseUrl"] = "https://codechallenge.boohma.com",
                ["DbConfiguration:ConnectionString"] = "Server=localhost;Database=rpssl_test;User Id=sa;Password=yourStrong(!)Password;",
                ["Keycloak:Authority"] = "http://localhost:8080/realms/rpsls",
                ["Keycloak:Audience"] = "rpsls-api",
                ["Keycloak:RequireHttpsMetadata"] = "false",
                ["Keycloak:ClockSkewSeconds"] = "30"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.ConfigureApiServices(config);

        return services.BuildServiceProvider();
    }

    [TestMethod]
    public void ConfigureApiServices_ShouldResolveMoveProcessingEngine()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var engine = scope.ServiceProvider.GetService<MoveProcessingEngine>();
        Assert.IsNotNull(engine);
    }

    [TestMethod]
    public void ConfigureApiServices_ShouldResolveRoundScoringEngine()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var engine = scope.ServiceProvider.GetService<RoundScoringEngine>();
        Assert.IsNotNull(engine);
    }

    [TestMethod]
    public void ConfigureApiServices_ShouldResolveIGameProvider()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var gameProvider = scope.ServiceProvider.GetService<IGameProvider>();
        Assert.IsNotNull(gameProvider);
    }

    [TestMethod]
    public void ConfigureApiServices_ShouldResolveIRandomChoiceProvider()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var choiceProvider = scope.ServiceProvider.GetService<IRandomChoiceProvider>();
        Assert.IsNotNull(choiceProvider);
    }

    [TestMethod]
    public void ConfigureApiServices_ShouldResolveIRandomProvider()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var randomProvider = scope.ServiceProvider.GetService<IRandomProvider>();
        Assert.IsNotNull(randomProvider);
    }
}

