using RPSSL.Core.Entities.Users;
using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Application.Services.Users;

public class CurrentUserContext : ICurrentUserContext, ICurrentUserContextSetter
{
    private UserEntity? _user;

    public bool IsAuthenticated => _user is not null;

    public int UserId => _user?.Id ?? throw new InvalidOperationException("Current user has not been set. Ensure UserSyncMiddleware runs before accessing this context.");

    public Guid UserGuid => _user?.Guid ?? throw new InvalidOperationException("Current user has not been set.");

    public string Username => _user?.Username ?? throw new InvalidOperationException("Current user has not been set.");

    public string Email => _user?.Email ?? throw new InvalidOperationException("Current user has not been set.");
    
    public void Set(UserEntity user) => _user = user;
}
