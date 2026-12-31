using Authentication.Application.Sessions;
using Authentication.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Authentication.Application.Common;
using Authentication.Application.Configurations.Mediator;

namespace Authentication.Application.Configurations;

public static class ApplicationDependencyInjectionConfig
{
    public static IServiceCollection ConfigureApplication(
    this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMediator();
        services.AddSingleton<CacheInvalidator>();
        services.AddSingleton<JwtSettings>();
        services.AddScoped<SessionService>();
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
            
        return services;
    }
}