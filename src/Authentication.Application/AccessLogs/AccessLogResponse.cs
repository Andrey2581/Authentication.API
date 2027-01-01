using System.Linq.Expressions;
using Authentication.Domain.AccessLogs;

namespace Authentication.Application.AccessLogs;

public record AccessLogResponse(
    int Id,
    AccessEvent Event,
    string? UserName,
    string? UserEmail,
    string? IpAddress,
    string? UserAgent,
    DateTimeOffset CreatedAt)
{
    public static readonly Expression<Func<AccessLog, AccessLogResponse>> Projection = l => new AccessLogResponse(
        l.Id, l.Event, l.User == null ? null : l.User.Name, l.User == null ? null : l.User.Email,
        l.IpAddress, l.UserAgent, l.CreatedAt);
}
