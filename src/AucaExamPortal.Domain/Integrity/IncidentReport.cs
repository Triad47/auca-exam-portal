namespace AucaExamPortal.Domain.Integrity;

public enum IncidentCategory
{
    SuspectedMisconduct = 1,
    TechnicalProblem = 2,
    Health = 3,
    Disruption = 4,
    Other = 5,
}

// A written account by an invigilator. Like integrity flags it is evidence for people to review, never a penalty.
// Reports are append only so the record of what happened in the room cannot be rewritten later.
public sealed class IncidentReport
{
    public const int MaxDescriptionLength = 2000;

    private IncidentReport()
    {
        Description = string.Empty;
        ReportedById = string.Empty;
    }

    public IncidentReport(
        int examSessionId, string? studentId, IncidentCategory category, string description, string reportedById, DateTimeOffset occurredAt, DateTimeOffset reportedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(examSessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(reportedById);
        if (!Enum.IsDefined(category))
        {
            throw new ArgumentException("Choose a listed incident type.", nameof(category));
        }

        ExamSessionId = examSessionId;
        StudentId = string.IsNullOrWhiteSpace(studentId) ? null : studentId;
        Category = category;
        Description = description.Trim();
        ReportedById = reportedById;
        OccurredAt = occurredAt.ToUniversalTime();
        ReportedAt = reportedAt.ToUniversalTime();
    }

    public int Id { get; private set; }

    public int ExamSessionId { get; private set; }

    public string? StudentId { get; private set; }

    public IncidentCategory Category { get; private set; }

    public string Description { get; private set; }

    public string ReportedById { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public DateTimeOffset ReportedAt { get; private set; }
}
