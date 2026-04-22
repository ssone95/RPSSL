using RPSSL.Core.Entities.Users;
using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Common;
using RPSSL.Infrastructure.Abstractions.External;
using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Application.Services.Users;

public class UserSyncService(
    ICurrentUser currentUser,
    IUserRepository userRepository,
    IKeycloakAdminClient keycloakAdminClient) : IUserSyncService
{
    private UserEntity? _cached;

    public async Task<UserEntity> SyncCurrentUserAsync(CancellationToken cancellationToken)
    {
        if (_cached is not null)
            return _cached;

        var sub = currentUser.Sub;
        var username = currentUser.Username;
        var email = currentUser.Email;

        var existing = await userRepository.GetByExternalIdAsync(sub, cancellationToken);

        UserEntity user;

        if (existing is not null)
        {
            var drifted = existing.Username != username || existing.Email != email;
            if (drifted)
            {
                existing.Username = username;
                existing.Email = email;
                user = await userRepository.UpsertAsync(existing, cancellationToken);
            }
            else
            {
                user = existing;
            }
        }
        else
        {
            var keycloakUser = await keycloakAdminClient.GetUserAsync(sub, cancellationToken);

            var entity = new UserEntity
            {
                ExternalId = sub,
                Username = keycloakUser?.Username ?? username,
                Email = keycloakUser?.Email ?? email
            };

            user = await userRepository.UpsertAsync(entity, cancellationToken);
        }

        if (user.IsBanned)
            throw new ForbiddenException("user_banned");

        if (user.Inactive)
            throw new ForbiddenException("user_inactive");

        _cached = user;
        return _cached;
    }
}

