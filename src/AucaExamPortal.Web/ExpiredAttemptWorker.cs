using AucaExamPortal.Application.Attempts;

namespace AucaExamPortal.Web;

internal sealed class ExpiredAttemptWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider clock) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval, clock);
        do
        {
            using var scope = scopeFactory.CreateScope();
            var attemptService = scope.ServiceProvider.GetRequiredService<AttemptService>();
            await attemptService.SubmitExpiredAttemptsAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
