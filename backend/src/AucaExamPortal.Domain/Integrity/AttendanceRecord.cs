namespace AucaExamPortal.Domain.Integrity;

public enum AttendanceStatus
{
    Present = 1,
    Late = 2,
    Absent = 3,
}

// One row per student per session, written by the invigilator. Marking again replaces the earlier mark.
public sealed class AttendanceRecord
{
    private AttendanceRecord()
    {
        StudentId = string.Empty;
        MarkedById = string.Empty;
    }

    public AttendanceRecord(int examSessionId, string studentId, AttendanceStatus status, string markedById, DateTimeOffset markedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(examSessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(studentId);
        ExamSessionId = examSessionId;
        StudentId = studentId;
        MarkedById = string.Empty;
        Mark(status, markedById, markedAt);
    }

    public int Id { get; private set; }

    public int ExamSessionId { get; private set; }

    public string StudentId { get; private set; }

    public AttendanceStatus Status { get; private set; }

    public string MarkedById { get; private set; }

    public DateTimeOffset MarkedAt { get; private set; }

    public void Mark(AttendanceStatus status, string markedById, DateTimeOffset markedAt)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentException("Choose present, late or absent.", nameof(status));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(markedById);
        Status = status;
        MarkedById = markedById;
        MarkedAt = markedAt.ToUniversalTime();
    }
}
