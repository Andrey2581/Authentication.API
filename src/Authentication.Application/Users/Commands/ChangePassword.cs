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

public record ChangePasswordCommand(string CurrentPassword, string NewPassword) : IGenericCommand
{
    // Vem do token de quem está logado.
    [JsonIgnore]
    public int UserId { get; init; }
}

public class ChangePasswordValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordValidator()
    {
        RuleFor(c => c.CurrentPassword).NotEmpty().MaximumLength(UserValidationRules.PasswordMaxLength);
        RuleFor(c => c.NewPassword).NewPassword();
    }
}

public class ChangePasswordHandler(
    IRepository<User> repository, IPasswordHasher<User> hasher, SessionService sessions, IAccessRevocation access)
    : IRequestHandler<ChangePasswordCommand, Result>
{
    public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdAsync(request.UserId);
        if (user is not { IsActive: true })
            return Result.Fail(SessionErrors.InvalidSession);

        if (hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
            return Result.Fail(UserErrors.WrongPassword);

        user.SetPasswordHash(hasher.HashPassword(user, request.NewPassword));
        await sessions.RevokeAllAsync(user.Id);
        await repository.SaveChangesAsync(cancellationToken);
        await access.RevokeAsync(user.Id);

        return Result.Ok();
    }
}
