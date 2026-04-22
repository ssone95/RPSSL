namespace RPSSL.Core.DTOs.Leaderboard;

public class LeaderboardEntryDto
{
    public Guid LeaderboardGuid { get; set; }
    public Guid PlayerGuid { get; set; }
    public required string Username { get; set; }
    public string? DisplayName { get; set; }
    public short GameMode { get; set; }
    public int TotalWins { get; set; }
    public int TotalLosses { get; set; }
    public int TotalDraws { get; set; }
    public int TotalPoints { get; set; }
    public int GamesPlayed { get; set; }
}
