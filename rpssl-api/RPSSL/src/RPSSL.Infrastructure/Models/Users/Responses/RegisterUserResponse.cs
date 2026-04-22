using System.Net;
using RPSSL.Infrastructure.Models.Common.DTOs.Responses;

namespace RPSSL.Infrastructure.Models.Users.Responses;

public class RegisterUserResponse : BaseResponse
{
    private RegisterUserResponse(bool isSuccess, string? message, HttpStatusCode statusCode = HttpStatusCode.OK) 
        : base(isSuccess, message, statusCode)
    {
    }

    public static RegisterUserResponse Success(bool isSuccess, string? message)
    {
        return new RegisterUserResponse(isSuccess, message);
    }
    
    public static RegisterUserResponse Failure(string? message, HttpStatusCode statusCode = HttpStatusCode.BadRequest)
    {
        return new RegisterUserResponse(false, message, statusCode);
    }
}