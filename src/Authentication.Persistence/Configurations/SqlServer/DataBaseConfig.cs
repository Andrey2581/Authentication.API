using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Persistence.Repositories.Generic;

namespace Authentication.Persistence.Configurations.SqlServer;

public static class DataBaseConfig
{
    public static void AddData(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<DataContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("App")
                ?? throw new InvalidOperationException("ConnectionStrings:App não configurada. Veja o README.")));

        //services.AddDbContext<DataContext>(options =>
            //options.UseSqlServer(configuration.GetConnectionString("App"), x =>
            //{
                //x.MigrationsAssembly("Authentication.Persistence");
                //x.EnableRetryOnFailure(
                    //maxRetryCount: 5,
                    //maxRetryDelay: TimeSpan.FromSeconds(10),
                    //errorNumbersToAdd: null);
            //}));

        services.AddScoped<IGenericRepositoryQuery, GenericRepositoryQuery>();
        services.AddScoped(typeof(IRepository<>), typeof(DataRepository<>));

        services.AddHostedService<DataRetentionService>();
    }
}