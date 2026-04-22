using System.Net;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using RPSSL.Infrastructure.Models.Common.DTOs.Responses;
using RPSSL.Infrastructure.Models.Common.Requests;

namespace RPSSL.Api.Filters;

public class CustomValidationResponseFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is not IBaseValidatedRequest) continue;
            
            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            var validator = (IValidator?)context.HttpContext.RequestServices.GetService(validatorType);
            
            if (validator == null) continue;
                
            var validationContextType = typeof(ValidationContext<>);
            var contextType = validationContextType.MakeGenericType(argument.GetType());
            var validationContext = (IValidationContext)Activator.CreateInstance(contextType, argument)!;
            var validationResult = validator.Validate(validationContext);
                    
            HandleValidationResult(context, validationResult);
        }
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
        // just required by the interface
    }

    private static void HandleValidationResult(ActionExecutingContext context, ValidationResult validationResult)
    {
        if (validationResult.IsValid) return;
        
        var validationResponse = BaseValidationResponse.FromValidationResult(validationResult);
        context.Result = new JsonResult(validationResponse)
        {
            StatusCode = (int)HttpStatusCode.BadRequest
        };
    }
}