using System.Net;

namespace RPSSL.Infrastructure.Models.Common.DTOs.Responses;

public class BaseResponse
{
    public bool IsSuccess { get; private set; }
    public string? Message { get; private set; }
    public HttpStatusCode StatusCode { get; private set; }
    
    protected BaseResponse(bool isSuccess, string? message, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        IsSuccess = isSuccess;
        Message = message;
        StatusCode = statusCode;
    }

    public static BaseResponse Success()
    {
        return new BaseResponse(true, string.Empty);
    }

    public static BaseResponse Error(string message, HttpStatusCode statusCode)
    {
        return new BaseResponse(false, message, statusCode);
    }
}

public class BaseResponse<T> : BaseResponse
{
    public T? Data { get; }
    
    protected BaseResponse(bool isSuccess, string? message, T? data, HttpStatusCode statusCode) 
        : base(isSuccess, message,  statusCode)
    {
        Data = data;
    }

    public static BaseResponse<T> Success(T data)
    {
        return new BaseResponse<T>(true, string.Empty, data, HttpStatusCode.OK);
    }

    public static BaseResponse<T> Error(T data, HttpStatusCode statusCode)
    {
        return new BaseResponse<T>(false, string.Empty, data, statusCode);
    }
}