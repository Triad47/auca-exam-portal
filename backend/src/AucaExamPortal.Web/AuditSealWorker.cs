using AucaExamPortal.Application.Auditing;

namespace AucaExamPortal.Web;

// Seals new audit entries into the hash chain. Only one copy runs, which is what keeps the chain in one line.
internal sealed class AuditSealWorker(IServiceScopeFactory scopeFactory, TimeProvider clock, ILogger<AuditSealWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval, clock);
        do
        {
            // A database hiccup must not stop the website; unsealed entries are picked up on the next round.
            try
            {
                using var scope = scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<AuditLog>().SealPendingAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Sealing audit entries failed. Retrying on the next round");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
