namespace AucaExamPortal.Domain.Academic;

public sealed class Enrollment
{
    private Enrollment()
    {
        StudentId = string.Empty;
    }

    internal Enrollment(int courseId, string studentId, DateTimeOffset enrolledAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(studentId);
        CourseId = courseId;
        StudentId = studentId;
        EnrolledAt = enrolledAt;
    }

    public int CourseId { get; private set; }

    public string StudentId { get; private set; }

    public DateTimeOffset EnrolledAt { get; private set; }
}
