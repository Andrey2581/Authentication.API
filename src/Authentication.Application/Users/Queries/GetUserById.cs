using Authentication.Domain.Contracts.Query;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Users;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Authentication.Application.Users.Queries;

public record GetUserByIdQuery(int Id) : IGenericQuery<UserResponse>;

public class GetUserByIdHandler(IGenericRepositoryQuery repository)
    : IRequestHandler<GetUserByIdQuery, Result<UserResponse>>
{
    public async Task<Result<UserResponse>> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var user = await repository.QueryAsNoTracking<User>()
            .Where(u => u.Id == request.Id)
            .Select(UserResponse.Projection)
            .FirstOrDefaultAsync(cancellationToken);

        return user is null ? Result.Fail(UserErrors.NotFound) : user;
    }
}
