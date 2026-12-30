using Authentication.Domain.Roles;
using Authentication.Domain.Users;

namespace Authentication.Application.Users;

public static class UserIncludes
{
    public const string RolesWithPermissions = $"{nameof(User.Roles)}.{nameof(Role.Permissions)}";
}
