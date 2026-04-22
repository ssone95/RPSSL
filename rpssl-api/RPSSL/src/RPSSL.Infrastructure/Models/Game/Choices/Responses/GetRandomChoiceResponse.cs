using System.Net;
using RPSSL.Infrastructure.Models.Common.DTOs.Responses;
using RPSSL.Infrastructure.Models.Game.Choices.DTOs;

namespace RPSSL.Infrastructure.Models.Game.Choices.Responses;

public sealed class GetRandomChoiceResponse : BaseResponse<ChoiceDto>
{
    private GetRandomChoiceResponse(bool isSuccess, string? message, ChoiceDto? data, HttpStatusCode statusCode) 
        : base(isSuccess, message, data, statusCode)
    {
    }

    public static GetRandomChoiceResponse Create(
        bool isSuccess, 
        string? message = null, 
        ChoiceDto? choice =  null,
        HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        return new GetRandomChoiceResponse(isSuccess, message, choice, statusCode);
    }
}