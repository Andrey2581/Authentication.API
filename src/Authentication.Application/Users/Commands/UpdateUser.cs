using System.Text.Json.Serialization;
using Authentication.Domain.Contracts.Command;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Contracts.Security;
using Authentication.Domain.Exceptions;
using Authentication.Domain.Roles;
using Authentication.Domain.Users;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Authentication.Application.Users.Commands;

public record UpdateUserCommand(string Name, string Email, List<int> RoleIds) : IGenericCommand
{
    // Vem da rota, não do corpo da requisição.
    [JsonIgnore]
    public int Id { get; init; }

    // Vem do token de quem está logado.
    [JsonIgnore]
    public int CurrentUserId { get; init; }
}

public class UpdateUserValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserValidator()
    {
        RuleFor(u => u.Name).UserName();
        RuleFor(u => u.Email).UserEmail();
        RuleFor(u => u.RoleIds).NotNull();
    }
}

public class UpdateUserHandler(
    IGenericRepositoryQuery query, IRepository<User> repository, IRepository<Role> roles, IAccessRevocation access)
    : IRequestHandler<UpdateUserCommand, Result>
{
    public async Task<Result> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await query.Query<User>(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken);
        if (user is null)
            return Result.Fail(UserErrors.NotFound);

        var userRoles = await roles.GetListByCriteriaAsync(r => request.RoleIds.Contains(r.Id));
        if (userRoles.Count != request.RoleIds.Distinct().Count())
            return Result.Fail(UserErrors.InvalidRoles);

        // Garante que sempre reste um administrador: o que está fazendo a alteração.
        if (user.Id == request.CurrentUserId && !userRoles.Any(r => r.IsAdministrator))
            return Result.Fail(UserErrors.OwnAdministratorAccess);

        user.Update(request.Name, request.Email);
        user.SetRoles(userRoles);

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateRecordException)
        {
            return Result.Fail(UserErrors.DuplicateEmail);
        }

        await access.RevokeAsync(user.Id);

        return Result.Ok();
    }
}
