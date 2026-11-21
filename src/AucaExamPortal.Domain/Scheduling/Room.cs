namespace AucaExamPortal.Domain.Scheduling;

public sealed class Room
{
    public const int MaxNameLength = 100;

    private Room()
    {
        Name = string.Empty;
    }

    public Room(string name, int capacity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        Name = name.Trim();
        Capacity = capacity;
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    public int Capacity { get; private set; }
}
