using System.Security.Cryptography;
using Authentication.Application.Users.Commands;
using Authentication.Domain.Contracts.Mediator;
using Authentication.Domain.Roles;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Authentication.Persistence.Configurations.SqlServer;
using Testcontainers.MsSql;

namespace Authentication.Tests;

// Sobe um SQL Server descartável: os testes nunca tocam no banco de desenvolvimento.
public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@example.com";
    public const string Password = "senha-de-teste";

    private readonly MsSqlContainer _database =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    private readonly string _privateKey =
        Convert.ToBase64String(ECDsa.Create(ECCurve.NamedCurves.nistP256).ExportPkcs8PrivateKey());

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Fora de "Development" o user-secrets não é carregado.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:App", _database.GetConnectionString());
        builder.UseSetting("Jwt:PrivateKey", _privateKey);
        builder.UseSetting("LoginAttemptsPerMinute", "1000");
    }

    public async Task InitializeAsync()
    {
        await _database.StartAsync();
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DataContext>().Database.MigrateAsync();

        var admin = await scope.ServiceProvider.GetRequiredService<IMediatorHandler>()
            .SendCommand(new CreateUserCommand("Admin", AdminEmail, Password, [Role.AdministratorId]));
        Assert.True(admin.IsSuccess);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _database.DisposeAsync();
    }
}

// Um único container para todas as classes de teste da API.
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Api";
}
