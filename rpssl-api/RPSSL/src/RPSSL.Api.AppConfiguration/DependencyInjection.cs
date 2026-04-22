using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using RPSSL.Api.AppConfiguration.Authentication;
using RPSSL.Api.AppConfiguration.Authorization;
using RPSSL.Application;
using RPSSL.Core;
using RPSSL.Infrastructure;
using RPSSL.Infrastructure.Models.Configuration;

namespace RPSSL.Api.AppConfiguration;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection ConfigureApiServices(IConfiguration configuration)
        {
            services.AddCoreServices(configuration);
            services.AddInfrastructureServices(configuration);
            services.AddApplicationServices(configuration);
            services.AddKeycloakAuthentication(configuration);
            services.AddRpsslAuthorization();
            services.Configure<GameOptions>(configuration.GetSection(GameOptions.SectionName));

            return services;
        }

        private IServiceCollection AddKeycloakAuthentication(IConfiguration configuration)
        {
            var section = configuration.GetSection(KeycloakConfiguration.SectionName);
            var keycloakConfig = new KeycloakConfiguration();
            section.Bind(keycloakConfig);

            if (string.IsNullOrWhiteSpace(keycloakConfig.Authority))
                throw new InvalidOperationException(
                    $"{KeycloakConfiguration.SectionName}:Authority is not configured.");
            if (string.IsNullOrWhiteSpace(keycloakConfig.Audience))
                throw new InvalidOperationException(
                    $"{KeycloakConfiguration.SectionName}:Audience is not configured.");

            services.AddSingleton(keycloakConfig);

            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
                {
                    // Preserve raw JWT claim names (e.g. "sub", "preferred_username").
                    // Without this, .NET remaps "sub" -> ClaimTypes.NameIdentifier, making
                    // FindFirstValue("sub") return null even though the claim exists in the token.
                    options.MapInboundClaims = false;

                    options.Authority = keycloakConfig.Authority;
                    options.Audience = keycloakConfig.Audience;
                    options.RequireHttpsMetadata = keycloakConfig.RequireHttpsMetadata;

                    if (!string.IsNullOrWhiteSpace(keycloakConfig.MetadataAddress))
                        options.MetadataAddress = keycloakConfig.MetadataAddress;

                    var validIssuers = keycloakConfig.ValidIssuers.Length > 0
                        ? keycloakConfig.ValidIssuers
                        : [keycloakConfig.Authority];

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuers = validIssuers,
                        ValidateAudience = true,
                        ValidAudience = keycloakConfig.Audience,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ClockSkew = TimeSpan.FromSeconds(keycloakConfig.ClockSkewSeconds),
                        NameClaimType = "preferred_username",
                        RoleClaimType = ClaimTypes.Role
                    };

                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            var accessToken = context.Request.Query["access_token"];
                            var path = context.HttpContext.Request.Path;

                            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                                context.Token = accessToken;

                            return Task.CompletedTask;
                        },
                        OnTokenValidated = context =>
                        {
                            if (context.Principal?.Identity is ClaimsIdentity identity)
                                KeycloakClaimsHelper.MapKeycloakRoles(identity, keycloakConfig.Audience);

                            return Task.CompletedTask;
                        }
                    };
                });

            return services;
        }

        private IServiceCollection AddRpsslAuthorization()
        {
            services.AddAuthorization(options =>
            {
                options.AddPolicy(RpsslPolicies.RequireUser, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireRole(RpsslRoles.User));

                options.AddPolicy(RpsslPolicies.RequireAdmin, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireRole(RpsslRoles.Admin));
            });

            return services;
        }
    }

    extension(WebApplication app)
    {
        public WebApplication UseRpsslAuthentication()
        {
            app.UseAuthentication();
            app.UseAuthorization();
            return app;
        }
    }
}