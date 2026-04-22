using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Players;
using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Application.Services.Users;

public class AdminFacadeService(
    ICurrentUserContext currentUser,
    IUserRepository userRepository,
    IPlayerRepository playerRepository) : IAdminFacadeService
{
    public async Task BanUserAsync(Guid userGuid, string? reason, CancellationToken cancellationToken)
    {
        var target = await userRepository.GetByGuidAsync(userGuid, cancellationToken)
            ?? throw new NotFoundException("user_not_found");
        await userRepository.SetBanAsync(target.Id, true, reason, currentUser.UserId, cancellationToken);
    }

    public async Task UnbanUserAsync(Guid userGuid, CancellationToken cancellationToken)
    {
        var target = await userRepository.GetByGuidAsync(userGuid, cancellationToken)
            ?? throw new NotFoundException("user_not_found");
        await userRepository.SetBanAsync(target.Id, false, null, null, cancellationToken);
    }

    public async Task SuspendPlayerAsync(Guid playerGuid, DateTime? suspendedUntil, string? reason, CancellationToken cancellationToken)
    {
        var player = await playerRepository.GetByGuidAsync(playerGuid, cancellationToken)
            ?? throw new NotFoundException("player_not_found");
        await playerRepository.SetSuspensionAsync(player.Id, true, suspendedUntil, reason, currentUser.UserId, cancellationToken);
    }

    public async Task UnsuspendPlayerAsync(Guid playerGuid, CancellationToken cancellationToken)
    {
        var player = await playerRepository.GetByGuidAsync(playerGuid, cancellationToken)
            ?? throw new NotFoundException("player_not_found");
        await playerRepository.SetSuspensionAsync(player.Id, false, null, null, null, cancellationToken);
    }
}
