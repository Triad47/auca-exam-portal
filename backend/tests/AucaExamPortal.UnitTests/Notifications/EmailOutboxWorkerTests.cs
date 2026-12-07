using AucaExamPortal.Domain.Notifications;
using AucaExamPortal.Infrastructure.Email;
using AucaExamPortal.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AucaExamPortal.UnitTests.Notifications;

public sealed class EmailOutboxWorkerTests
{
    [Fact]
    public async Task StartAsync_NoSmtpHost_KeepsQueuedEmailPending()
    {
        using var database = new TestDatabase();
        database.Context.EmailMessages.Add(new EmailMessage("student@auca.ac.rw", "Exam scheduled", "Your exam is scheduled.",
            new DateTimeOffset(2026, 12, 3, 9, 0, 0, TimeSpan.Zero)));
        await database.Context.SaveChangesAsync();

        using var services = new ServiceCollection()
            .AddScoped<AppDbContext>(_ => database.CreateContext())
            .BuildServiceProvider();
        using var worker = new EmailOutboxWorker(services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new EmailOptions()), TimeProvider.System, NullLogger<EmailOutboxWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await worker.ExecuteTask!;

        using var saved = database.CreateContext();
        var message = Assert.Single(saved.EmailMessages);
        Assert.Null(message.SentAt);
        Assert.Equal(0, message.Attempts);
    }

    // A message the mail library refuses (here a subject with a line break) once aborted the whole round before it was
    // saved, so messages already sent in that round went out again every 30 seconds and nothing after it was ever sent.
    [Fact]
    public async Task SendRound_OneMalformedMessage_DoesNotStopOrRepeatTheOthers()
    {
        using var database = new TestDatabase();
        var queued = new DateTimeOffset(2026, 12, 3, 9, 0, 0, TimeSpan.Zero);
        database.Context.EmailMessages.AddRange(
            new EmailMessage("first@auca.ac.rw", "Exam scheduled", "Your exam is scheduled.", queued),
            new EmailMessage("second@auca.ac.rw", "Exam scheduled: SENG\r\nBcc: everyone@auca.ac.rw", "Injected.", queued),
            new EmailMessage("third@auca.ac.rw", "Exam scheduled", "Your exam is scheduled.", queued));
        await database.Context.SaveChangesAsync();

        using var services = new ServiceCollection()
            .AddScoped<AppDbContext>(_ => database.CreateContext())
            .BuildServiceProvider();
        // Nothing listens on port 1, so every well formed message fails like an unreachable mail server.
        using var worker = new EmailOutboxWorker(services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new EmailOptions { Host = "127.0.0.1", Port = 1, EnableSsl = false }), TimeProvider.System,
            NullLogger<EmailOutboxWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        var deadline = DateTime.UtcNow.AddSeconds(20);
        List<EmailMessage> messages;
        do
        {
            await Task.Delay(100);
            using var check = database.CreateContext();
            messages = [.. check.EmailMessages.OrderBy(m => m.Id)];
        }
        while (messages.Any(m => m.Attempts == 0) && DateTime.UtcNow < deadline);
        await worker.StopAsync(CancellationToken.None);

        Assert.All(messages, m => Assert.Equal(1, m.Attempts));
        Assert.All(messages, m => Assert.Null(m.SentAt));
        Assert.False(string.IsNullOrEmpty(messages[1].LastError));
    }
}
