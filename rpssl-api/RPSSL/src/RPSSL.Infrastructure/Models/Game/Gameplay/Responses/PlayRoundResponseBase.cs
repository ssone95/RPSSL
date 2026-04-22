using System.Net;
using RPSSL.Infrastructure.Models.Game.Gameplay.DTOs;

namespace RPSSL.Infrastructure.Models.Game.Gameplay.Responses;

public class PlayRoundResponseBase
{
    public HttpStatusCode StatusCode { get; }
    public bool IsSuccess => StatusCode == HttpStatusCode.OK;
    public string? ErrorMessage { get; private set; }

    protected PlayRoundResponseBase(HttpStatusCode statusCode, string? errorMessage = null)
    {
        StatusCode = statusCode;
        ErrorMessage = errorMessage;
    }
    
    public static PlayRoundResponseBase Success()
    {
        return new PlayRoundResponseBase(HttpStatusCode.OK);
    }

    public static PlayRoundResponseBase Failure(string errorMessage, HttpStatusCode statusCode)
    {
        return new PlayRoundResponseBase(statusCode, errorMessage);
    }
}

public class PlayRoundResponseBase<T> : PlayRoundResponseBase
    where T : PlayRoundResultDto
{
    public T? Result { get; private set; }
    
    protected PlayRoundResponseBase(T? result, HttpStatusCode statusCode, string? errorMessage = null) 
        : base(statusCode, errorMessage)
    {
        Result = result;
    }
    
    public static PlayRoundResponseBase<T> Success(T dto)
    {
        if (dto is null)
        {
            throw new ArgumentNullException(nameof(dto));
        }
        
        return new PlayRoundResponseBase<T>(dto, HttpStatusCode.OK);
    }

    public static PlayRoundResponseBase<T> Failure(HttpStatusCode statusCode, string errorMessage)
    {
        return new PlayRoundResponseBase<T>(null, statusCode, errorMessage);
    }
}