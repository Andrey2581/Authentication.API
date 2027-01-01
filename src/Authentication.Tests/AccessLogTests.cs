using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Authentication.Application.AccessLogs;
using Authentication.Application.Common;
using Authentication.Application.Sessions;
using Authentication.Application.Users;
using Authentication.Domain.AccessLogs;
using Authentication.Domain.Sessions;
using Authentication.Persistence.Configurations.SqlServer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Authentication.Tests;

[Collection(ApiCollection.Name)]
public class AccessLogTests(ApiFixture api)
{
    private const int AttemptLimit = 10;

    [Fact]
    public async Task Login_failure_and_logout_are_recorded_with_their_origin()
    {
        var admin = await Admin();
        var user = await CreateUser(admin);
        var client = api.CreateClient();
        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", new string('x', 400));

        await Login(client, user.Email, "errada");
        var session = await Session(client, user.Email);
        for (var i = 0; i < 2; i++)
            await client.PostAsJsonAsync("/api/auth/logout", new { session.RefreshToken });

        var logs = await Logs(admin, $"search={user.Email}");
        // Sair de novo com a mesma sessão não cria outro registro.
        Assert.Equal([AccessEvent.Logout, AccessEvent.Login, AccessEvent.Failed], logs.Items.Select(l => l.Event));
        Assert.All(logs.Items, l => Assert.Equal((user.Name, user.Email), (l.UserName, l.UserEmail)));
        Assert.All(logs.Items, l => Assert.Equal(AccessLog.UserAgentMaxLength, l.UserAgent!.Length));
    }

    [Fact]
    public async Task Unknown_email_is_recorded_without_the_typed_text()
    {
        var typed = $"{Guid.NewGuid():N}@example.com";

        await Login(api.CreateClient(), typed, "errada");

        var last = (await Logs(await Admin(), "event=Failed&pageSize=1")).Items.Single();
        Assert.Equal((null, null), (last.UserName, last.UserEmail));
        Assert.DoesNotContain(typed, last.ToString());
    }

    [Fact]
    public async Task Account_is_blocked_after_ten_wrong_passwords_even_for_the_right_one()
    {
        var admin = await Admin();
        var user = await CreateUser(admin);
        var client = api.CreateClient();

        for (var i = 0; i < AttemptLimit; i++)
            await Login(client, user.Email, "errada");
        var blocked = await Login(client, user.Email, ApiFixture.Password);

        // A resposta é a mesma de senha errada: não revela que a conta existe.
        Assert.Equal(HttpStatusCode.Unauthorized, blocked.StatusCode);
        Assert.Contains("E-mail ou senha inválidos.", await blocked.Content.ReadAsStringAsync());
        var logs = await Logs(admin, $"search={user.Email}");
        Assert.Equal((2, 9), (logs.Items.Count(l => l.Event == AccessEvent.Blocked),
            logs.Items.Count(l => l.Event == AccessEvent.Failed)));
        var redis = api.Services.GetRequiredService<IConnectionMultiplexer>().GetDatabase();
        Assert.InRange((await redis.KeyTimeToLiveAsync($"login-attempts:{user.Id}"))!.Value.TotalMinutes, 14, 15);

        (await admin.PutAsJsonAsync($"/api/users/{user.Id}/password", new { NewPassword = ApiFixture.Password }))
            .EnsureSuccessStatusCode();
        await Session(client, user.Email);
    }

    [Fact]
    public async Task Simultaneous_guesses_do_not_pass_the_limit()
    {
        var admin = await Admin();
        var user = await CreateUser(admin);
        var client = api.CreateClient();

        await Task.WhenAll(Enumerable.Range(0, 25).Select(_ => Login(client, user.Email, "errada")));

        var logs = await Logs(admin, $"search={user.Email}&pageSize=100");
        Assert.Equal((9, 16), (logs.Items.Count(l => l.Event == AccessEvent.Failed),
            logs.Items.Count(l => l.Event == AccessEvent.Blocked)));
    }

    [Fact]
    public async Task Successful_login_restarts_the_count()
    {
        var user = await CreateUser(await Admin());
        var client = api.CreateClient();

        for (var round = 0; round < 2; round++)
        {
            for (var i = 0; i < AttemptLimit - 1; i++)
                await Login(client, user.Email, "errada");
            await Session(client, user.Email);
        }
    }

    [Fact]
    public async Task Without_redis_login_still_works()
    {
        await using var factory = api.WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:Redis", "127.0.0.1:1"));

        await Session(factory.CreateClient(), ApiFixture.AdminEmail);
    }

    [Fact]
    public async Task List_filters_by_period_and_rejects_invalid_values()
    {
        var admin = await Admin();
        var user = await CreateUser(admin);
        var before = DateTimeOffset.UtcNow.AddSeconds(-1).ToString("O");
        await Session(api.CreateClient(), user.Email);
        string Url(string from, string to) =>
            $"search={user.Email}&from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}";
        var after = DateTimeOffset.UtcNow.AddSeconds(1).ToString("O");

        Assert.Equal(1, (await Logs(admin, Url(before, after))).TotalCount);
        Assert.Equal(0, (await Logs(admin, Url(after, after))).TotalCount);
        Assert.Equal(0, (await Logs(admin, Url(before, before))).TotalCount);
        foreach (var invalid in new[] { "event=Outro", "page=0", "pageSize=101", "from=ontem" })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"/api/access-logs?{invalid}")).StatusCode);
    }

    [Fact]
    public async Task Common_user_is_refused_in_every_administration_route()
    {
        var common = await LoggedIn((await CreateUser(await Admin())).Email);
        var endpoints = api.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() is { ControllerName: not "Auth" }).ToList();

        // Todo controller novo entra aqui sozinho: se não for de administração, decida e ajuste o filtro.
        Assert.Contains(endpoints, e => e.RoutePattern.RawText!.Contains("access-logs"));
        foreach (var endpoint in endpoints)
        {
            var method = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Single();
            var url = "/" + endpoint.RoutePattern.RawText!.Replace("{id:int}", "1");

            Assert.Equal(HttpStatusCode.Unauthorized, await Status(api.CreateClient(), method, url));
            Assert.Equal(HttpStatusCode.Forbidden, await Status(common, method, url));
        }
    }

    [Fact]
    public async Task Expired_data_is_erased_when_the_api_starts()
    {
        var user = await CreateUser(await Admin());
        var client = api.CreateClient();
        await Session(client, user.Email);
        await Session(client, user.Email);

        using var scope = api.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<DataContext>();
        var logs = database.Set<AccessLog>().Where(l => l.UserId == user.Id);
        var tokens = database.Set<RefreshToken>().Where(t => t.UserId == user.Id);
        var (oldLog, oldToken) = (await logs.MinAsync(l => l.Id), await tokens.MinAsync(t => t.Id));
        await logs.Where(l => l.Id == oldLog).ExecuteUpdateAsync(s =>
            s.SetProperty(l => l.CreatedAt, DateTimeOffset.UtcNow.AddMonths(-6).AddDays(-1)));
        await logs.Where(l => l.Id != oldLog).ExecuteUpdateAsync(s =>
            s.SetProperty(l => l.CreatedAt, DateTimeOffset.UtcNow.AddMonths(-6).AddDays(1)));
        await tokens.Where(t => t.Id == oldToken).ExecuteUpdateAsync(s =>
            s.SetProperty(t => t.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1)));

        await using var restarted = api.WithWebHostBuilder(_ => { });
        restarted.CreateClient();

        for (var i = 0; i < 50 && await tokens.CountAsync() > 1; i++)
            await Task.Delay(100);
        Assert.Equal((1, 1), (await logs.CountAsync(), await tokens.CountAsync()));
        Assert.False(await logs.AnyAsync(l => l.Id == oldLog));
    }

    private static async Task<HttpStatusCode> Status(HttpClient client, string method, string url) =>
        (await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url))).StatusCode;

    private static Task<HttpResponseMessage> Login(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { Email = email, Password = password });

    private static async Task<SessionResponse> Session(HttpClient client, string email) =>
        (await (await Login(client, email, ApiFixture.Password)).EnsureSuccessStatusCode()
            .Content.ReadFromJsonAsync<SessionResponse>())!;

    private Task<HttpClient> Admin() => LoggedIn(ApiFixture.AdminEmail);

    private async Task<HttpClient> LoggedIn(string email)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", (await Session(client, email)).AccessToken);
        return client;
    }

    private static async Task<UserResponse> CreateUser(HttpClient admin) =>
        (await (await admin.PostAsJsonAsync("/api/users", new
            {
                Name = "Pessoa", Email = $"{Guid.NewGuid():N}@example.com", ApiFixture.Password, RoleIds = Array.Empty<int>()
            }))
            .EnsureSuccessStatusCode().Content.ReadFromJsonAsync<UserResponse>())!;

    private static async Task<PagedResponse<AccessLogResponse>> Logs(HttpClient admin, string filter) =>
        (await admin.GetFromJsonAsync<PagedResponse<AccessLogResponse>>($"/api/access-logs?{filter}"))!;
}
