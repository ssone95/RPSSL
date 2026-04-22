namespace RPSSL.Core.Entities.Common;

public class BaseAuditableEntity
{
    public int Id { get; set; }
    public Guid Guid { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool Inactive { get; set; }
}