using RPSSL.Core.Entities.Common;

namespace RPSSL.Core.Entities.Users;

public class UserEntity : BaseAuditableEntity
{
    public Guid? ExternalId { get; set; }
    public required string Username { get; set; }
    public string? Email { get; set; }
    public bool IsBanned { get; set; }
    public string? BanReason { get; set; }
    public DateTime? BannedAt { get; set; }
    public int? BannedByUserId { get; set; }
}
