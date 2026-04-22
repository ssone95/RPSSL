using System.Net;
using RPSSL.Infrastructure.Models.Game.Gameplay.DTOs;

namespace RPSSL.Infrastructure.Models.Game.Gameplay.Responses;

public class PlayRoundResponseSimple : PlayRoundResponseBase<PlaySimplePveRoundResultDto>
{
    protected PlayRoundResponseSimple(
        PlaySimplePveRoundResultDto? result, 
        HttpStatusCode statusCode, 
        string? errorMessage = null) 
        : base(result, statusCode, errorMessage)
    {
    }

    public new static PlayRoundResponseSimple Success(PlaySimplePveRoundResultDto? result)
    {
        return new PlayRoundResponseSimple(result, HttpStatusCode.OK);
    }
    
    public new static PlayRoundResponseSimple Failure(HttpStatusCode statusCode, string errorMessage)
    {
        return new PlayRoundResponseSimple(null, statusCode, errorMessage);
    }
}