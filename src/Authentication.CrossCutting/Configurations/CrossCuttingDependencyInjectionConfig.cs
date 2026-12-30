using Microsoft.Extensions.DependencyInjection;
using Authentication.CrossCutting.Configurations.MediatR;

namespace Authentication.CrossCutting.Configurations;

public static class CrossCuttingDependencyInjectionConfig
{

    public static IServiceCollection ConfigureCrossCutting(this IServiceCollection services)
    {
        services.AddMediator();

        return services;
    }
}