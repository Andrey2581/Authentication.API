using Authentication.Domain.Contracts.Security;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Authentication.Persistence.Configurations.Redis;

public class RedisLoginAttempts(IConnectionMultiplexer redis, ILogger<RedisLoginAttempts> logger) : ILoginAttempts
{
    private const int Limit = 10;
    private const int BlockSeconds = 15 * 60;

    // Num script só, para a chave nunca ficar sem prazo. Depois do limite o prazo não é renovado:
    // insistir não prolonga o bloqueio.
    private const string Script = """
        local count = redis.call('INCR', KEYS[1])
        if count <= tonumber(ARGV[1]) then redis.call('EXPIRE', KEYS[1], ARGV[2]) end
        return count
        """;

    public async Task<LoginAttempt> RegisterAsync(int userId)
    {
        try
        {
            var count = (long)await redis.GetDatabase().ScriptEvaluateAsync(Script, [Key(userId)], [Limit, BlockSeconds]);

            return new LoginAttempt(count > Limit, count == Limit);
        }
        catch (Exception exception) when (exception is RedisException or TimeoutException)
        {
            // Sem o Redis ninguém fica impedido de entrar; o limite de tentativas por minuto continua valendo.
            logger.LogError(exception, "Tentativa de login não foi contada");
            return new LoginAttempt(false, false);
        }
    }

    public async Task ClearAsync(int userId)
    {
        try
        {
            await redis.GetDatabase().KeyDeleteAsync(Key(userId));
        }
        catch (Exception exception) when (exception is RedisException or TimeoutException)
        {
            logger.LogWarning(exception, "Tentativas de login do usuário {UserId} não foram zeradas", userId);
        }
    }

    private static RedisKey Key(int userId) => $"login-attempts:{userId}";
}
