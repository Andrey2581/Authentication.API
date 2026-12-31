using Authentication.Application.Users;
using Authentication.Domain.Contracts.Command;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Contracts.Security;
using Authentication.Domain.Exceptions;
using Authentication.Domain.Users;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Authentication.Application.Sessions.Commands;

public record RefreshSessionCommand(string RefreshToken) : IGenericCommand<SessionResponse>;

public class RefreshSessionValidator : AbstractValidator<RefreshSessionCommand>
{
    public RefreshSessionValidator()
    {
        RuleFor(c => c.RefreshToken).NotEmpty();
    }
}

public class RefreshSessionHandler(
    IGenericRepositoryQuery query, IRepository<User> repository, SessionService sessions, IAccessRevocation access)
    : IRequestHandler<RefreshSessionCommand, Result<SessionResponse>>
{
    // Duas abas podem renovar quase juntas; só depois disso o reuso é tratado como roubo.
    private static readonly TimeSpan ReuseTolerance = TimeSpan.FromSeconds(30);

    public async Task<Result<SessionResponse>> Handle(RefreshSessionCommand request, CancellationToken cancellationToken)
    {
        var token = await sessions.FindAsync(request.RefreshToken);
        if (token is null || token.ExpiresAt <= DateTimeOffset.UtcNow)
            return Result.Fail(SessionErrors.InvalidSession);

        if (token.RevokedAt is not null)
        {
            if (token.RevokedAt < DateTimeOffset.UtcNow - ReuseTolerance)
            {
                await sessions.RevokeAllAsync(token.UserId);
                await repository.SaveChangesAsync(cancellationToken);
                await access.RevokeAsync(token.UserId);
            }

            return Result.Fail(SessionErrors.InvalidSession);
        }

        var user = await query.QueryIncludeStringProperties<User>(UserIncludes.RolesWithPermissions)
            .SingleAsync(u => u.Id == token.UserId, cancellationToken);
        if (!user.IsActive)
            return Result.Fail(SessionErrors.InvalidSession);

        token.Revoke();
        var session = await sessions.CreateAsync(user, cancellationToken);

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyException)
        {
            return Result.Fail(SessionErrors.InvalidSession);
        }

        return session;
    }
}
