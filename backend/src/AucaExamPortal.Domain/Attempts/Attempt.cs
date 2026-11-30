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

    public Attempt(int examSessionId, string studentId, Guid paperId, string sessionToken, DateTimeOffset startedAt, string? ipAddress = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(examSessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(studentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionToken);
        if (paperId == Guid.Empty)
        {
            throw new ArgumentException("An attempt needs the student's exam paper.", nameof(paperId));
        }

        ExamSessionId = examSessionId;
        StudentId = studentId;
        PaperId = paperId;
        SessionToken = sessionToken.Trim();
        StartedAt = startedAt.ToUniversalTime();
        Status = AttemptStatus.InProgress;
        IpAddress = ipAddress?.Trim();
    }

    public int Id { get; private set; }

    public int ExamSessionId { get; private set; }

    public string StudentId { get; private set; }

    // The student's own paper from the Exams feature. Answers refer to its question and option IDs.
    public Guid PaperId { get; private set; }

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

    public AttemptAnswer RecordAnswer(Guid questionId, IReadOnlyList<Guid> optionIds, string? answerText, DateTimeOffset savedAt)
    {
        if (Status != AttemptStatus.InProgress)
        {
            throw new InvalidOperationException($"Cannot save answers for an attempt that is {Status}.");
        }

        var existing = Answers.FirstOrDefault(a => a.QuestionId == questionId);
        if (existing is not null)
        {
            if (existing.Matches(optionIds, answerText))
            {
                return existing;
            }

            existing.UpdateAnswer(optionIds, answerText, savedAt);
            return existing;
        }

        var answer = new AttemptAnswer(Id, questionId, optionIds, answerText, savedAt);
        Answers.Add(answer);
        return answer;
    }

    public void Submit(string submissionReference, DateTimeOffset submittedAt)
    {
        if (Status is not (AttemptStatus.InProgress or AttemptStatus.EndedByNewSession))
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
