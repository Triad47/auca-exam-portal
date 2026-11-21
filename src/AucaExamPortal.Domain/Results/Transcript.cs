namespace AucaExamPortal.Domain.Results;

// A transcript records exactly which result entries it showed, by hash, so verification can tell
// whether any of those results has been corrected or tampered with since it was issued.
public sealed class Transcript
{
    public const int CodeLength = 12;

    private Transcript()
    {
        StudentId = string.Empty;
        VerificationCode = string.Empty;
    }

    public Transcript(string studentId, string verificationCode, DateTimeOffset issuedAt, IEnumerable<ResultEntry> results)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(studentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(verificationCode);
        StudentId = studentId;
        VerificationCode = verificationCode;
        IssuedAt = issuedAt;
        Lines = results.Select(r => new TranscriptLine(r.Id, r.Hash)).ToList();
    }

    public int Id { get; private set; }

    public string StudentId { get; private set; }

    public string VerificationCode { get; private set; }

    public DateTimeOffset IssuedAt { get; private set; }

    public ICollection<TranscriptLine> Lines { get; private set; } = [];
}

public sealed class TranscriptLine
{
    private TranscriptLine()
    {
        ResultHash = string.Empty;
    }

    internal TranscriptLine(long resultEntryId, string resultHash)
    {
        ResultEntryId = resultEntryId;
        ResultHash = resultHash;
    }

    public int TranscriptId { get; private set; }

    public long ResultEntryId { get; private set; }

    public string ResultHash { get; private set; }
}
