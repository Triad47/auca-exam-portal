namespace AucaExamPortal.Domain.Integrity;

// Integrity events are strictly flags for human review by invigilators.
// No code path may penalize or fail a student automatically based on an event.
public sealed class IntegrityEvent
{
    public const int MaxDetailsLength = 500;
    public const int MaxReviewNotesLength = 1000;

    private IntegrityEvent()
    {
        StudentId = string.Empty;
        Details = string.Empty;
    }

    public IntegrityEvent(
        int examSessionId,
        string studentId,
        int attemptId,
        IntegrityEventType eventType,
        DateTimeOffset timestamp,
        string details)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(examSessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(studentId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(attemptId);
        ArgumentException.ThrowIfNullOrWhiteSpace(details);

        ExamSessionId = examSessionId;
        StudentId = studentId;
        AttemptId = attemptId;
        EventType = eventType;
        Timestamp = timestamp.ToUniversalTime();
        Details = details.Trim();
        Reviewed = false;
    }

    public long Id { get; private set; }

    public int ExamSessionId { get; private set; }

    public string StudentId { get; private set; }

    public int AttemptId { get; private set; }

    public IntegrityEventType EventType { get; private set; }

    public DateTimeOffset Timestamp { get; private set; }

    public string Details { get; private set; }

    public bool Reviewed { get; private set; }

    public string? ReviewedById { get; private set; }

    public DateTimeOffset? ReviewedAt { get; private set; }

    public string? ReviewNotes { get; private set; }

    // Human invigilators review and dismiss or annotate flags; automated penalties are strictly prohibited.
    public void MarkReviewed(string invigilatorId, DateTimeOffset reviewedAt, string? reviewNotes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(invigilatorId);

        Reviewed = true;
        ReviewedById = invigilatorId;
        ReviewedAt = reviewedAt.ToUniversalTime();
        ReviewNotes = reviewNotes?.Trim();
    }
}
