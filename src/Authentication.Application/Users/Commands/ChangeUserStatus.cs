using Authentication.Application.Sessions;
using Authentication.Domain.Contracts.Command;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Users;
using FluentResults;
using MediatR;

namespace Authentication.Application.Users.Commands;

public record ChangeUserStatusCommand(int Id, bool IsActive, int CurrentUserId) : IGenericCommand;

public class ChangeUserStatusHandler(IRepository<User> repository, SessionService sessions)
    : IRequestHandler<ChangeUserStatusCommand, Result>
{
    public async Task<Result> Handle(ChangeUserStatusCommand request, CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdAsync(request.Id);
        if (user is null)
            return Result.Fail(UserErrors.NotFound);

        if (!request.IsActive)
        {
            if (user.Id == request.CurrentUserId)
                return Result.Fail(UserErrors.OwnAdministratorAccess);

            await sessions.RevokeAllAsync(user.Id);
        }

        user.ChangeStatus(request.IsActive);
        await repository.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
