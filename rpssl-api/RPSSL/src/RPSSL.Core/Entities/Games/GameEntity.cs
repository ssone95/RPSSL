using RPSSL.Core.Entities.Common;

namespace RPSSL.Core.Entities.Games;

public class GameEntity : BaseAuditableEntity
{
    public short GameMode { get; set; }
    public short TotalRounds { get; set; }
    public short Status { get; set; }
    public bool IsDraw { get; set; }
    public int? InitiatorPlayerId { get; set; }
    public short ExpectedPlayers { get; set; }
    public Guid? JoinToken { get; set; }
    public DateTime? LobbyDeadline { get; set; }
    public short? AbortReason { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
