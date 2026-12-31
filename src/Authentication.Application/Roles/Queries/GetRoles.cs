using Authentication.Domain.Contracts.Query;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Roles;
using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace Authentication.Application.Roles.Queries;

public record GetRolesQuery : IGenericQuery<List<RoleResponse>>;

public class GetRolesHandler(IGenericRepositoryQuery repository, HybridCache cache)
    : IRequestHandler<GetRolesQuery, Result<List<RoleResponse>>>
{
    public async Task<Result<List<RoleResponse>>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
    {
        return await cache.GetOrCreateAsync("roles", async token =>
            await repository.QueryAsNoTracking<Role>()
                .OrderBy(r => r.Name)
                .Select(RoleResponse.Projection)
                .ToListAsync(token),
            tags: [RoleResponse.CacheTag], cancellationToken: cancellationToken);
    }
}
