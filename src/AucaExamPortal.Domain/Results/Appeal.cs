namespace AucaExamPortal.Domain.Results;

public enum AppealStatus
{
    Open,
    Upheld,
    Rejected,
}

public sealed class Appeal
{
    public const int MaxReasonLength = 2000;
    public const int MaxResponseLength = 2000;

    private Appeal()
    {
        StudentId = string.Empty;
        Reason = string.Empty;
    }

    public Appeal(int examSessionId, string studentId, string reason, DateTimeOffset submittedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(studentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ExamSessionId = examSessionId;
        StudentId = studentId;
        Reason = reason.Trim();
        SubmittedAt = submittedAt;
        Status = AppealStatus.Open;
    }

    public int Id { get; private set; }

    public int ExamSessionId { get; private set; }

    public string StudentId { get; private set; }

    public string Reason { get; private set; }

    public DateTimeOffset SubmittedAt { get; private set; }

    public AppealStatus Status { get; private set; }

    public string? Response { get; private set; }

    public string? DecidedById { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    public void Decide(bool upheld, string response, string decidedById, DateTimeOffset decidedAt)
    {
        if (Status != AppealStatus.Open)
        {
            throw new InvalidOperationException($"Appeal {Id} was already decided.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(response);
        ArgumentException.ThrowIfNullOrWhiteSpace(decidedById);
        Status = upheld ? AppealStatus.Upheld : AppealStatus.Rejected;
        Response = response.Trim();
        DecidedById = decidedById;
        DecidedAt = decidedAt;
    }
}
