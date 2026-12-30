using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Authentication.CrossCutting.Behaviors;
using Authentication.CrossCutting.GlobalException;

namespace Authentication.Application.Configurations.Mediator;

public static class MediatorConfig
{
    public static IServiceCollection AddMediator(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(MediatorConfig).Assembly);

        services.AddMediatR(cfg => {
            cfg.RegisterServicesFromAssembly(typeof(MediatorConfig).Assembly);
            // O primeiro behavior é o mais externo: captura também exceções lançadas pelos validators.
            cfg.AddOpenBehavior(typeof(GlobalExceptionPipelineBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidatorPipelineBehavior<,>));
        });
        return services;
    }
}
