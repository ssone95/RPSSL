namespace RPSSL.Infrastructure.Models.Configuration;

public class GameOptions
{
    public const string SectionName = "Game";

    public int LobbyTimeoutSeconds { get; set; } = 120;
    public int RoundTimeoutSeconds { get; set; } = 10;
    public int DefaultTotalRounds { get; set; } = 5;
    public int TimerSweeperIntervalMs { get; set; } = 1000;
    public int TimerSweeperParallelism { get; set; } = 8;
}

