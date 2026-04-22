using System.Text.Json.Serialization;
using RPSSL.Api;
using RPSSL.Api.AppConfiguration;
using RPSSL.Api.Filters;
using RPSSL.Api.HostedServices;
using RPSSL.Api.Hubs;
using RPSSL.Api.Middlewares;
using RPSSL.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.ConfigureApi();

builder.Services
    .AddFluentValidationServices(builder.Configuration)
    .AddHostedService<GameTimerSweeperService>()
    .AddControllers(o =>
    {
        o.Filters.Add<CustomValidationResponseFilter>();
    })
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

var app = builder.Build();

app.UseMiddleware<GlobalErrorHandler>();

app.ConfigureApp(builder.Environment);
        
app.UseHttpsRedirection();

app.UseRpsslAuthentication();
app.UseMiddleware<UserSyncMiddleware>();

app.MapControllers();
app.MapHub<GameHub>("/hubs/game");

await app.RunAsync();