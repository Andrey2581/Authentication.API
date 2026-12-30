using Authentication.Domain.Errors;

namespace Authentication.Application.Roles;

public static class RoleErrors
{
    public static NotFoundError NotFound => new("Perfil não encontrado.");
    public static ConflictError DuplicateName => new("Já existe um perfil com este nome.");
    public static ConflictError AdministratorIsFixed => new("O perfil de administrador não pode ser alterado.");
    public static ValidationError InvalidPermissions => new("Permissions", "Uma ou mais permissões não existem.");
}
