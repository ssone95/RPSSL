using RPSSL.Core.Entities.Common;

namespace RPSSL.Core.Entities.Players;

public class PlayerStatsEntity : BaseAuditableEntity
{
    public int PlayerId { get; set; }
    public short GameMode { get; set; }
    public int TotalWins { get; set; }
    public int TotalLosses { get; set; }
    public int TotalDraws { get; set; }
    public int GamesPlayed { get; set; }
}
