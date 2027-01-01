using Authentication.Domain.AccessLogs;
using Authentication.Domain.Sessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Authentication.Persistence.Configurations.SqlServer;

// Apaga, ao iniciar e uma vez por dia, o que não precisa mais ser guardado.
public class DataRetentionService(IServiceScopeFactory scopes, ILogger<DataRetentionService> logger) : BackgroundService
{
    // Prazo do artigo 15 do Marco Civil da Internet (Lei 12.965/2014). A página de privacidade da UI informa o mesmo.
    private const int AccessLogMonths = 6;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromDays(1));
        do
        {
            try
            {
                await CleanAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Dados vencidos não foram apagados; nova tentativa amanhã");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task CleanAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<DataContext>();
        var now = DateTimeOffset.UtcNow;
        var oldest = now.AddMonths(-AccessLogMonths);

        var logs = await database.Set<AccessLog>().Where(l => l.CreatedAt < oldest).ExecuteDeleteAsync(cancellationToken);
        // Só os vencidos: um token revogado e ainda no prazo serve para perceber que foi roubado.
        var tokens = await database.Set<RefreshToken>().Where(t => t.ExpiresAt < now).ExecuteDeleteAsync(cancellationToken);

        logger.LogInformation("Apagados {Logs} registros de acesso e {Tokens} sessões vencidas", logs, tokens);
    }
}
