namespace AucaExamPortal.Domain.Integrity;

public enum IntegrityOutcome
{
    NoAction = 1,
    Warning = 2,
    Referred = 3,
}

// The exam office's decision about one student's conduct in one exam, made after reading the flags and incident
// reports. It never changes a mark; a referral goes to the university's disciplinary process outside the portal.
public sealed class IntegrityCase
{
    public const int MaxNotesLength = 1000;

    private IntegrityCase()
    {
        StudentId = string.Empty;
        Notes = string.Empty;
        DecidedById = string.Empty;
    }

    public IntegrityCase(int examSessionId, string studentId, IntegrityOutcome outcome, string notes, string decidedById, DateTimeOffset decidedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(examSessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(studentId);
        ExamSessionId = examSessionId;
        StudentId = studentId;
        Notes = string.Empty;
        DecidedById = string.Empty;
        Decide(outcome, notes, decidedById, decidedAt);
    }

    public int Id { get; private set; }

    public int ExamSessionId { get; private set; }

    public string StudentId { get; private set; }

    public IntegrityOutcome Outcome { get; private set; }

    public string Notes { get; private set; }

    public string DecidedById { get; private set; }

    public DateTimeOffset DecidedAt { get; private set; }

    public void Decide(IntegrityOutcome outcome, string notes, string decidedById, DateTimeOffset decidedAt)
    {
        if (!Enum.IsDefined(outcome))
        {
            throw new ArgumentException("Choose an outcome.", nameof(outcome));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(notes);
        ArgumentException.ThrowIfNullOrWhiteSpace(decidedById);
        notes = notes.Trim();
        if (notes.Length > MaxNotesLength)
        {
            throw new ArgumentException($"Keep the notes to {MaxNotesLength} characters.", nameof(notes));
        }

        Outcome = outcome;
        Notes = notes;
        DecidedById = decidedById;
        DecidedAt = decidedAt;
    }
}
