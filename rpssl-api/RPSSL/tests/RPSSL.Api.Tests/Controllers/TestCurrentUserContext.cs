using RPSSL.Core.Entities.Users;
using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Api.Tests.Controllers;

/// <summary>
/// Pre-authenticated stub for ICurrentUserContext and ICurrentUserContextSetter used in integration tests.
/// Returned IsAuthenticated = true so UserSyncMiddleware skips IUserSyncService call.
/// </summary>
public class TestCurrentUserContext : ICurrentUserContext, ICurrentUserContextSetter
{
    public bool IsAuthenticated => true;
    public int UserId => 1;
    public Guid UserGuid { get; } = Guid.NewGuid();
    public string Username => "testuser";
    public string Email => "testuser@email.com";

    public void Set(UserEntity user) { /* no-op in tests */ }
}

