namespace AucaExamPortal.Domain.Notifications;

// Emails are written to this outbox in the same transaction as the change that caused them,
// then sent by a background worker. A failing mail server never blocks or rolls back the change.
public sealed class EmailMessage
{
    public const int MaxAttempts = 5;

    private EmailMessage()
    {
        To = string.Empty;
        Subject = string.Empty;
        Body = string.Empty;
    }

    public EmailMessage(string to, string subject, string body, DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(to);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(body);
        To = to;
        Subject = subject;
        Body = body;
        CreatedAt = createdAt;
    }

    public long Id { get; private set; }

    public string To { get; private set; }

    public string Subject { get; private set; }

    public string Body { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? SentAt { get; private set; }

    public int Attempts { get; private set; }

    public string? LastError { get; private set; }

    public void MarkSent(DateTimeOffset sentAt) => SentAt = sentAt;

    public void MarkFailed(string error)
    {
        Attempts++;
        LastError = error.Length > 1000 ? error[..1000] : error;
    }
}
