using Authentication.Application.Common;
using Authentication.Domain.Contracts.Query;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Users;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Authentication.Application.Users.Queries;

public record GetUsersQuery(string? Search, bool? IsActive, int Page = 1, int PageSize = 20)
    : IGenericQuery<PagedResponse<UserResponse>>;

public class GetUsersValidator : AbstractValidator<GetUsersQuery>
{
    public GetUsersValidator()
    {
        RuleFor(q => q.Page).ValidPage();
        RuleFor(q => q.PageSize).ValidPageSize();
    }
}

public class GetUsersHandler(IGenericRepositoryQuery repository)
    : IRequestHandler<GetUsersQuery, Result<PagedResponse<UserResponse>>>
{
    public async Task<Result<PagedResponse<UserResponse>>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var query = repository.QueryAsNoTracking<User>();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            query = query.Where(u => u.Name.Contains(search) || u.Email.Contains(search));
        }

        if (request.IsActive is not null)
            query = query.Where(u => u.IsActive == request.IsActive);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(u => u.Name).ThenBy(u => u.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(UserResponse.Projection)
            .ToListAsync(cancellationToken);

        return new PagedResponse<UserResponse>(items, request.Page, request.PageSize, totalCount);
    }
}
