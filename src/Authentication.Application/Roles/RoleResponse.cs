using System.Linq.Expressions;
using Authentication.Domain.Roles;

namespace Authentication.Application.Roles;

public record RoleResponse(int Id, string Name, bool IsAdministrator, List<string> Permissions)
{
    public const string CacheTag = "roles";

    public static readonly Expression<Func<Role, RoleResponse>> Projection = r =>
        new RoleResponse(r.Id, r.Name, r.IsAdministrator,
            r.Permissions.OrderBy(p => p.Code).Select(p => p.Code).ToList());
}
