using RPSSL.Core.Entities.Common;

namespace RPSSL.Core.Entities.Games;

public class GameParticipantEntity : BaseAuditableEntity
{
    public int GameId { get; set; }
    public int PlayerId { get; set; }
    public short SeatNumber { get; set; }
    public int TotalScore { get; set; }
    public short RoundsWon { get; set; }
    public short RoundsLost { get; set; }
    public short RoundsDrawn { get; set; }
    public short MatchResult { get; set; }
    public bool IsConnected { get; set; }
    public DateTime? DisconnectedAt { get; set; }
    public DateTime? LeftAt { get; set; }
    public DateTime JoinedAt { get; set; }
}
