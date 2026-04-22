using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RPSSL.Api.AppConfiguration.Authorization;
using RPSSL.Infrastructure.Abstractions.Users;
using RPSSL.Infrastructure.Models.Game.Requests;

namespace RPSSL.Api.Controllers.v2;

[ApiController]
[ApiVersion(2.0)]
[Route("v{version:apiVersion}/admin")]
[Authorize(Policy = RpsslPolicies.RequireAdmin)]
public class AdminController(IAdminFacadeService adminFacade) : ControllerBase
{
    [HttpPost("users/{userGuid:guid}/ban")]
    public async Task<IActionResult> BanUser(Guid userGuid, [FromBody] BanRequest request, CancellationToken cancellationToken)
    {
        await adminFacade.BanUserAsync(userGuid, request.Reason, cancellationToken);
        return NoContent();
    }

    [HttpPost("users/{userGuid:guid}/unban")]
    public async Task<IActionResult> UnbanUser(Guid userGuid, CancellationToken cancellationToken)
    {
        await adminFacade.UnbanUserAsync(userGuid, cancellationToken);
        return NoContent();
    }

    [HttpPost("players/{playerGuid:guid}/suspend")]
    public async Task<IActionResult> SuspendPlayer(Guid playerGuid, [FromBody] SuspendRequest request, CancellationToken cancellationToken)
    {
        await adminFacade.SuspendPlayerAsync(playerGuid, request.SuspendedUntil, request.Reason, cancellationToken);
        return NoContent();
    }

    [HttpPost("players/{playerGuid:guid}/unsuspend")]
    public async Task<IActionResult> UnsuspendPlayer(Guid playerGuid, CancellationToken cancellationToken)
    {
        await adminFacade.UnsuspendPlayerAsync(playerGuid, cancellationToken);
        return NoContent();
    }
}
