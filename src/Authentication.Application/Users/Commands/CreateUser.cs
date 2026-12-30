using Authentication.Domain.Contracts.Command;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Exceptions;
using Authentication.Domain.Roles;
using Authentication.Domain.Users;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Authentication.Application.Users.Commands;

public record CreateUserCommand(string Name, string Email, string Password, List<int> RoleIds)
    : IGenericCommand<UserResponse>;

public class CreateUserValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserValidator()
    {
        RuleFor(u => u.Name).UserName();
        RuleFor(u => u.Email).UserEmail();
        RuleFor(u => u.Password).NewPassword();
        RuleFor(u => u.RoleIds).NotNull();
    }
}

public class CreateUserHandler(IRepository<User> repository, IRepository<Role> roles, IPasswordHasher<User> hasher)
    : IRequestHandler<CreateUserCommand, Result<UserResponse>>
{
    public async Task<Result<UserResponse>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var userRoles = await roles.GetListByCriteriaAsync(r => request.RoleIds.Contains(r.Id));
        if (userRoles.Count != request.RoleIds.Distinct().Count())
            return Result.Fail(UserErrors.InvalidRoles);

        var user = new User(request.Name, request.Email);
        user.SetPasswordHash(hasher.HashPassword(user, request.Password));
        user.SetRoles(userRoles);
        await repository.AddAsync(user);

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateRecordException)
        {
            return Result.Fail(UserErrors.DuplicateEmail);
        }

        return UserResponse.Projection.Compile()(user);
    }
}
