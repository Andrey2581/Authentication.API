using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Authentication.Persistence.Configurations.Redis;
using Authentication.Persistence.Configurations.SqlServer;

namespace Authentication.Persistence.Configurations;

public static class PersistenceDependencyInjectionConfig
{
    public static IServiceCollection ConfigurePersistence(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddData(configuration);
        services.AddRedisCache();

        services.AddHealthChecks()
            .AddDbContextCheck<DataContext>()
            .AddCheck<RedisHealthCheck>("redis");

        return services;
    }
}