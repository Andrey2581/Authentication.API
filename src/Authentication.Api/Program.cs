using Authentication.Api.Configurations;
using Authentication.Api.Configurations.Extensions;
using Authentication.CrossCutting.Configurations;
using Authentication.Application.Configurations;
using Authentication.Persistence.Configurations;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .ConfigureApi(builder.Configuration)
    .ConfigureCrossCutting()
    .ConfigureApplication(builder.Configuration)
    .ConfigurePersistence(builder.Configuration);

var app = builder.Build();

if (args is ["create-admin"])
    return await app.CreateAdminAsync();

app.UseApi()
    .Run();

return 0;

