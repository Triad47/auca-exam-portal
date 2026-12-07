using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Domain.Notifications;

namespace AucaExamPortal.Application.Notifications;

// Queues emails in the outbox. They are saved with the caller's next SaveChangesAsync and sent by a background worker.
public sealed class Notifier(IAppDbContext db, TimeProvider clock)
{
    // Subjects carry titles that staff typed. A line break there could add mail headers, so it becomes a space.
    public void Queue(string to, string subject, string body) =>
        db.EmailMessages.Add(new EmailMessage(to, string.Join(' ', subject.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)),
            body, clock.GetUtcNow()));
}
