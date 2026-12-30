using System.Security.Cryptography;
using System.Text;
using Authentication.Domain.Contracts.Repositories;
using Authentication.Domain.Roles;
using Authentication.Domain.Sessions;
using Authentication.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Authentication.Application.Sessions;

public class SessionService(
    JwtSettings jwt, IGenericRepositoryQuery query, IRepository<RefreshToken> refreshTokens)
{
    public const string AdministratorRole = "admin";

    private static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

    // Não salva: quem chama grava tudo junto. Exige user com Roles.Permissions carregados.
    public async Task<SessionResponse> CreateAsync(User user, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var permissions = user.IsAdministrator
            ? await query.QueryAsNoTracking<Permission>().Select(p => p.Code).ToListAsync(cancellationToken)
            : user.Roles.SelectMany(r => r.Permissions).Select(p => p.Code).Distinct().ToList();

        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
            [JwtRegisteredClaimNames.Name] = user.Name,
            ["permission"] = permissions
        };
        if (user.IsAdministrator)
            claims["role"] = AdministratorRole;

        var accessToken = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = (now + AccessTokenLifetime).UtcDateTime,
            Claims = claims,
            SigningCredentials = new SigningCredentials(jwt.SigningKey, SecurityAlgorithms.EcdsaSha256)
        });

        // shortcut: tokens expirados ficam na tabela; criar uma limpeza periódica quando o volume incomodar.
        var refreshToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        await refreshTokens.AddAsync(new RefreshToken(user.Id, Hash(refreshToken), now + RefreshTokenLifetime));

        return new SessionResponse(accessToken, now + AccessTokenLifetime, refreshToken, now + RefreshTokenLifetime);
    }

    public Task<RefreshToken?> FindAsync(string refreshToken)
    {
        var hash = Hash(refreshToken);
        return refreshTokens.GetByCriteriaAsync(t => t.TokenHash == hash);
    }

    // Não salva: quem chama grava tudo junto.
    public async Task RevokeAllAsync(int userId)
    {
        foreach (var token in await refreshTokens.GetListByCriteriaAsync(t => t.UserId == userId && t.RevokedAt == null))
            token.Revoke();
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
