namespace AucaExamPortal.Domain.Academic;

public sealed class Department
{
    private Department()
    {
        Name = string.Empty;
    }

    public Department(int facultyId, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        FacultyId = facultyId;
        Name = name.Trim();
    }

    public int Id { get; private set; }

    public int FacultyId { get; private set; }

    public Faculty? Faculty { get; private set; }

    public string Name { get; private set; }

    public ICollection<Course> Courses { get; private set; } = [];
}
