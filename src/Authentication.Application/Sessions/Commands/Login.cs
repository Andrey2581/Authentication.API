using System.Text.Json.Serialization;
using Authentication.Application.Users;
using Authentication.Domain.AccessLogs;
using Authentication.Domain.Contracts.Command;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Contracts.Security;
using Authentication.Domain.Users;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Authentication.Application.Sessions.Commands;

public record LoginCommand(string Email, string Password) : IGenericCommand<SessionResponse>
{
    // Vem da conexão, não do corpo da requisição.
    [JsonIgnore]
    public AccessOrigin Origin { get; init; } = new();
}

public class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(c => c.Email).NotEmpty().MaximumLength(User.EmailMaxLength);
        RuleFor(c => c.Password).NotEmpty().MaximumLength(UserValidationRules.PasswordMaxLength);
    }
}

public class LoginHandler(
    IGenericRepositoryQuery query, IRepository<AccessLog> accessLogs, IPasswordHasher<User> hasher,
    SessionService sessions, ILoginAttempts attempts)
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
        // Pelo mesmo motivo, conta a tentativa também quando o e-mail não existe (usuário 0).
        var attempt = await attempts.RegisterAsync(user?.Id ?? 0);

        if (user is not { IsActive: true } || verification == PasswordVerificationResult.Failed || attempt.IsBlocked)
        {
            var blocked = user is not null && (attempt.IsBlocked || attempt.IsLast);
            await accessLogs.AddAsync(
                new AccessLog(blocked ? AccessEvent.Blocked : AccessEvent.Failed, user?.Id, request.Origin));
            await accessLogs.SaveChangesAsync(cancellationToken);

            return Result.Fail(SessionErrors.InvalidCredentials);
        }

        var session = await sessions.CreateAsync(user, cancellationToken);
        await accessLogs.AddAsync(new AccessLog(AccessEvent.Login, user.Id, request.Origin));
        await accessLogs.SaveChangesAsync(cancellationToken);
        await attempts.ClearAsync(user.Id);

        return session;
    }
}
