using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Authentication.Application.Sessions;

// Chave assimétrica: só esta API assina tokens; as outras recebem apenas a chave pública para conferir.
public class JwtSettings
{
    public string Issuer { get; }
    public string Audience { get; }
    public ECDsaSecurityKey SigningKey { get; }

    public JwtSettings(IConfiguration configuration)
    {
        Issuer = Required(configuration, "Jwt:Issuer");
        Audience = Required(configuration, "Jwt:Audience");

        var key = ECDsa.Create();
        key.ImportPkcs8PrivateKey(Convert.FromBase64String(Required(configuration, "Jwt:PrivateKey")), out _);
        SigningKey = new ECDsaSecurityKey(key);
    }

    private static string Required(IConfiguration configuration, string name) =>
        configuration[name] ?? throw new InvalidOperationException($"{name} não configurada. Veja o README.");
}
