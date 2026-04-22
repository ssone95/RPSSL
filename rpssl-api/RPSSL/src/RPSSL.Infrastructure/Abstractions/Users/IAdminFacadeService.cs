namespace RPSSL.Infrastructure.Abstractions.Users;

public interface IAdminFacadeService
{
    Task BanUserAsync(Guid userGuid, string? reason, CancellationToken cancellationToken);
    Task UnbanUserAsync(Guid userGuid, CancellationToken cancellationToken);
    Task SuspendPlayerAsync(Guid playerGuid, DateTime? suspendedUntil, string? reason, CancellationToken cancellationToken);
    Task UnsuspendPlayerAsync(Guid playerGuid, CancellationToken cancellationToken);
}

