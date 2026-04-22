using RPSSL.Core.Entities.Common;

namespace RPSSL.Core.Entities.Games;

public class RoundEntity : BaseAuditableEntity
{
    public int GameId { get; set; }
    public short RoundNumber { get; set; }
    public short State { get; set; }
    public bool IsDraw { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime DeadlineAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime PlayedAt { get; set; }
}
