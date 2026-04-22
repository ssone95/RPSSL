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
public class GamesController(IGameFacadeService gameFacade) : ControllerBase
{
    [HttpPost("pve")]
    public async Task<IActionResult> StartPve(CancellationToken cancellationToken)
        => Ok(await gameFacade.StartPveAsync(cancellationToken));

    [HttpPost("pvp")]
    public async Task<IActionResult> StartPvp(CancellationToken cancellationToken)
        => Ok(await gameFacade.StartPvpAsync(cancellationToken));

    [HttpPost("multiplayer")]
    public async Task<IActionResult> StartMultiplayer([FromBody] CreateMultiplayerRequest request, CancellationToken cancellationToken)
        => Ok(await gameFacade.StartMultiplayerAsync(request.ExpectedPlayers, cancellationToken));

    [HttpPost("join/{joinToken:guid}")]
    public async Task<IActionResult> JoinGame(Guid joinToken, CancellationToken cancellationToken)
    {
        var result = await gameFacade.JoinAsync(joinToken, cancellationToken);
        return Ok((object?)result.Game ?? result.Lobby);
    }

    [HttpPost("{gameGuid:guid}/leave")]
    public async Task<IActionResult> LeaveGame(Guid gameGuid, CancellationToken cancellationToken)
    {
        await gameFacade.LeaveAsync(gameGuid, cancellationToken);
        return NoContent();
    }

    [HttpPost("{gameGuid:guid}/rounds/{roundNumber}/move")]
    public async Task<IActionResult> SubmitMove(Guid gameGuid, short roundNumber, [FromBody] SubmitMoveRequest request, CancellationToken cancellationToken)
    {
        await gameFacade.SubmitMoveAsync(gameGuid, roundNumber, request.Move, cancellationToken);
        return NoContent();
    }

    [HttpGet("{gameGuid:guid}/state")]
    public async Task<IActionResult> GetGameState(Guid gameGuid, CancellationToken cancellationToken)
        => Ok(await gameFacade.GetStateAsync(gameGuid, cancellationToken));
}
