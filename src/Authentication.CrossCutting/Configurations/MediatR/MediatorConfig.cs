using Microsoft.Extensions.DependencyInjection;
using Authentication.CrossCutting.handlers;
using Authentication.Domain.Contracts.Mediator;

namespace Authentication.CrossCutting.Configurations.MediatR;

public static class MediatorConfig
{
    public static void AddMediator(this IServiceCollection services)
    {
        services.AddScoped<IMediatorHandler, MediatorHandler>();
    }
}