using Authentication.Domain.Errors;

namespace Authentication.Application.Users;

public static class UserErrors
{
    public static NotFoundError NotFound => new("Usuário não encontrado.");
    public static ConflictError DuplicateEmail => new("Já existe um usuário com este e-mail.");
    public static ConflictError OwnAdministratorAccess =>
        new("Você não pode remover o seu próprio acesso de administrador.");
    public static ValidationError InvalidRoles => new("RoleIds", "Um ou mais perfis não existem.");
    public static ValidationError WrongPassword => new("CurrentPassword", "Senha atual incorreta.");
}
