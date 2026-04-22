namespace RPSSL.Core.Entities.Leaderboard;

public class LeaderboardEntryDto
{
    public Guid LeaderboardGuid { get; set; }
    public Guid PlayerGuid { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public short GameMode { get; set; }
    public int TotalWins { get; set; }
    public int TotalLosses { get; set; }
    public int TotalDraws { get; set; }
    public int TotalPoints { get; set; }
    public int GamesPlayed { get; set; }
}
