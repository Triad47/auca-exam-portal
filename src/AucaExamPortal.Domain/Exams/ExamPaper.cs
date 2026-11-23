namespace AucaExamPortal.Domain.Exams;

public sealed class ExamPaper
{
    private ExamPaper()
    {
        StudentId = string.Empty;
        SnapshotJson = string.Empty;
    }

    public ExamPaper(int examId, int examSessionId, int courseId, string studentId, string snapshotJson, DateTimeOffset createdAt)
    {
        Id = Guid.NewGuid();
        ExamId = examId;
        ExamSessionId = examSessionId;
        CourseId = courseId;
        StudentId = studentId;
        SnapshotJson = snapshotJson;
        CreatedAt = createdAt.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public int ExamId { get; private set; }
    public int ExamSessionId { get; private set; }
    public int CourseId { get; private set; }
    public string StudentId { get; private set; }
    public string SnapshotJson { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}
