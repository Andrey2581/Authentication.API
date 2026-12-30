using Authentication.Domain.Contracts.Query;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Roles;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Authentication.Application.Roles.Queries;

public record GetPermissionsQuery : IGenericQuery<List<PermissionResponse>>;

public class GetPermissionsHandler(IGenericRepositoryQuery repository)
    : IRequestHandler<GetPermissionsQuery, Result<List<PermissionResponse>>>
{
    public async Task<Result<List<PermissionResponse>>> Handle(GetPermissionsQuery request,
        CancellationToken cancellationToken)
    {
        return await repository.QueryAsNoTracking<Permission>()
            .OrderBy(p => p.Code)
            .Select(p => new PermissionResponse(p.Code, p.Description))
            .ToListAsync(cancellationToken);
    }
}
