using System.Text.Json.Serialization;
using Authentication.Application.Common;
using Authentication.Domain.Contracts.Command;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Exceptions;
using Authentication.Domain.Roles;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Authentication.Application.Roles.Commands;

public record UpdateRoleCommand(string Name, List<string> Permissions) : IGenericCommand
{
    // Vem da rota, não do corpo da requisição.
    [JsonIgnore]
    public int Id { get; init; }
}

public class UpdateRoleValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(Role.NameMaxLength);
        RuleFor(r => r.Permissions).NotNull();
    }
}

public class UpdateRoleHandler(
    IGenericRepositoryQuery query, IRepository<Role> repository, IRepository<Permission> permissions,
    CacheInvalidator cache)
    : IRequestHandler<UpdateRoleCommand, Result>
{
    public async Task<Result> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await query.Query<Role>(r => r.Permissions)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);
        if (role is null)
            return Result.Fail(RoleErrors.NotFound);
        if (role.IsAdministrator)
            return Result.Fail(RoleErrors.AdministratorIsFixed);

        var rolePermissions = await permissions.GetListByCriteriaAsync(p => request.Permissions.Contains(p.Code));
        if (rolePermissions.Count != request.Permissions.Distinct().Count())
            return Result.Fail(RoleErrors.InvalidPermissions);

        role.Update(request.Name, rolePermissions);

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateRecordException)
        {
            return Result.Fail(RoleErrors.DuplicateName);
        }

        await cache.InvalidateAsync(RoleResponse.CacheTag);

        return Result.Ok();
    }
}
