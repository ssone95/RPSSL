using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RPSSL.Infrastructure.Models.Users.Requests;

namespace RPSSL.Infrastructure;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public void AddInfrastructureServices(IConfiguration configuration)
        {
            // TODO: Empty for now...
        }
        
        public IServiceCollection AddFluentValidationServices(IConfiguration configuration)
        {
            services
                .AddValidatorsFromAssembly(typeof(RegisterUserRequestValidator).Assembly)
                .AddFluentValidationAutoValidation(o =>
                {
                    o.DisableDataAnnotationsValidation = true;
                });
            
            services.Configure<ApiBehaviorOptions>(options =>
            {
                options.SuppressModelStateInvalidFilter = true;
            });
            return services;
        }   
    }
}