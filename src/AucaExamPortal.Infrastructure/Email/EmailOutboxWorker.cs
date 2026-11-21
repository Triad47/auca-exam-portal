using System.Net;
using System.Net.Mail;
using AucaExamPortal.Domain.Notifications;
using AucaExamPortal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AucaExamPortal.Infrastructure.Email;

internal sealed class EmailOutboxWorker(
    IServiceScopeFactory scopeFactory, IOptions<EmailOptions> options, TimeProvider clock, ILogger<EmailOutboxWorker> logger)
    : BackgroundService
{
    private const int BatchSize = 20;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval, clock);
        do
        {
            await SendWaitingAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SendWaitingAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var waiting = await db.EmailMessages
            .Where(m => m.SentAt == null && m.Attempts < EmailMessage.MaxAttempts)
            .OrderBy(m => m.Id)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var message in waiting)
        {
            if (string.IsNullOrWhiteSpace(options.Value.Host))
            {
                logger.LogInformation("Email to {To}: {Subject}", message.To, message.Subject);
                message.MarkSent(clock.GetUtcNow());
                continue;
            }

            try
            {
                await SendAsync(message.To, message.Subject, message.Body, cancellationToken);
                message.MarkSent(clock.GetUtcNow());
            }
            catch (SmtpException exception)
            {
                logger.LogWarning(exception, "Could not send email {EmailId} to {To}. It will be retried", message.Id, message.To);
                message.MarkFailed(exception.Message);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var client = new SmtpClient(settings.Host, settings.Port) { EnableSsl = settings.EnableSsl };
        if (!string.IsNullOrEmpty(settings.UserName))
        {
            client.Credentials = new NetworkCredential(settings.UserName, settings.Password);
        }

        using var mail = new MailMessage(settings.From, to, subject, body);
        await client.SendMailAsync(mail, cancellationToken);
    }
}
