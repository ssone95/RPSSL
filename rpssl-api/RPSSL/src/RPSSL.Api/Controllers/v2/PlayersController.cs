using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RPSSL.Api.AppConfiguration.Authorization;
using RPSSL.Infrastructure.Abstractions.Users;
using RPSSL.Infrastructure.Models.Users.Requests;

namespace RPSSL.Api.Controllers.v2;

[ApiController]
[ApiVersion(2.0)]
[Route("v{version:apiVersion}/[controller]")]
[Authorize(Policy = RpsslPolicies.RequireUser)]
public class PlayersController(IUserFacadeService userFacade) : ControllerBase
{
    [HttpGet("me/profile")]
    public async Task<IActionResult> EnsureProfile(CancellationToken cancellationToken)
        => Ok(await userFacade.EnsureProfileAsync(cancellationToken));

    [HttpPatch("me/profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateDisplayNameRequest request, CancellationToken cancellationToken)
        => Ok(await userFacade.UpdateDisplayNameAsync(request.DisplayName, cancellationToken));

    [HttpPost("me/deactivate")]
    public async Task<IActionResult> DeactivatePlayer(CancellationToken cancellationToken)
    {
        await userFacade.DeactivateCurrentPlayerAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("me/reactivate")]
    public async Task<IActionResult> ReactivatePlayer(CancellationToken cancellationToken)
    {
        await userFacade.ReactivateCurrentPlayerAsync(cancellationToken);
        return NoContent();
    }
}
