using RPSSL.Core.Entities.Common;

namespace RPSSL.Core.Entities.Leaderboard;

public class LeaderboardResetEntity : BaseAuditableEntity
{
    public short GameMode { get; set; }
    public int ResetByUserId { get; set; }
    public string? Reason { get; set; }
    public DateTime ResetAt { get; set; }
}
