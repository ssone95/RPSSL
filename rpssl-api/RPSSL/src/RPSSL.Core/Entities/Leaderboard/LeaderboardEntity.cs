using RPSSL.Core.Entities.Common;

namespace RPSSL.Core.Entities.Leaderboard;

public class LeaderboardEntity : BaseAuditableEntity
{
    public int PlayerId { get; set; }
    public short GameMode { get; set; }
    public int TotalWins { get; set; }
    public int TotalLosses { get; set; }
    public int TotalDraws { get; set; }
    public int TotalPoints { get; set; }
    public int GamesPlayed { get; set; }
    public bool IsActive { get; set; }
}
