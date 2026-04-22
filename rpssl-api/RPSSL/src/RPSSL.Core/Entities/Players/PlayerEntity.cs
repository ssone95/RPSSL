using RPSSL.Core.Entities.Common;

namespace RPSSL.Core.Entities.Players;

public class PlayerEntity : BaseAuditableEntity
{
    public int UserId { get; set; }
    public string? DisplayName { get; set; }
    public bool IsSuspended { get; set; }
    public DateTime? SuspendedUntil { get; set; }
    public string? SuspensionReason { get; set; }
    public int? SuspendedByUserId { get; set; }
}
