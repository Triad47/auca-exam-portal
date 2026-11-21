namespace AucaExamPortal.Domain.Academic;

public sealed class Course
{
    public const int MaxCodeLength = 16;
    public const int MaxTitleLength = 200;

    private Course()
    {
        Code = string.Empty;
        Title = string.Empty;
    }

    public Course(int departmentId, string code, string title, int credits)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(credits);

        DepartmentId = departmentId;
        Code = NormalizeCode(code);
        Title = title.Trim();
        Credits = credits;
    }

    public int Id { get; private set; }

    public int DepartmentId { get; private set; }

    public Department? Department { get; private set; }

    public string Code { get; private set; }

    public string Title { get; private set; }

    public int Credits { get; private set; }

    public ICollection<CourseLecturer> Lecturers { get; private set; } = [];

    public ICollection<Enrollment> Enrollments { get; private set; } = [];

    // Codes are typed by hand in many places ("insy 8311", "INSY8311 "), so one stored form keeps lookups and uniqueness reliable.
    public static string NormalizeCode(string code) =>
        string.Join(' ', code.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    public void AssignLecturer(string lecturerId)
    {
        if (Lecturers.Any(l => l.LecturerId == lecturerId))
        {
            return;
        }

        Lecturers.Add(new CourseLecturer(Id, lecturerId));
    }

    public void Enroll(string studentId, DateTimeOffset enrolledAt)
    {
        if (Enrollments.Any(e => e.StudentId == studentId))
        {
            return;
        }

        Enrollments.Add(new Enrollment(Id, studentId, enrolledAt));
    }
}
