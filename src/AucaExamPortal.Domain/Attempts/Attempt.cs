namespace AucaExamPortal.Domain.Attempts;

public sealed class Attempt
{
    public const int MaxSubmissionReferenceLength = 32;
    public const int MaxSessionTokenLength = 64;
    public const int MaxIpAddressLength = 45;

    private Attempt()
    {
        StudentId = string.Empty;
        SessionToken = string.Empty;
    }

    public Attempt(int examSessionId, string studentId, string sessionToken, DateTimeOffset startedAt, string? ipAddress = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(examSessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(studentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionToken);

        ExamSessionId = examSessionId;
        StudentId = studentId;
        SessionToken = sessionToken.Trim();
        StartedAt = startedAt.ToUniversalTime();
        Status = AttemptStatus.InProgress;
        IpAddress = ipAddress?.Trim();
    }

    public int Id { get; private set; }

    public int ExamSessionId { get; private set; }

    public string StudentId { get; private set; }

    public AttemptStatus Status { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }

    public DateTimeOffset? SubmittedAt { get; private set; }

    public string? SubmissionReference { get; private set; }

    public string SessionToken { get; private set; }

    public int ExtraMinutes { get; private set; }

    public string? IpAddress { get; private set; }

    public ICollection<AttemptAnswer> Answers { get; private set; } = [];

    // Starting on a second device generates a new session token, which invalidates the first device.
    public void ReplaceSessionToken(string newSessionToken, string? ipAddress = null)
    {
        if (Status != AttemptStatus.InProgress)
        {
            throw new InvalidOperationException($"Cannot replace session token for an attempt that is {Status}.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(newSessionToken);
        SessionToken = newSessionToken.Trim();
        if (!string.IsNullOrWhiteSpace(ipAddress))
        {
            IpAddress = ipAddress.Trim();
        }
    }

    public void Resume(string newSessionToken, string? ipAddress = null)
    {
        if (Status == AttemptStatus.Submitted)
        {
            throw new InvalidOperationException("Cannot resume an attempt that has already been submitted.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(newSessionToken);
        SessionToken = newSessionToken.Trim();
        Status = AttemptStatus.InProgress;
        if (!string.IsNullOrWhiteSpace(ipAddress))
        {
            IpAddress = ipAddress.Trim();
        }
    }

    public void EndForNewSession()
    {
        if (Status == AttemptStatus.InProgress)
        {
            Status = AttemptStatus.EndedByNewSession;
        }
    }

    public AttemptAnswer RecordAnswer(int questionId, string? answerText, DateTimeOffset savedAt)
    {
        if (Status != AttemptStatus.InProgress)
        {
            throw new InvalidOperationException($"Cannot save answers for an attempt that is {Status}.");
        }

        var existing = Answers.FirstOrDefault(a => a.QuestionId == questionId);
        if (existing is not null)
        {
            if (string.Equals(existing.AnswerText, answerText, StringComparison.Ordinal))
            {
                return existing;
            }

            existing.UpdateAnswer(answerText, savedAt);
            return existing;
        }

        var answer = new AttemptAnswer(Id, questionId, answerText, savedAt);
        Answers.Add(answer);
        return answer;
    }

    public void Submit(string submissionReference, DateTimeOffset submittedAt)
    {
        if (Status != AttemptStatus.InProgress)
        {
            throw new InvalidOperationException($"Cannot submit an attempt that is {Status}.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(submissionReference);

        Status = AttemptStatus.Submitted;
        SubmissionReference = submissionReference.Trim();
        SubmittedAt = submittedAt.ToUniversalTime();
    }

    public void ExtendDuration(int additionalMinutes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(additionalMinutes);

        ExtraMinutes += additionalMinutes;
    }
}
