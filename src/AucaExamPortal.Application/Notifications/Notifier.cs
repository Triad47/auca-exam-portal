using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Domain.Notifications;

namespace AucaExamPortal.Application.Notifications;

// Queues emails in the outbox. They are saved with the caller's next SaveChangesAsync and sent by a background worker.
public sealed class Notifier(IAppDbContext db, TimeProvider clock)
{
    public void Queue(string to, string subject, string body) =>
        db.EmailMessages.Add(new EmailMessage(to, subject, body, clock.GetUtcNow()));
}
