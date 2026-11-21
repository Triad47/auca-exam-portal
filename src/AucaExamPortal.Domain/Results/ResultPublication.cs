namespace AucaExamPortal.Domain.Results;

// Students only see results for a session once the exam officer has approved and published them.
public sealed class ResultPublication
{
    private ResultPublication()
    {
        PublishedById = string.Empty;
    }

    public ResultPublication(int examSessionId, string publishedById, DateTimeOffset publishedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(publishedById);
        ExamSessionId = examSessionId;
        PublishedById = publishedById;
        PublishedAt = publishedAt;
    }

    public int ExamSessionId { get; private set; }

    public string PublishedById { get; private set; }

    public DateTimeOffset PublishedAt { get; private set; }
}
