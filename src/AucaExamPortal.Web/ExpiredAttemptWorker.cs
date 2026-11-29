using AucaExamPortal.Application.Attempts;
using AucaExamPortal.Web.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace AucaExamPortal.Web;

internal sealed class ExpiredAttemptWorker(
    IServiceScopeFactory scopeFactory,
    IHubContext<ExamMonitoringHub> hub,
    TimeProvider clock,
    ILogger<ExpiredAttemptWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval, clock);
        do
        {
            await SubmitExpiredAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SubmitExpiredAsync(CancellationToken stoppingToken)
    {
        // An unhandled exception in a background service stops the whole website. A database hiccup during
        // an exam must not do that, so this round is logged and the next round, 15 seconds later, tries again.
        try
        {
            using var scope = scopeFactory.CreateScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<AttemptService>().SubmitExpiredAttemptsAsync(stoppingToken);
            foreach (var submitted in outcome.Submitted)
            {
                // Both the invigilators' monitor and the student's open exam room learn the time is over.
                var message = new { attemptId = submitted.AttemptId, reference = submitted.SubmissionReference, submittedAt = submitted.SubmittedAt };
                await hub.Clients.Group(ExamMonitoringHub.SessionGroup(submitted.ExamSessionId)).SendAsync("StudentSubmitted", message, stoppingToken);
                await hub.Clients.Group(ExamMonitoringHub.StudentGroup(submitted.AttemptId)).SendAsync("ForceSubmitted", message, stoppingToken);
            }

            if (outcome.Failed > 0)
            {
                logger.LogWarning("{Failed} expired attempts could not be submitted and will be retried", outcome.Failed);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Submitting expired attempts failed. Retrying on the next round");
        }
    }
}
