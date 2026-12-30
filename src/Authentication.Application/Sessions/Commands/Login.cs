using Authentication.Application.Users;
using Authentication.Domain.Contracts.Command;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Users;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Authentication.Application.Sessions.Commands;

public record LoginCommand(string Email, string Password) : IGenericCommand<SessionResponse>;

public class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(c => c.Email).NotEmpty().MaximumLength(User.EmailMaxLength);
        RuleFor(c => c.Password).NotEmpty().MaximumLength(UserValidationRules.PasswordMaxLength);
    }
}

public class LoginHandler(
    IGenericRepositoryQuery query, IRepository<User> repository, IPasswordHasher<User> hasher, SessionService sessions)
    : IRequestHandler<LoginCommand, Result<SessionResponse>>
{
    private static readonly string UnknownUserHash =
        new PasswordHasher<User>().HashPassword(null!, Guid.NewGuid().ToString());

    public async Task<Result<SessionResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);
        var user = await query.QueryIncludeStringProperties<User>(UserIncludes.RolesWithPermissions)
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        // Confere uma senha mesmo sem usuário, para o tempo de resposta não revelar quais e-mails existem.
        var verification = hasher.VerifyHashedPassword(user!, user?.PasswordHash ?? UnknownUserHash, request.Password);
        if (user is not { IsActive: true } || verification == PasswordVerificationResult.Failed)
            return Result.Fail(SessionErrors.InvalidCredentials);

        var session = await sessions.CreateAsync(user, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        return session;
    }
}
