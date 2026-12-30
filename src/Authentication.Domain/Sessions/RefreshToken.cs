using Authentication.Domain.SeedWorks;

namespace Authentication.Domain.Sessions;

// Guarda somente o hash: quem ler o banco não consegue usar a sessão de ninguém.
public class RefreshToken(int userId, string tokenHash, DateTimeOffset expiresAt) : EntityInt32, IAggregateRoot
{
    public int UserId { get; private set; } = userId;
    public string TokenHash { get; private set; } = tokenHash;
    public DateTimeOffset ExpiresAt { get; private set; } = expiresAt;
    public DateTimeOffset? RevokedAt { get; private set; }

    public void Revoke()
    {
        RevokedAt ??= DateTimeOffset.UtcNow;
    }
}
