using System.Security.Cryptography;
using Authentication.Application.Users.Commands;
using Authentication.Domain.Contracts.Mediator;
using Authentication.Domain.Roles;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Authentication.Persistence.Configurations.SqlServer;
using Testcontainers.MsSql;
using Testcontainers.Redis;

namespace Authentication.Tests;

// Sobe um SQL Server e um Redis descartáveis: os testes nunca tocam no banco de desenvolvimento.
public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@example.com";
    public const string Password = "senha-de-teste";
    private const string DatabasePassword = "Senha-de-teste-1";

    private readonly MsSqlContainer _database =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    private readonly RedisContainer _redis = new RedisBuilder("redis:8-alpine").Build();

    private readonly string _privateKey =
        Convert.ToBase64String(ECDsa.Create(ECCurve.NamedCurves.nistP256).ExportPkcs8PrivateKey());

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Fora de "Development" o user-secrets não é carregado.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:App", ApplicationConnection);
        builder.UseSetting("ConnectionStrings:Redis", _redis.GetConnectionString());
        builder.UseSetting("Jwt:PrivateKey", _privateKey);
        builder.UseSetting("LoginAttemptsPerMinute", "1000");
    }

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_database.StartAsync(), _redis.StartAsync());

        // As mesmas permissões que o docker/init.sql da Products.API dá para esta API.
        var init = await _database.ExecScriptAsync($"""
            CREATE LOGIN auth_app WITH PASSWORD = '{DatabasePassword}';
            CREATE USER auth_app FOR LOGIN auth_app;
            ALTER ROLE db_datareader ADD MEMBER auth_app;
            ALTER ROLE db_datawriter ADD MEMBER auth_app;
            """);
        Assert.True(init.ExitCode == 0, init.Stderr + init.Stdout);

        await using var migrator = new DataContext(
            new DbContextOptionsBuilder<DataContext>().UseSqlServer(_database.GetConnectionString()).Options);
        await migrator.Database.MigrateAsync();

        using var scope = Services.CreateScope();

        var admin = await scope.ServiceProvider.GetRequiredService<IMediatorHandler>()
            .SendCommand(new CreateUserCommand("Admin", AdminEmail, Password, [Role.AdministratorId]));
        Assert.True(admin.IsSuccess);
    }

    private string ApplicationConnection => new SqlConnectionStringBuilder(_database.GetConnectionString())
    {
        UserID = "auth_app", Password = DatabasePassword
    }.ConnectionString;

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _database.DisposeAsync();
        await _redis.DisposeAsync();
    }
}

// Um único container para todas as classes de teste da API.
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Api";
}
