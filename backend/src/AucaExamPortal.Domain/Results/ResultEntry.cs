namespace AucaExamPortal.Domain.Results;

// Append only. A corrected mark is a new entry for the same session and student; the latest entry is the current result.
public sealed class ResultEntry
{
    public const int MaxReasonLength = 300;

    private ResultEntry()
    {
        StudentId = string.Empty;
        RecordedById = string.Empty;
        Reason = string.Empty;
        PreviousHash = string.Empty;
        Hash = string.Empty;
    }

    public ResultEntry(
        string previousHash,
        int examSessionId,
        string studentId,
        decimal score,
        decimal maxScore,
        DateTimeOffset recordedAt,
        string recordedById,
        string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(previousHash);
        ArgumentException.ThrowIfNullOrWhiteSpace(studentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordedById);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxScore);
        ArgumentOutOfRangeException.ThrowIfNegative(score);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(score, maxScore);

        PreviousHash = previousHash;
        ExamSessionId = examSessionId;
        StudentId = studentId;
        Score = decimal.Round(score, 2);
        MaxScore = decimal.Round(maxScore, 2);

        // Databases and the SQLite test store differ in how finely they keep time. Storing whole milliseconds keeps the hash identical after a round trip.
        RecordedAt = new DateTimeOffset(recordedAt.UtcTicks - (recordedAt.UtcTicks % TimeSpan.TicksPerMillisecond), TimeSpan.Zero);
        RecordedById = recordedById;
        Reason = reason.Trim();
        Hash = ComputeHash();
    }

    public long Id { get; private set; }

    public int ExamSessionId { get; private set; }

    public string StudentId { get; private set; }

    public decimal Score { get; private set; }

    public decimal MaxScore { get; private set; }

    public DateTimeOffset RecordedAt { get; private set; }

    public string RecordedById { get; private set; }

    public string Reason { get; private set; }

    public string PreviousHash { get; private set; }

    public string Hash { get; private set; }

    public decimal Percentage => MaxScore == 0 ? 0 : decimal.Round(Score / MaxScore * 100, 1);

    public bool HasValidHash() => Hash == ComputeHash();

    private string ComputeHash() =>
        ResultChain.ComputeHash(PreviousHash, ExamSessionId, StudentId, Score, MaxScore, RecordedAt, RecordedById, Reason);
}
