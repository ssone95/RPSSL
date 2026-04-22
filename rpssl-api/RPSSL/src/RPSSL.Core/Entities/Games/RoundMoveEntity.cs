using RPSSL.Core.Entities.Common;

namespace RPSSL.Core.Entities.Games;

public class RoundMoveEntity : BaseAuditableEntity
{
    public int RoundId { get; set; }
    public int PlayerId { get; set; }
    public short? Move { get; set; }
    public short PointsEarned { get; set; }
    public short RoundResult { get; set; }
    public DateTime? SubmittedAt { get; set; }
}
