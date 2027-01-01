using System.Text.Json.Serialization;
using Authentication.Application.Sessions;
using Authentication.Domain.Contracts.Command;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Contracts.Security;
using Authentication.Domain.Users;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Authentication.Application.Users.Commands;

public record ResetPasswordCommand(string NewPassword) : IGenericCommand
{
    // Vem da rota, não do corpo da requisição.
    [JsonIgnore]
    public int UserId { get; init; }
}

public class ResetPasswordValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordValidator()
    {
        RuleFor(c => c.NewPassword).NewPassword();
    }
}

public class ResetPasswordHandler(
    IRepository<User> repository, IPasswordHasher<User> hasher, SessionService sessions, IAccessRevocation access,
    ILoginAttempts attempts)
    : IRequestHandler<ResetPasswordCommand, Result>
{
    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdAsync(request.UserId);
        if (user is null)
            return Result.Fail(UserErrors.NotFound);

        user.SetPasswordHash(hasher.HashPassword(user, request.NewPassword));
        await sessions.RevokeAllAsync(user.Id);
        await repository.SaveChangesAsync(cancellationToken);
        await access.RevokeAsync(user.Id);
        // Quem errou a senha até bloquear a conta já pode usar a nova.
        await attempts.ClearAsync(user.Id);

        return Result.Ok();
    }
}
