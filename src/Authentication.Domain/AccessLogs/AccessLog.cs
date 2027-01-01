using Authentication.Domain.SeedWorks;
using Authentication.Domain.Users;

namespace Authentication.Domain.AccessLogs;

public class AccessLog : EntityInt32, IAggregateRoot
{
    public const int IpAddressMaxLength = 45;
    public const int UserAgentMaxLength = 300;

    // Nulo quando o e-mail não existe. O texto digitado não é guardado: às vezes é a senha, no campo errado.
    public int? UserId { get; private set; }
    public User? User { get; private set; }
    public AccessEvent Event { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;

    private AccessLog() { }

    public AccessLog(AccessEvent accessEvent, int? userId, AccessOrigin origin)
    {
        Event = accessEvent;
        UserId = userId;
        IpAddress = origin.IpAddress;
        // O navegador envia o que quiser neste cabeçalho.
        UserAgent = origin.UserAgent?[..Math.Min(origin.UserAgent.Length, UserAgentMaxLength)];
    }
}
