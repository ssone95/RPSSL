using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RPSSL.Api.AppConfiguration.Authorization;
using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Api.Controllers.v2;

[ApiController]
[ApiVersion(2.0)]
[Route("v{version:apiVersion}/[controller]")]
[Authorize(Policy = RpsslPolicies.RequireUser)]
public class UsersController(IUserFacadeService userFacade) : ControllerBase
{
    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
        => Ok(await userFacade.GetMeAsync(cancellationToken));

    [HttpPost("me/deactivate")]
    public async Task<IActionResult> DeactivateUser(CancellationToken cancellationToken)
    {
        await userFacade.DeactivateCurrentUserAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("me/reactivate")]
    public async Task<IActionResult> ReactivateUser(CancellationToken cancellationToken)
    {
        await userFacade.ReactivateCurrentUserAsync(cancellationToken);
        return NoContent();
    }
}
