using System.Net;
using RPSSL.Infrastructure.Models.Common.DTOs.Responses;
using RPSSL.Infrastructure.Models.Game.Choices.DTOs;

namespace RPSSL.Infrastructure.Models.Game.Choices.Responses;

public sealed class GetChoicesResponse : BaseResponse<List<ChoiceDto>>
{
    private GetChoicesResponse(bool isSuccess, string? message, List<ChoiceDto>? data, HttpStatusCode statusCode) 
        : base(isSuccess, message, data, statusCode)
    {
    }

    public static GetChoicesResponse Create(
        bool isSuccess, 
        string? message = null, 
        List<ChoiceDto>? choices =  null,
        HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        return new GetChoicesResponse(isSuccess, message, choices, statusCode);
    }
}