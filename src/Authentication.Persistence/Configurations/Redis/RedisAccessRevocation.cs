using Authentication.Domain.Contracts.Security;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Authentication.Persistence.Configurations.Redis;

public class RedisAccessRevocation(IConnectionMultiplexer redis, ILogger<RedisAccessRevocation> logger)
    : IAccessRevocation
{
    // Precisa durar mais que o token de acesso (15 minutos): depois disso não há o que invalidar.
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(20);

    public async Task RevokeAsync(params int[] userIds)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        try
        {
            // O Gateway.API lê esta chave: mudar o nome ou o formato exige mudar lá também.
            await Task.WhenAll(userIds.Select(id =>
                redis.GetDatabase().StringSetAsync($"revoked:{id}", now, Lifetime)));
        }
        catch (Exception exception) when (exception is RedisException or TimeoutException)
        {
            // A mudança já está no banco: o token antigo ainda vale, mas não poderá ser renovado.
            logger.LogError(exception, "Tokens dos usuários {UserIds} não foram invalidados", userIds);
        }
    }
}
