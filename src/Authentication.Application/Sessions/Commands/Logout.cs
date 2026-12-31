using Authentication.Domain.Contracts.Command;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Sessions;
using FluentResults;
using FluentValidation;
using MediatR;

namespace Authentication.Application.Sessions.Commands;

public record LogoutCommand(string RefreshToken) : IGenericCommand;

public class LogoutValidator : AbstractValidator<LogoutCommand>
{
    public LogoutValidator()
    {
        RuleFor(c => c.RefreshToken).NotEmpty();
    }
}

public class LogoutHandler(IRepository<RefreshToken> repository, SessionService sessions)
    : IRequestHandler<LogoutCommand, Result>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var token = await sessions.FindAsync(request.RefreshToken);
        if (token is not null)
        {
            token.Revoke();
            await repository.SaveChangesAsync(cancellationToken);
        }

        return Result.Ok();
    }
}
