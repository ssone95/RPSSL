using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Api.Middlewares;

public class UserSyncMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ICurrentUserContext currentUserContext)
    {
        if (context.User.Identity?.IsAuthenticated == true && !currentUserContext.IsAuthenticated)
        {
            var syncService = context.RequestServices.GetRequiredService<IUserSyncService>();
            var setter = context.RequestServices.GetRequiredService<ICurrentUserContextSetter>();
            var user = await syncService.SyncCurrentUserAsync(context.RequestAborted);
            setter.Set(user);
        }

        await next(context);
    }
}
