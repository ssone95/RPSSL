using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Models.Game.Choices.DTOs;
using RPSSL.Infrastructure.Models.Game.Gameplay.Requests;

namespace RPSSL.Api.Controllers.v1;

[ApiController]
[ApiVersion(1.0)]
[Route("v{version:apiVersion}/[controller]")]
public class GameController(IGameProvider gameProvider) : Controller
{
    [HttpGet("choices")]
    [ProducesResponseType(typeof(IEnumerable<ChoiceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(IEnumerable<ChoiceDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(IEnumerable<ChoiceDto>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetChoices(CancellationToken cancellationToken = default)
    {
        var choicesResult = await gameProvider.GetChoicesAsync(cancellationToken);
        
        return choicesResult.IsSuccess
            ? Ok(choicesResult.Data)
            : StatusCode((int)choicesResult.StatusCode, choicesResult.Data);
    }
    
    [HttpGet("choice")]
    public async Task<IActionResult> GetRandomChoice(CancellationToken cancellationToken = default)
    {
        var choiceResult = await gameProvider.GetChoiceAsync(cancellationToken);
        
        return choiceResult.IsSuccess
            ? Ok(choiceResult.Data)
            : StatusCode((int)choiceResult.StatusCode, choiceResult.Data);
    }

    [HttpPost("play")]
    public async Task<IActionResult> PlayRound(PlayRoundRequestSimple request,
        CancellationToken cancellationToken = default)
    {
        var playResponse = await gameProvider.PlayRoundSimpleAsync(request, cancellationToken);
        
        return playResponse.IsSuccess 
            ? Ok(playResponse.Result) 
            : StatusCode((int)playResponse.StatusCode, playResponse.Result);
    }
}