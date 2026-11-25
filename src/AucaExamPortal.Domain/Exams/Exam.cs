namespace AucaExamPortal.Domain.Exams;

public sealed class Exam
{
    private Exam() => Title = string.Empty;

    public Exam(int examSessionId, int courseId, string title)
    {
        ExamSessionId = examSessionId;
        CourseId = courseId;
        Title = title.Trim();
    }

    public int Id { get; private set; }
    public int ExamSessionId { get; private set; }
    public int CourseId { get; private set; }
    public string Title { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public string? PublishedContentJson { get; private set; }
    public Guid Version { get; private set; } = Guid.NewGuid();
    public ICollection<ExamSection> Sections { get; private set; } = [];

    public void Touch() => Version = Guid.NewGuid();

    public void AddSection(string title)
    {
        var displayOrder = Sections.Count == 0 ? 0 : Sections.Max(s => s.DisplayOrder) + 1;
        Sections.Add(new ExamSection(Id, title, displayOrder));
        Touch();
    }

    public void Publish(string contentJson, DateTimeOffset publishedAt)
    {
        PublishedContentJson = contentJson;
        PublishedAt = publishedAt.ToUniversalTime();
        Touch();
    }
}
