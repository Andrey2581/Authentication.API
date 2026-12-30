using Authentication.Api.Configurations.Extensions;
using Authentication.Api.Configurations.OpenApi;
using Authentication.Api.Configurations.Security;

namespace Authentication.Api.Configurations;

public static class ApiDependencyInjectionConfig
{
    public static IServiceCollection ConfigureApi(this IServiceCollection services,
        IConfiguration configuration)
    {
        // Registrar Repositories
        services.AddControllers();

        services.AddProblemDetails();
        
        services.AddVersionedOpenApi();

        services.AddJwtAuthentication();
        
        return services;
    }

    public static WebApplication UseApi(this WebApplication app)
    {
        app.UseExceptionHandler();

        //app.ApplyMigrations();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();

            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/openapi/v1.json", "OpenAPI v1");
            });
        }

        app.UseHttpsRedirection();

        app.UseAuthentication();

        app.UseAuthorization();

        app.UseRateLimiter();

        // Todo endpoint exige login, exceto os marcados com [AllowAnonymous].
        app.MapControllers().RequireAuthorization();

        return app;
    }
}