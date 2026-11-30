namespace AucaExamPortal.Domain.Academic;

public sealed class CourseLecturer
{
    private CourseLecturer()
    {
        LecturerId = string.Empty;
    }

    internal CourseLecturer(int courseId, string lecturerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(lecturerId);
        CourseId = courseId;
        LecturerId = lecturerId;
    }

    public int CourseId { get; private set; }

    public string LecturerId { get; private set; }
}
