using System.Linq.Expressions;
using Authentication.Domain.Users;

namespace Authentication.Application.Users;

public record UserRoleResponse(int Id, string Name);

public record UserResponse(int Id, string Name, string Email, bool IsActive, List<UserRoleResponse> Roles)
{
    public static readonly Expression<Func<User, UserResponse>> Projection = u =>
        new UserResponse(u.Id, u.Name, u.Email, u.IsActive,
            u.Roles.OrderBy(r => r.Name).Select(r => new UserRoleResponse(r.Id, r.Name)).ToList());
}
