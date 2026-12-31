using Authentication.Domain.Contracts.Query;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Roles;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace Authentication.Application.Roles.Queries;

public record GetPermissionsQuery : IGenericQuery<List<PermissionResponse>>;

public class GetPermissionsHandler(IGenericRepositoryQuery repository, HybridCache cache)
    : IRequestHandler<GetPermissionsQuery, Result<List<PermissionResponse>>>
{
    public async Task<Result<List<PermissionResponse>>> Handle(GetPermissionsQuery request,
        CancellationToken cancellationToken)
    {
        return await cache.GetOrCreateAsync("permissions", async token =>
            await repository.QueryAsNoTracking<Permission>()
                .OrderBy(p => p.Code)
                .Select(p => new PermissionResponse(p.Code, p.Description))
                .ToListAsync(token),
            cancellationToken: cancellationToken);
    }
}
