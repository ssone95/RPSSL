using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Models.Configuration;

namespace RPSSL.Api.HostedServices;

public class GameTimerSweeperService(
    IServiceScopeFactory scopeFactory,
    IOptions<GameOptions> gameOptions,
    ILogger<GameTimerSweeperService> logger) : BackgroundService
{
    private GameOptions Options => gameOptions.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(Options.TimerSweeperIntervalMs));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunTickAsync(stoppingToken);
        }
    }

    internal async Task RunTickAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();

        var roundRepo = scope.ServiceProvider.GetRequiredService<IRoundRepository>();
        var gameRepo = scope.ServiceProvider.GetRequiredService<IGameRepository>();
        var orchestrator = scope.ServiceProvider.GetRequiredService<IGameOrchestrator>();
        var clock = scope.ServiceProvider.GetRequiredService<IGameClock>();

        var nowUtc = clock.UtcNow;

        await RunRoundPassAsync(roundRepo, orchestrator, nowUtc, stoppingToken);
        await RunLobbyPassAsync(gameRepo, orchestrator, nowUtc, stoppingToken);
    }

    private async Task RunRoundPassAsync(
        IRoundRepository roundRepo,
        IGameOrchestrator orchestrator,
        DateTime nowUtc,
        CancellationToken stoppingToken)
    {
        var expiredRounds = await roundRepo.GetExpiredActiveRoundsAsync(nowUtc, stoppingToken);

        await Parallel.ForEachAsync(
            expiredRounds,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Options.TimerSweeperParallelism,
                CancellationToken = stoppingToken
            },
            async (round, ct) =>
            {
                try
                {
                    logger.LogInformation("Starting round {RoundId} for game {GameId}", round.Id, round.GameId);
                    await orchestrator.ResolveExpiredRoundAsync(round.Id, ct);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to resolve expired round {RoundId}", round.Id);
                }
            });
    }

    private async Task RunLobbyPassAsync(
        IGameRepository gameRepo,
        IGameOrchestrator orchestrator,
        DateTime nowUtc,
        CancellationToken stoppingToken)
    {
        var expiredLobbies = await gameRepo.GetExpiredLobbiesAsync(nowUtc, stoppingToken);

        await Parallel.ForEachAsync(
            expiredLobbies,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Options.TimerSweeperParallelism,
                CancellationToken = stoppingToken
            },
            async (game, ct) =>
            {
                try
                {
                    logger.LogInformation("Expiring lobby for game {GameId}", game.Id);
                    await orchestrator.ExpireLobbyAsync(game.Id, ct);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to expire lobby for game {GameId}", game.Id);
                }
            });
    }
}


