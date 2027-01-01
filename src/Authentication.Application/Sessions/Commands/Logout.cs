using System.Text.Json.Serialization;
using Authentication.Domain.AccessLogs;
using Authentication.Domain.Contracts.Command;
using Authentication.Domain.Contracts.Repositories;
using FluentResults;
using FluentValidation;
using MediatR;

namespace Authentication.Application.Sessions.Commands;

public record LogoutCommand(string RefreshToken) : IGenericCommand
{
    // Vem da conexão, não do corpo da requisição.
    [JsonIgnore]
    public AccessOrigin Origin { get; init; } = new();
}

public class LogoutValidator : AbstractValidator<LogoutCommand>
{
    public LogoutValidator()
    {
        RuleFor(c => c.RefreshToken).NotEmpty();
    }
}

public class LogoutHandler(IRepository<AccessLog> accessLogs, SessionService sessions)
    : IRequestHandler<LogoutCommand, Result>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var token = await sessions.FindAsync(request.RefreshToken);
        if (token is { RevokedAt: null })
        {
            token.Revoke();
            await accessLogs.AddAsync(new AccessLog(AccessEvent.Logout, token.UserId, request.Origin));
            await accessLogs.SaveChangesAsync(cancellationToken);
        }

        return Result.Ok();
    }
}
