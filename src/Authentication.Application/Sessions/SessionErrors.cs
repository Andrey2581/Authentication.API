using Authentication.Domain.Errors;

namespace Authentication.Application.Sessions;

public static class SessionErrors
{
    // Mesma mensagem para e-mail inexistente, senha errada e usuário inativo: não revela quem tem conta.
    public static UnauthorizedError InvalidCredentials => new("E-mail ou senha inválidos.");
    public static UnauthorizedError InvalidSession => new("Sessão inválida ou expirada.");
}
