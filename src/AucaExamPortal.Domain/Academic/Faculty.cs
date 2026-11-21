namespace AucaExamPortal.Domain.Academic;

public sealed class Faculty
{
    private Faculty()
    {
        Name = string.Empty;
    }

    public Faculty(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    public ICollection<Department> Departments { get; private set; } = [];
}
