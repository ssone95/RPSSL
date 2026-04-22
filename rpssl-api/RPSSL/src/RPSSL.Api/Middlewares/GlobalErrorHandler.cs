using System.Net;
using System.Text.Json;
using RPSSL.Core.Exceptions;

namespace RPSSL.Api.Middlewares;

public class GlobalErrorHandler(
    RequestDelegate next,
    ILogger<GlobalErrorHandler> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ActiveGameConflictException ex)
        {
            context.Response.StatusCode = (int)HttpStatusCode.Conflict;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                error = ex.Code,
                message = ex.Message,
                activeGame = new
                {
                    ex.ActiveGame.GameGuid,
                    Mode = ex.ActiveGame.Mode.ToString(),
                    ex.ActiveGame.Status,
                    ex.ActiveGame.TotalRounds,
                    ex.ActiveGame.StartedAt
                }
            }, JsonOptions));
        }
        catch (ConflictException ex)
        {
            context.Response.StatusCode = (int)HttpStatusCode.Conflict;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = ex.Code, message = ex.Message }, JsonOptions));
        }
        catch (PlayerSuspendedException ex)
        {
            context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = ex.Message, message = ex.Message, suspendedUntil = ex.SuspendedUntil }, JsonOptions));
        }
        catch (ForbiddenException ex)
        {
            await WriteJsonResponse(context, HttpStatusCode.Forbidden, ex.Message);
        }
        catch (NotFoundException ex)
        {
            await WriteJsonResponse(context, HttpStatusCode.NotFound, ex.Message);
        }
        catch (DomainException ex)
        {
            await WriteJsonResponse(context, HttpStatusCode.BadRequest, ex.Message);
        }
        catch (OperationCanceledException ex)
        {
            logger.LogWarning(ex, "Operation cancelled");
            await WriteJsonResponse(context, HttpStatusCode.GatewayTimeout, ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "An error occurred executing {Path}: {Message}",
                context.Request.Path,
                ex.Message);

            await WriteJsonResponse(context, HttpStatusCode.InternalServerError,
                "An unexpected error occurred. Please try again later.");
        }
    }

    private static async Task WriteJsonResponse(HttpContext context, HttpStatusCode status, string error)
    {
        context.Response.StatusCode = (int)status;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(new { error }, JsonOptions));
    }
}