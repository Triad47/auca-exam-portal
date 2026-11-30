namespace AucaExamPortal.Domain.Grading;

public sealed class GradingSubmission
{
    private GradingSubmission()
    {
        StudentId = string.Empty;
        AnswersJson = string.Empty;
    }

    public GradingSubmission(Guid paperId, int examSessionId, int courseId, string studentId, string answersJson, DateTimeOffset submittedAt)
    {
        Id = paperId;
        ExamSessionId = examSessionId;
        CourseId = courseId;
        StudentId = studentId;
        AnswersJson = answersJson;
        SubmittedAt = submittedAt.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public int ExamSessionId { get; private set; }
    public int CourseId { get; private set; }
    public string StudentId { get; private set; }
    public string AnswersJson { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }
    public DateTimeOffset? RecordedAt { get; private set; }
    public Guid Version { get; private set; } = Guid.NewGuid();
    public ICollection<QuestionGrade> Grades { get; private set; } = [];

    public void Touch() => Version = Guid.NewGuid();

    public void Record(DateTimeOffset recordedAt)
    {
        RecordedAt = recordedAt.ToUniversalTime();
        Touch();
    }

    public void CancelRecording(Guid version)
    {
        RecordedAt = null;
        Version = version;
    }
}
