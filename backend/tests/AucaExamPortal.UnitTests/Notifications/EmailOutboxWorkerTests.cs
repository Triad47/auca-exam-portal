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
}
