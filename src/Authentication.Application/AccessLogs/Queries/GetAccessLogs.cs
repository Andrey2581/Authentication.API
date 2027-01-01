using Authentication.Application.Common;
using Authentication.Domain.AccessLogs;
using Authentication.Domain.Contracts.Query;
using Authentication.Domain.Contracts.Repositories;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Authentication.Application.AccessLogs.Queries;

// From entra no período; To, não.
public record GetAccessLogsQuery(
    string? Search, AccessEvent? Event, DateTimeOffset? From, DateTimeOffset? To, int Page = 1, int PageSize = 20)
    : IGenericQuery<PagedResponse<AccessLogResponse>>;

public class GetAccessLogsValidator : AbstractValidator<GetAccessLogsQuery>
{
    public GetAccessLogsValidator()
    {
        RuleFor(q => q.Page).ValidPage();
        RuleFor(q => q.PageSize).ValidPageSize();
    }
}

public class GetAccessLogsHandler(IGenericRepositoryQuery repository)
    : IRequestHandler<GetAccessLogsQuery, Result<PagedResponse<AccessLogResponse>>>
{
    public async Task<Result<PagedResponse<AccessLogResponse>>> Handle(GetAccessLogsQuery request,
        CancellationToken cancellationToken)
    {
        var query = repository.QueryAsNoTracking<AccessLog>();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            query = query.Where(l => l.IpAddress == search
                || l.User != null && (l.User.Name.Contains(search) || l.User.Email.Contains(search)));
        }

        if (request.Event is not null)
            query = query.Where(l => l.Event == request.Event);

        if (request.From is not null)
            query = query.Where(l => l.CreatedAt >= request.From);

        if (request.To is not null)
            query = query.Where(l => l.CreatedAt < request.To);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(l => l.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(AccessLogResponse.Projection)
            .ToListAsync(cancellationToken);

        return new PagedResponse<AccessLogResponse>(items, request.Page, request.PageSize, totalCount);
    }
}
