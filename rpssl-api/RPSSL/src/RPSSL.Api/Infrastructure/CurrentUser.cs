using System.Security.Claims;
using RPSSL.Infrastructure.Abstractions.Common;

namespace RPSSL.Api.Infrastructure;

public class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal User => httpContextAccessor.HttpContext?.User
        ?? throw new InvalidOperationException("No active HTTP context.");

    public Guid Sub => Guid.Parse(User.FindFirstValue("sub")
        ?? throw new InvalidOperationException("sub claim missing from token."));

    public string Username => User.FindFirstValue("preferred_username")
        ?? throw new InvalidOperationException("preferred_username claim missing from token.");

    // Use raw "email" claim name — MapInboundClaims = false means ClaimTypes.Email URN is never set.
    public string? Email => User.FindFirstValue("email");
}

