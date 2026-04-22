using System.Net;
using FluentValidation.Results;

namespace RPSSL.Infrastructure.Models.Common.DTOs.Responses;

public record ValidationEntry(string PropertyName, string ErrorCode, string ErrorMessage);

public class BaseValidationResponse : BaseResponse<Dictionary<string, List<ValidationEntry>>>
{
    private BaseValidationResponse(bool isSuccess, string? message, Dictionary<string, List<ValidationEntry>>? data, HttpStatusCode statusCode) : base(isSuccess, message, data, statusCode)
    {
    }

    public static BaseValidationResponse Create(bool isSuccess, string? message, Dictionary<string, List<ValidationEntry>>? data,
        HttpStatusCode statusCode)
    {
        return new BaseValidationResponse(
            isSuccess: isSuccess,
            message: message,
            data: data,
            statusCode: statusCode);
    }

    public static BaseValidationResponse FromValidationResult(ValidationResult validationResult)
    {
        var errors = validationResult.Errors
            .Select(x => new KeyValuePair<string, ValidationEntry>(x.PropertyName, new ValidationEntry(x.PropertyName, x.ErrorCode, x.ErrorMessage)))
            .GroupBy(x => x.Key, x => x.Value)
            .ToDictionary(
                ms => ms.Key,
                ms => ms.ToList()
            );
        
        return Create(false, "Validation Failed", errors, HttpStatusCode.BadRequest);
    }
}