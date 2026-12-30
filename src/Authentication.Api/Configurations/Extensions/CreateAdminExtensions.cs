using Authentication.Application.Users.Commands;
using Authentication.Domain.Contracts.Mediator;
using Authentication.Domain.Roles;

namespace Authentication.Api.Configurations.Extensions;

// Cria um administrador pelo terminal: o primeiro usuário não tem como ser criado pela API, que exige login.
public static class CreateAdminExtensions
{
    public static async Task<int> CreateAdminAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IMediatorHandler>().SendCommand(
            new CreateUserCommand(Ask("Nome"), Ask("E-mail"), Ask("Senha (mínimo 8 caracteres)"), [Role.AdministratorId]));

        Console.WriteLine(result.IsSuccess
            ? "Administrador criado."
            : string.Join(Environment.NewLine, result.Errors.Select(e => e.Message)));

        return result.IsSuccess ? 0 : 1;
    }

    private static string Ask(string label)
    {
        Console.Write($"{label}: ");
        return Console.ReadLine() ?? "";
    }
}
