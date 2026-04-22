using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RPSSL.Api.AppConfiguration.Authorization;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Models.Game.Requests;

namespace RPSSL.Api.Controllers.v2;

[ApiController]
[ApiVersion(2.0)]
[Route("v{version:apiVersion}/[controller]")]
[Authorize(Policy = RpsslPolicies.RequireUser)]
public class LeaderboardController(ILeaderboardFacadeService leaderboardFacadeService) : ControllerBase
{
    [HttpGet("{mode}/{top:int?}")]
    public async Task<IActionResult> GetLeaderboard(GameMode mode, int top = 10, CancellationToken cancellationToken = default)
    {
        if (!IsValidModeRoute())
            return BadRequest();

        top = Math.Clamp(top, 1, 100);
        var dtos = await leaderboardFacadeService.GetLeaderboardAsync(mode, top, cancellationToken);
        return Ok(dtos);
    }

    [HttpGet("{mode}/scoreboard")]
    public async Task<IActionResult> GetScoreboard(GameMode mode, CancellationToken cancellationToken = default)
    {
        if (!IsValidModeRoute())
            return BadRequest();

        var dtos = await leaderboardFacadeService.GetScoreboardAsync(mode, cancellationToken);
        return Ok(dtos);
    }

    [HttpPost("reset")]
    [Authorize(Policy = RpsslPolicies.RequireAdmin)]
    public async Task<IActionResult> ResetLeaderboard([FromBody] ResetLeaderboardRequest request, CancellationToken cancellationToken)
    {
        await leaderboardFacadeService.ResetModeAsync(request.GameMode, request.Reason, cancellationToken);
        return NoContent();
    }

    private bool IsValidModeRoute()
    {
        var mode = RouteData.Values["mode"]?.ToString();
        return !string.IsNullOrWhiteSpace(mode)
               && Enum.GetNames<GameMode>().Any(name => string.Equals(name, mode, StringComparison.OrdinalIgnoreCase));
    }
}
