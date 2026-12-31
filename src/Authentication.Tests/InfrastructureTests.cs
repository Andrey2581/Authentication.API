using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Authentication.Persistence.Configurations.SqlServer;

namespace Authentication.Tests;

[Collection(ApiCollection.Name)]
public class InfrastructureTests(ApiFixture api)
{
    [Fact]
    public async Task Health_is_public_and_reports_healthy()
    {
        var client = api.CreateClient();

        Assert.Equal("Healthy", await client.GetStringAsync("/health"));
    }

    [Fact]
    public async Task Application_login_cannot_change_the_schema()
    {
        using var scope = api.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<DataContext>().Database;

        await Assert.ThrowsAsync<SqlException>(() => database.ExecuteSqlRawAsync("CREATE TABLE Invasao (Id int)"));
        await Assert.ThrowsAsync<SqlException>(() => database.ExecuteSqlRawAsync("DROP TABLE Users"));
    }

    [Theory]
    [InlineData("ConnectionStrings:App")]
    [InlineData("ConnectionStrings:Redis")]
    [InlineData("Jwt:PrivateKey")]
    public void Missing_setting_stops_the_startup_and_is_named(string name)
    {
        using var factory = api.WithWebHostBuilder(builder => builder.UseSetting(name, ""));

        var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains(name, exception.ToString());
    }
}
