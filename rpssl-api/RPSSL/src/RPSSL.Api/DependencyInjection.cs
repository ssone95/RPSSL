using System.Text.Json.Serialization;
using Asp.Versioning;
using Microsoft.AspNetCore.SignalR;
using Microsoft.OpenApi;
using RPSSL.Api.AppConfiguration;
using RPSSL.Api.Hubs;
using RPSSL.Api.Infrastructure;
using RPSSL.Infrastructure.Abstractions.Common;
using RPSSL.Infrastructure.Abstractions.Game;

namespace RPSSL.Api;

public static class DependencyInjection
{
    private static readonly ApiVersion[] SupportedVersions = [new(1), new(2)];

    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder ConfigureApi()
        {

            builder
                .ConfigureApiConfiguration(builder.Environment)
                .Services
                .ConfigureWebApi(builder.Configuration);
            
            return builder;
        }

        private WebApplicationBuilder ConfigureApiConfiguration(IHostEnvironment env)
        {
            builder.Configuration
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .AddJsonFile($"appsettings.{env.EnvironmentName}.json", optional: true, reloadOnChange: true)
                .AddEnvironmentVariables();
            
            return builder;
        }
    }
    
    extension(IServiceCollection serviceCollection)
    {
        private void ConfigureWebApi(IConfiguration configuration)
        {
            serviceCollection
                .AddHttpContextAccessor()
                .AddScoped<ICurrentUser, CurrentUser>()
                .AddScoped<IApiUrlBuilder, ApiUrlBuilder>()
                .AddSingleton<IConnectionRegistry, ConnectionRegistry>();

            serviceCollection.AddSignalR()
                .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

            serviceCollection
                .ConfigureApiServices(configuration)
                .ConfigureApiDocumentation()
                .ConfigureCors(configuration);

            serviceCollection.AddSingleton<IGameNotifier, SignalRGameNotifier>();
        }

        private void ConfigureCors(IConfiguration configuration)
        {
            var corsDefaultPolicyName = configuration.GetValue<string>("Cors:PolicyName")
                                        ?? throw new InvalidOperationException("Cors policy not found");
            var corsOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
            if (corsOrigins is null || corsOrigins.Length == 0)
            {
                throw new InvalidOperationException("No CORS origins configured! Please configure at least one allowed origin for CORS.");
            }
            
            serviceCollection.AddCors(options =>
            {
                options.AddPolicy(corsDefaultPolicyName, builder =>
                    builder
                        .WithOrigins(corsOrigins)
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials());

                options.DefaultPolicyName = corsDefaultPolicyName;
            });
        }

        private IServiceCollection ConfigureApiDocumentation()
        {
            serviceCollection
                .AddApiVersioning(options =>
                {
                    options.ReportApiVersions = true;
                    options.AssumeDefaultVersionWhenUnspecified = true;
                    options.DefaultApiVersion = new ApiVersion(2, 0);
                    options.ApiVersionReader = new UrlSegmentApiVersionReader();
                })
                .AddMvc()
                .AddApiExplorer(options =>
                {
                    options.GroupNameFormat = "'v'V";
                    options.SubstituteApiVersionInUrl = true;
                });

            serviceCollection.AddSwaggerGen(options =>
            {
                foreach (var apiVersion in SupportedVersions)
                {
                    options.SwaggerDoc($"v{apiVersion.MajorVersion}", new OpenApiInfo
                    {
                        Version = $"v{apiVersion.MajorVersion}",
                        Title = $"RPSSL API",
                        Description = $"API for playing Rock-Paper-Scissors-Lizard-Spock game. Version {apiVersion.MajorVersion}."
                    });
                }
            });

            return serviceCollection;
        }
    }

    extension(WebApplication webApplication)
    {
        public void ConfigureApp(IHostEnvironment env)
        {
            webApplication.UseApiDocumentation(env);
            webApplication.UseCors();
        }
        private void UseApiDocumentation(IHostEnvironment env)
        {
            webApplication.UseSwagger();

            if (!env.IsDevelopment()) return;

            webApplication.UseSwaggerUI(options =>
            {
                foreach (var version in SupportedVersions)
                {
                    options.SwaggerEndpoint(
                        $"/swagger/v{version.MajorVersion}/swagger.json",
                        $"RPSSL API v{version.MajorVersion}");
                }
            });
        }
    }
}