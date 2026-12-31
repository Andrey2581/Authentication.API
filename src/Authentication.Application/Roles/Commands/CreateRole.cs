using Authentication.Application.Common;
using Authentication.Domain.Contracts.Command;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Exceptions;
using Authentication.Domain.Roles;
using FluentResults;
using FluentValidation;
using MediatR;

namespace Authentication.Application.Roles.Commands;

public record CreateRoleCommand(string Name, List<string> Permissions) : IGenericCommand<RoleResponse>;

public class CreateRoleValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(Role.NameMaxLength);
        RuleFor(r => r.Permissions).NotNull();
    }
}

public class CreateRoleHandler(
    IRepository<Role> repository, IRepository<Permission> permissions, CacheInvalidator cache)
    : IRequestHandler<CreateRoleCommand, Result<RoleResponse>>
{
    public async Task<Result<RoleResponse>> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        var rolePermissions = await permissions.GetListByCriteriaAsync(p => request.Permissions.Contains(p.Code));
        if (rolePermissions.Count != request.Permissions.Distinct().Count())
            return Result.Fail(RoleErrors.InvalidPermissions);

        var role = new Role(request.Name);
        role.SetPermissions(rolePermissions);
        await repository.AddAsync(role);

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateRecordException)
        {
            return Result.Fail(RoleErrors.DuplicateName);
        }

        await cache.InvalidateAsync(RoleResponse.CacheTag);

        return RoleResponse.Projection.Compile()(role);
    }
}
