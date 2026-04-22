using System.Data;
using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using RPSSL.Application.Data.Database.Configuration;
using RPSSL.Application.Data.Database.Repositories;
using RPSSL.Application.External;
using RPSSL.Application.Services;
using RPSSL.Application.Services.External;
using RPSSL.Application.Services.Game;
using RPSSL.Application.Services.Players;
using RPSSL.Application.Services.Users;
using RPSSL.Core.Game.Rules;
using RPSSL.Infrastructure.Abstractions.Common;
using RPSSL.Infrastructure.Abstractions.External;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Players;
using RPSSL.Infrastructure.Abstractions.Users;
using RPSSL.Infrastructure.Models.Configuration;

namespace RPSSL.Application;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public void AddApplicationServices(IConfiguration configuration)
        {
            DefaultTypeMap.MatchNamesWithUnderscores = true;
            services.ConfigureGameServices()
                .AddDbServices(configuration)
                .ConfigureExternalRandomProvider(configuration);
        }

        private IServiceCollection AddDbServices(IConfiguration configuration)
        {
            var dbConfigSection = configuration.GetSection("DbConfiguration");
            var dbConfig = new DbConfiguration
            {
                ConnectionString = dbConfigSection.GetValue<string>("ConnectionString")
                                  ?? throw new InvalidOperationException("Database connection string is not configured.")
            };
            
            dbConfigSection.Bind(dbConfig);
            
            services.AddSingleton(dbConfig);

            var dataSource = NpgsqlDataSource.Create(dbConfig.ConnectionString);
            services.AddSingleton(dataSource);
            services.AddScoped<IDbConnection>(_ =>
            {
                var conn = dataSource.CreateConnection();
                conn.Open();
                return conn;
            });

            services.AddScoped<IUserRepository, UserRepository>();

            services.AddScoped<IPlayerRepository, PlayerRepository>();
            services.AddScoped<IPlayerStatsRepository, PlayerStatsRepository>();

            services.AddScoped<IGameRepository, GameRepository>();
            services.AddScoped<IGameParticipantRepository, GameParticipantRepository>();
            services.AddScoped<IRoundRepository, RoundRepository>();
            services.AddScoped<IRoundMoveRepository, RoundMoveRepository>();

            services.AddScoped<ILeaderboardRepository, LeaderboardRepository>();
            services.AddScoped<ILeaderboardResetRepository, LeaderboardResetRepository>();
            
            return services;
        }
        
        private IServiceCollection ConfigureGameServices()
        {
            services.AddScoped<CurrentUserContext>();
            services.AddScoped<ICurrentUserContext>(sp => sp.GetRequiredService<CurrentUserContext>());
            services.AddScoped<ICurrentUserContextSetter>(sp => sp.GetRequiredService<CurrentUserContext>());
            services.AddScoped<IGameProvider, GameProvider>();
            services.AddSingleton<IGameClock, SystemGameClock>();
            services.AddSingleton<MoveProcessingEngine>();
            services.AddSingleton<RoundScoringEngine>();
            services.AddScoped<IAdvisoryLockService, PostgresAdvisoryLockService>();
            services.AddScoped<IUserSyncService, UserSyncService>();
            services.AddScoped<IPlayerProfileService, PlayerProfileService>();
            services.AddScoped<IGamePersistenceService, GamePersistenceService>();
            services.AddScoped<IGameOrchestrator, GameOrchestrator>();
            services.AddSingleton<IGameNotifier, NullGameNotifier>();
            services.AddScoped<ILeaderboardAdminService, LeaderboardAdminService>();
            services.AddScoped<ILeaderboardFacadeService, LeaderboardFacadeService>();
            services.AddScoped<IUserFacadeService, UserFacadeService>();
            services.AddScoped<IAdminFacadeService, AdminFacadeService>();
            services.AddScoped<IGameFacadeService, GameFacadeService>();
            return services;
        }

        private void ConfigureExternalRandomProvider(IConfiguration configuration)
        {
            services.AddHttpClient<IRandomProvider, DistributedRandomProvider>(client =>
            {
                var baseAddress = configuration.GetValue<string>("DistributedRandom:BaseUrl")
                                  ?? throw new InvalidOperationException("Base URL for Distributed Random Provider is not configured.");
            
                var baseUri = Uri.TryCreate(baseAddress, UriKind.Absolute, out var uri) 
                    ? uri 
                    : throw new InvalidOperationException("Invalid Base URL for Distributed Random Provider.");
            
                client.BaseAddress = baseUri;
            });

            services.AddSingleton<IRandomChoiceProvider, RandomChoiceProvider>();

            var keycloakAdminOptions = new KeycloakAdminOptions
            {
                AdminClientId = configuration.GetValue<string>("Keycloak:AdminClientId") ?? string.Empty,
                AdminClientSecret = configuration.GetValue<string>("Keycloak:AdminClientSecret") ?? string.Empty,
                AdminBaseUrl = configuration.GetValue<string>("Keycloak:AdminBaseUrl") ?? string.Empty
            };

            services.AddSingleton(keycloakAdminOptions);

            services.AddHttpClient<IKeycloakAdminClient, KeycloakAdminClient>(client =>
            {
                if (!string.IsNullOrWhiteSpace(keycloakAdminOptions.AdminBaseUrl))
                    client.BaseAddress = new Uri(keycloakAdminOptions.AdminBaseUrl);
            });
        }
    }
}
