using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace RPSSL.Core;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddCoreServices(IConfiguration configuration)
        {
            services.AddScoped<Game.Rules.MoveProcessingEngine>();
            services.AddScoped<Game.Rules.RoundScoringEngine>();
            return services;
        }
    }
}