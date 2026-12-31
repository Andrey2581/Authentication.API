using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Authentication.Api.Controllers;
using Authentication.Application.Common;
using Authentication.Application.Roles;
using Authentication.Application.Users;
using Authentication.Domain.Roles;
using Authentication.Domain.Sessions;
using Authentication.Persistence.Configurations.SqlServer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Authentication.Tests;

[Collection(ApiCollection.Name)]
public class AuthenticationTests(ApiFixture api)
{
    [Fact]
    public async Task Administrator_token_carries_every_permission()
    {
        var admin = await Admin();

        var token = Read(admin);
        var catalog = await admin.GetFromJsonAsync<List<PermissionResponse>>("/api/roles/permissions");

        Assert.Equal(catalog!.Select(p => p.Code).Order(), Permissions(token).Order());
        Assert.NotEmpty(catalog!);
        Assert.Equal("admin", token.GetClaim("role").Value);
    }

    [Fact]
    public async Task User_token_carries_the_union_of_its_roles_without_admin()
    {
        var admin = await Admin();
        var seller = await CreateRole(admin, "products.view", "stock.view");
        var stocker = await CreateRole(admin, "stock.view", "stock.edit");
        var user = await CreateUser(admin, seller.Id, stocker.Id);

        var token = Read(await LoggedIn(user.Email));

        Assert.Equal(["products.view", "stock.edit", "stock.view"], Permissions(token).Order());
        Assert.False(token.TryGetClaim("role", out _));
    }

    [Fact]
    public async Task Only_administrators_manage_users_and_roles()
    {
        var user = await CreateUser(await Admin());
        var common = await LoggedIn(user.Email);

        foreach (var url in new[] { "/api/users", "/api/roles", "/api/roles/permissions" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await Client().GetAsync(url)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await common.GetAsync(url)).StatusCode);
        }

        var promote = await common.PutAsJsonAsync($"/api/users/{user.Id}",
            new { user.Name, user.Email, RoleIds = new[] { Role.AdministratorId } });
        Assert.Equal(HttpStatusCode.Forbidden, promote.StatusCode);
    }

    [Fact]
    public async Task Token_signed_with_another_key_is_rejected()
    {
        var client = Client();
        var forged = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "Authentication.API",
            Audience = "Ecommerce",
            Expires = DateTime.UtcNow.AddMinutes(5),
            Claims = new Dictionary<string, object> { ["sub"] = "1", ["role"] = "admin" },
            SigningCredentials = new SigningCredentials(
                new ECDsaSecurityKey(ECDsa.Create(ECCurve.NamedCurves.nistP256)), SecurityAlgorithms.EcdsaSha256)
        });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", forged);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users")).StatusCode);
    }

    [Fact]
    public async Task Invalid_logins_are_indistinguishable()
    {
        var admin = await Admin();
        var inactive = await CreateUser(admin);
        await Ok(admin.PatchAsync($"/api/users/{inactive.Id}/deactivate", null));

        foreach (var (email, password) in new[]
                 {
                     (ApiFixture.AdminEmail, "senha-errada"), ("ninguem@example.com", ApiFixture.Password),
                     (inactive.Email, ApiFixture.Password)
                 })
        {
            var response = await Login(Client(), email, password);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Contains("E-mail ou senha inválidos.", await response.Content.ReadAsStringAsync());
            Assert.False(response.Headers.Contains("Set-Cookie"));
        }
    }

    [Fact]
    public async Task Refresh_cookie_is_protected_and_token_is_stored_as_hash()
    {
        var response = await Login(Client(), ApiFixture.AdminEmail, ApiFixture.Password);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        foreach (var attribute in new[] { "httponly", "secure", "samesite=strict", "path=/api/auth" })
            Assert.Contains(attribute, cookie, StringComparison.OrdinalIgnoreCase);
        var value = cookie.Split(';')[0].Split('=')[1];
        Assert.DoesNotContain(value, await response.Content.ReadAsStringAsync());
        await WithDatabase(async db => Assert.False(await db.Set<RefreshToken>().AnyAsync(t => t.TokenHash == value)));
    }

    [Fact]
    public async Task Refresh_rotates_the_token_and_applies_new_permissions()
    {
        var admin = await Admin();
        var role = await CreateRole(admin, "products.view");
        var client = await LoggedIn((await CreateUser(admin, role.Id)).Email);
        await Ok(admin.PutAsJsonAsync($"/api/roles/{role.Id}", new { role.Name, Permissions = new[] { "stock.view" } }));

        await Authenticate(client, await client.PostAsync("/api/auth/refresh", null));
        Assert.Equal(["stock.view"], Permissions(Read(client)));

        await Ok(client.PostAsync("/api/auth/refresh", null));
    }

    [Fact]
    public async Task Reused_token_ends_every_session_only_after_the_tolerance()
    {
        var user = await CreateUser(await Admin());
        var client = Client();
        var stolen = Cookie(await Login(client, user.Email, ApiFixture.Password));
        await Ok(client.PostAsync("/api/auth/refresh", null));

        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshWith(stolen)).StatusCode);
        await Ok(client.PostAsync("/api/auth/refresh", null));

        await WithDatabase(db => db.Set<RefreshToken>().Where(t => t.UserId == user.Id && t.RevokedAt != null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTimeOffset.UtcNow.AddMinutes(-1))));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshWith(stolen)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/auth/refresh", null)).StatusCode);
    }

    [Fact]
    public async Task Expired_or_missing_refresh_token_returns_401()
    {
        var user = await CreateUser(await Admin());
        var client = await LoggedIn(user.Email);
        await WithDatabase(db => db.Set<RefreshToken>().Where(t => t.UserId == user.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.ExpiresAt, DateTimeOffset.UtcNow.AddSeconds(-1))));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/auth/refresh", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client().PostAsync("/api/auth/refresh", null)).StatusCode);
    }

    [Fact]
    public async Task Logout_deactivation_and_password_reset_end_the_session()
    {
        var admin = await Admin();

        await AssertEndsSession((_, client, _) => client.PostAsync("/api/auth/logout", null));
        await AssertEndsSession((id, _, _) => admin.PatchAsync($"/api/users/{id}/deactivate", null));
        await AssertEndsSession((id, _, _) =>
            admin.PutAsJsonAsync($"/api/users/{id}/password", new { NewPassword = "outra-senha" }));

        async Task AssertEndsSession(Func<int, HttpClient, string, Task<HttpResponseMessage>> action)
        {
            var user = await CreateUser(admin);
            var client = Client();
            var cookie = Cookie(await Login(client, user.Email, ApiFixture.Password));
            await Ok(action(user.Id, client, cookie));
            Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshWith(cookie)).StatusCode);
        }
    }

    [Fact]
    public async Task Change_password_requires_the_current_one()
    {
        var user = await CreateUser(await Admin());
        var client = await LoggedIn(user.Email);

        var wrong = await client.PutAsJsonAsync("/api/auth/password", new { CurrentPassword = "errada", NewPassword = "nova-senha" });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        await Ok(client.PutAsJsonAsync("/api/auth/password", new { CurrentPassword = ApiFixture.Password, NewPassword = "nova-senha" }));

        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(Client(), user.Email, ApiFixture.Password)).StatusCode);
        await Ok(Login(Client(), user.Email, "nova-senha"));
    }

    [Fact]
    public async Task Login_attempts_are_limited()
    {
        await using var limited = api.WithWebHostBuilder(b => b.UseSetting("LoginAttemptsPerMinute", "2"));
        var client = limited.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        for (var i = 0; i < 2; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await Login(client, "x@example.com", "errada")).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await Login(client, "x@example.com", "errada")).StatusCode);
    }

    [Fact]
    public async Task Administrator_cannot_lock_themselves_out()
    {
        var admin = await Admin();
        var id = int.Parse(Read(admin).Subject);

        var demote = await admin.PutAsJsonAsync($"/api/users/{id}",
            new { Name = "Admin", Email = ApiFixture.AdminEmail, RoleIds = Array.Empty<int>() });
        Assert.Equal(HttpStatusCode.Conflict, demote.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PatchAsync($"/api/users/{id}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync($"/api/roles/{Role.AdministratorId}",
            new { Name = "X", Permissions = Array.Empty<string>() })).StatusCode);
    }

    [Fact]
    public async Task User_is_updated_and_listed_with_its_roles()
    {
        var admin = await Admin();
        var first = await CreateRole(admin);
        var second = await CreateRole(admin);
        var user = await CreateUser(admin, first.Id);
        var email = $"{Unique()}@example.com";

        await Ok(admin.PutAsJsonAsync($"/api/users/{user.Id}",
            new { Name = "Novo nome", Email = $" {email.ToUpperInvariant()} ", RoleIds = new[] { second.Id } }));

        var page = await admin.GetFromJsonAsync<PagedResponse<UserResponse>>($"/api/users?search={email}");
        var updated = Assert.Single(page!.Items);
        Assert.Equal((user.Id, "Novo nome", email, true), (updated.Id, updated.Name, updated.Email, updated.IsActive));
        Assert.Equal([new UserRoleResponse(second.Id, second.Name)], updated.Roles);
    }

    [Fact]
    public async Task Invalid_and_duplicate_data_is_rejected()
    {
        var admin = await Admin();
        var user = await CreateUser(admin);
        var role = await CreateRole(admin);

        Assert.Equal(HttpStatusCode.Conflict, (await PostUser(admin, user.Email.ToUpperInvariant())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostUser(admin, "sem-arroba")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostUser(admin, $"{Unique()}@example.com", 999999)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PutAsJsonAsync($"/api/users/{user.Id}/password", new { NewPassword = "curta" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PostRole(admin, role.Name)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostRole(admin, Unique(), "nao.existe")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/users/999999")).StatusCode);
    }

    [Fact]
    public async Task Role_list_shows_changes_despite_the_cache()
    {
        var admin = await Admin();
        var role = await CreateRole(admin, "products.view");
        Assert.Contains(await Roles(), r => r.Id == role.Id);

        var name = Unique();
        await Ok(admin.PutAsJsonAsync($"/api/roles/{role.Id}", new { Name = name, Permissions = new[] { "stock.view" } }));

        var updated = (await Roles()).Single(r => r.Id == role.Id);
        Assert.Equal(name, updated.Name);
        Assert.Equal(["stock.view"], updated.Permissions);

        async Task<List<RoleResponse>> Roles() => (await admin.GetFromJsonAsync<List<RoleResponse>>("/api/roles"))!;
    }

    private HttpClient Client(bool handleCookies = true) => api.CreateClient(new WebApplicationFactoryClientOptions
    {
        // O cookie da sessão é Secure: só trafega em https.
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = handleCookies
    });

    private Task<HttpClient> Admin() => LoggedIn(ApiFixture.AdminEmail);

    private async Task<HttpClient> LoggedIn(string email)
    {
        var client = Client();
        await Authenticate(client, await Login(client, email, ApiFixture.Password));
        return client;
    }

    private static async Task Authenticate(HttpClient client, HttpResponseMessage response)
    {
        var session = await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<AccessTokenResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session!.AccessToken);
    }

    private static Task<HttpResponseMessage> Login(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { Email = email, Password = password });

    private static string Cookie(HttpResponseMessage response) =>
        response.EnsureSuccessStatusCode().Headers.GetValues("Set-Cookie").Single().Split(';')[0];

    private Task<HttpResponseMessage> RefreshWith(string cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        request.Headers.Add("Cookie", cookie);
        return Client(handleCookies: false).SendAsync(request);
    }

    private static JsonWebToken Read(HttpClient client) =>
        new(client.DefaultRequestHeaders.Authorization!.Parameter);

    private static IEnumerable<string> Permissions(JsonWebToken token) =>
        token.Claims.Where(c => c.Type == "permission").Select(c => c.Value);

    private static async Task Ok(Task<HttpResponseMessage> response) => (await response).EnsureSuccessStatusCode();

    private static string Unique() => Guid.NewGuid().ToString("N");

    private static Task<HttpResponseMessage> PostUser(HttpClient admin, string email, params int[] roleIds) =>
        admin.PostAsJsonAsync("/api/users", new { Name = "Pessoa", Email = email, ApiFixture.Password, RoleIds = roleIds });

    private static async Task<UserResponse> CreateUser(HttpClient admin, params int[] roleIds) =>
        (await (await PostUser(admin, $"{Unique()}@example.com", roleIds)).EnsureSuccessStatusCode()
            .Content.ReadFromJsonAsync<UserResponse>())!;

    private static Task<HttpResponseMessage> PostRole(HttpClient admin, string name, params string[] permissions) =>
        admin.PostAsJsonAsync("/api/roles", new { Name = name, Permissions = permissions });

    private static async Task<RoleResponse> CreateRole(HttpClient admin, params string[] permissions) =>
        (await (await PostRole(admin, Unique(), permissions)).EnsureSuccessStatusCode()
            .Content.ReadFromJsonAsync<RoleResponse>())!;

    private async Task WithDatabase(Func<DataContext, Task> action)
    {
        using var scope = api.Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<DataContext>());
    }
}
