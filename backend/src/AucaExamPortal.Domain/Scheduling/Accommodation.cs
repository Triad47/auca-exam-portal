namespace AucaExamPortal.Domain.Scheduling;

public sealed class Accommodation
{
    public const int MaxExtraTimePercent = 100;
    public const int MaxNoteLength = 500;

    private Accommodation()
    {
        StudentId = string.Empty;
        Note = string.Empty;
    }

    public Accommodation(string studentId, int extraTimePercent, string note)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(studentId);
        StudentId = studentId;
        Note = string.Empty;
        Update(extraTimePercent, note);
    }

    public string StudentId { get; private set; }

    public int ExtraTimePercent { get; private set; }

    public string Note { get; private set; }

    public void Update(int extraTimePercent, string note)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(extraTimePercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(extraTimePercent, MaxExtraTimePercent);
        ExtraTimePercent = extraTimePercent;
        Note = note.Trim();
    }
}
