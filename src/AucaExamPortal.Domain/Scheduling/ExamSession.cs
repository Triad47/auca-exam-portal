using AucaExamPortal.Domain.Academic;

namespace AucaExamPortal.Domain.Scheduling;

// One sitting of an exam for a course: when, where, how long and who invigilates.
// The exam paper itself belongs to the Exams feature and links to a session.
public sealed class ExamSession
{
    public const int MaxTitleLength = 150;

    private ExamSession()
    {
        Title = string.Empty;
    }

    public ExamSession(int courseId, string title, DateTimeOffset startsAt, int durationMinutes, int roomId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationMinutes);

        CourseId = courseId;
        Title = title.Trim();
        // Times are compared across users in different offsets, so every time is normalised to UTC here once.
        StartsAt = startsAt.ToUniversalTime();
        DurationMinutes = durationMinutes;
        EndsAt = StartsAt.AddMinutes(durationMinutes);
        RoomId = roomId;
    }

    public int Id { get; private set; }

    public int CourseId { get; private set; }

    public Course? Course { get; private set; }

    public string Title { get; private set; }

    public DateTimeOffset StartsAt { get; private set; }

    public int DurationMinutes { get; private set; }

    // Stored, not computed, so overlap checks can run as a database query.
    public DateTimeOffset EndsAt { get; private set; }

    public int RoomId { get; private set; }

    public Room? Room { get; private set; }

    public ICollection<SessionInvigilator> Invigilators { get; private set; } = [];

    public void AssignInvigilator(string invigilatorId)
    {
        if (Invigilators.Any(i => i.InvigilatorId == invigilatorId))
        {
            return;
        }

        Invigilators.Add(new SessionInvigilator(Id, invigilatorId));
    }

    // Students with extra time finish later, so their own end time is what matters for clashes.
    public DateTimeOffset EndsAtFor(int extraTimePercent) =>
        StartsAt.AddMinutes(DurationMinutes * (100 + extraTimePercent) / 100.0);

    public static bool Overlaps(DateTimeOffset startA, DateTimeOffset endA, DateTimeOffset startB, DateTimeOffset endB) =>
        startA < endB && startB < endA;
}
