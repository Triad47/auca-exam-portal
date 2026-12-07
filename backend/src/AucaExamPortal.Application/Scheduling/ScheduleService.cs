using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Notifications;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Scheduling;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Scheduling;

public sealed record RoomDto(int Id, string Name, int Capacity);

public sealed record SessionListItemDto(
    int Id, string CourseCode, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string RoomName, int StudentCount);

public sealed record SessionDetailsDto(
    int Id,
    int CourseId,
    string CourseCode,
    string CourseTitle,
    string Title,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int DurationMinutes,
    string RoomName,
    int RoomCapacity,
    int StudentCount,
    IReadOnlyList<UserSummaryDto> Invigilators);

public sealed record MySessionDto(
    int Id, string CourseCode, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string RoomName, int ExtraTimePercent);

public sealed record CreateSessionRequest(
    int CourseId, string Title, DateTimeOffset StartsAt, int DurationMinutes, int RoomId, IReadOnlyCollection<string> InvigilatorIds);

public sealed class ScheduleService(
    IAppDbContext db,
    ICurrentUser currentUser,
    IUserDirectory userDirectory,
    AuditLog auditLog,
    Notifier notifier,
    TimeProvider clock)
{
    public const int MaxDurationMinutes = 360;

    // A session is over once its scheduled end has passed and nobody is still writing it. Students with extra time
    // can still be writing after the scheduled end, and until they finish nothing that depends on the end may happen.
    public async Task<bool> IsOverAsync(int sessionId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return await db.ExamSessions.AnyAsync(s => s.Id == sessionId && s.EndsAt <= now, cancellationToken)
            && !await db.Attempts.AnyAsync(a => a.ExamSessionId == sessionId && a.Status != AttemptStatus.Submitted, cancellationToken);
    }

    // No exam lasts longer than six hours, even with double time, so a 12 hour look back finds every possible overlap.
    private static readonly TimeSpan ClashSearchWindow = TimeSpan.FromHours(12);

    public async Task<IReadOnlyList<SessionListItemDto>> ListForCurrentLecturerAsync(CancellationToken cancellationToken) =>
        await db.ExamSessions.AsNoTracking()
            .Where(s => currentUser.IsInRole(Roles.Lecturer)
                && (currentUser.IsInRole(Roles.Administrator) || s.Course!.Lecturers.Any(l => l.LecturerId == currentUser.UserId)))
            .OrderBy(s => s.StartsAt)
            .Select(s => new SessionListItemDto(s.Id, s.Course!.Code, s.Title, s.StartsAt, s.EndsAt, s.Room!.Name, s.Course.Enrollments.Count))
            .ToListAsync(cancellationToken);

    public async Task<MySessionDto?> GetForCurrentStudentAsync(int sessionId, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.Student)) { return null; }
        var extraTime = await db.Accommodations.AsNoTracking().Where(a => a.StudentId == currentUser.UserId)
            .Select(a => a.ExtraTimePercent).SingleOrDefaultAsync(cancellationToken);
        var session = await db.ExamSessions.AsNoTracking()
            .Where(s => s.Id == sessionId && s.Course!.Enrollments.Any(e => e.StudentId == currentUser.UserId))
            .Select(s => new { s.Id, CourseCode = s.Course!.Code, s.Title, s.StartsAt, s.DurationMinutes, RoomName = s.Room!.Name })
            .SingleOrDefaultAsync(cancellationToken);
        return session is null ? null : new MySessionDto(session.Id, session.CourseCode, session.Title, session.StartsAt,
            session.StartsAt.AddMinutes(session.DurationMinutes * (100 + extraTime) / 100.0), session.RoomName, extraTime);
    }

    public async Task<IReadOnlyList<RoomDto>> ListRoomsAsync(CancellationToken cancellationToken) =>
        await db.Rooms.AsNoTracking().OrderBy(r => r.Name).Select(r => new RoomDto(r.Id, r.Name, r.Capacity)).ToListAsync(cancellationToken);

    public async Task<Result> CreateRoomAsync(string name, int capacity, CancellationToken cancellationToken)
    {
        name = name.Trim();
        if (await db.Rooms.AnyAsync(r => r.Name == name, cancellationToken))
        {
            return Result.Failure($"A room called {name} already exists.");
        }

        db.Rooms.Add(new Room(name, capacity));
        auditLog.Record("RoomCreated", nameof(Room), name, $"Capacity {capacity}");
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public Task<PagedList<SessionListItemDto>> ListSessionsAsync(bool upcomingOnly, int page, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var sessions = db.ExamSessions.AsNoTracking();
        sessions = upcomingOnly
            ? sessions.Where(s => s.EndsAt >= now).OrderBy(s => s.StartsAt)
            : sessions.Where(s => s.EndsAt < now).OrderByDescending(s => s.StartsAt);

        return sessions
            .Select(s => new SessionListItemDto(
                s.Id, s.Course!.Code, s.Title, s.StartsAt, s.EndsAt, s.Room!.Name, s.Course.Enrollments.Count))
            .ToPagedListAsync(page, cancellationToken);
    }

    public async Task<bool> IsAssignedInvigilatorAsync(int sessionId, string? userId, CancellationToken cancellationToken) =>
        !string.IsNullOrWhiteSpace(userId) && await db.ExamSessions.AsNoTracking()
            .AnyAsync(s => s.Id == sessionId && s.Invigilators.Any(i => i.InvigilatorId == userId), cancellationToken);

    // The assigned invigilators run a session's room. Administrators can step in on any session.
    public async Task<bool> CanInvigilateAsync(int sessionId, CancellationToken cancellationToken) =>
        currentUser.IsInRole(Roles.Administrator)
            ? await db.ExamSessions.AsNoTracking().AnyAsync(s => s.Id == sessionId, cancellationToken)
            : await IsAssignedInvigilatorAsync(sessionId, currentUser.UserId, cancellationToken);

    // Short labels such as "SENG 2111 Final exam" for pages that list sessions owned by other features.
    public async Task<IReadOnlyDictionary<int, string>> GetSessionNamesAsync(
        IReadOnlyCollection<int> sessionIds, CancellationToken cancellationToken)
    {
        var ids = sessionIds.ToArray();
        return await db.ExamSessions.AsNoTracking()
            .Where(s => ids.Contains(s.Id))
            .Select(s => new { s.Id, Name = s.Course!.Code + " " + s.Title })
            .ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
    }

    public async Task<SessionDetailsDto?> GetSessionAsync(int sessionId, CancellationToken cancellationToken)
    {
        var session = await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.Id == sessionId)
            .Select(s => new
            {
                s.Id,
                s.CourseId,
                CourseCode = s.Course!.Code,
                CourseTitle = s.Course.Title,
                s.Title,
                s.StartsAt,
                s.EndsAt,
                s.DurationMinutes,
                RoomName = s.Room!.Name,
                RoomCapacity = s.Room.Capacity,
                StudentCount = s.Course.Enrollments.Count,
                InvigilatorIds = s.Invigilators.Select(i => i.InvigilatorId).ToList(),
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (session is null)
        {
            return null;
        }

        var invigilators = await userDirectory.GetByIdsAsync(session.InvigilatorIds, cancellationToken);
        return new SessionDetailsDto(
            session.Id,
            session.CourseId,
            session.CourseCode,
            session.CourseTitle,
            session.Title,
            session.StartsAt,
            session.EndsAt,
            session.DurationMinutes,
            session.RoomName,
            session.RoomCapacity,
            session.StudentCount,
            invigilators.Values.OrderBy(i => i.FullName).ToList());
    }

    public async Task<Result<int>> CreateSessionAsync(CreateSessionRequest request, CancellationToken cancellationToken)
    {
        var problems = await FindSchedulingProblemsAsync(request, cancellationToken);
        if (problems.Count > 0)
        {
            return Result<int>.Failure(string.Join(" ", problems));
        }

        var session = new ExamSession(request.CourseId, request.Title, request.StartsAt, request.DurationMinutes, request.RoomId);
        foreach (var invigilatorId in request.InvigilatorIds)
        {
            session.AssignInvigilator(invigilatorId);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.ExamSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);

        auditLog.Record("ExamSessionScheduled", nameof(ExamSession), session.Id.ToString(), $"{session.Title} at {session.StartsAt:u}");
        await QueueScheduledEmailsAsync(session, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result<int>.Success(session.Id);
    }

    public async Task<IReadOnlyList<MySessionDto>> ListUpcomingForCurrentStudentAsync(CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId;
        var now = clock.GetUtcNow();
        var extraTime = await db.Accommodations
            .Where(a => a.StudentId == studentId)
            .Select(a => a.ExtraTimePercent)
            .SingleOrDefaultAsync(cancellationToken);

        var sessions = await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.EndsAt >= now && s.Course!.Enrollments.Any(e => e.StudentId == studentId))
            .OrderBy(s => s.StartsAt)
            .Select(s => new { s.Id, CourseCode = s.Course!.Code, s.Title, s.StartsAt, s.DurationMinutes, RoomName = s.Room!.Name })
            .ToListAsync(cancellationToken);

        return sessions
            .Select(s => new MySessionDto(
                s.Id,
                s.CourseCode,
                s.Title,
                s.StartsAt,
                s.StartsAt.AddMinutes(s.DurationMinutes * (100 + extraTime) / 100.0),
                s.RoomName,
                extraTime))
            .ToList();
    }

    public async Task<IReadOnlyList<MySessionDto>> ListRecentForCurrentInvigilatorAsync(int days, CancellationToken cancellationToken)
    {
        var invigilatorId = currentUser.UserId;
        var everySession = currentUser.IsInRole(Roles.Administrator);
        var now = clock.GetUtcNow();
        var from = now.AddDays(-days);
        return await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.EndsAt < now && s.EndsAt >= from && (everySession || s.Invigilators.Any(i => i.InvigilatorId == invigilatorId))
                && !db.Attempts.Any(a => a.ExamSessionId == s.Id && a.Status == Domain.Attempts.AttemptStatus.InProgress))
            .OrderByDescending(s => s.StartsAt)
            .Select(s => new MySessionDto(s.Id, s.Course!.Code, s.Title, s.StartsAt, s.EndsAt, s.Room!.Name, 0))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MySessionDto>> ListAssignedToCurrentInvigilatorAsync(CancellationToken cancellationToken)
    {
        var invigilatorId = currentUser.UserId;
        var everySession = currentUser.IsInRole(Roles.Administrator);
        var now = clock.GetUtcNow();
        return await db.ExamSessions
            .AsNoTracking()
            .Where(s => (s.EndsAt >= now || db.Attempts.Any(a => a.ExamSessionId == s.Id && a.Status == Domain.Attempts.AttemptStatus.InProgress))
                && (everySession || s.Invigilators.Any(i => i.InvigilatorId == invigilatorId)))
            .OrderBy(s => s.StartsAt)
            .Select(s => new MySessionDto(s.Id, s.Course!.Code, s.Title, s.StartsAt, s.EndsAt, s.Room!.Name, 0))
            .ToListAsync(cancellationToken);
    }

    private async Task<List<string>> FindSchedulingProblemsAsync(CreateSessionRequest request, CancellationToken cancellationToken)
    {
        var problems = new List<string>();
        var start = request.StartsAt;
        var end = start.AddMinutes(request.DurationMinutes);

        if (start <= clock.GetUtcNow())
        {
            problems.Add("The start time is in the past. Choose a future date and time.");
        }

        if (request.DurationMinutes > MaxDurationMinutes)
        {
            problems.Add($"An exam can last at most {MaxDurationMinutes} minutes.");
        }

        var course = await db.Courses
            .Where(c => c.Id == request.CourseId)
            .Select(c => new { c.Code, StudentIds = c.Enrollments.Select(e => e.StudentId).ToList() })
            .SingleOrDefaultAsync(cancellationToken);
        var room = await db.Rooms.SingleOrDefaultAsync(r => r.Id == request.RoomId, cancellationToken);
        if (course is null || room is null)
        {
            problems.Add("The selected course or room no longer exists. Reload the page and choose again.");
            return problems;
        }

        if (course.StudentIds.Count > room.Capacity)
        {
            problems.Add($"{room.Name} seats {room.Capacity}, but {course.Code} has {course.StudentIds.Count} students. Choose a larger room.");
        }

        foreach (var invigilatorId in request.InvigilatorIds)
        {
            if (!await userDirectory.IsInRoleAsync(invigilatorId, Roles.Invigilator, cancellationToken))
            {
                problems.Add("One of the selected invigilators no longer has the Invigilator role.");
                break;
            }
        }

        var studentIds = course.StudentIds;
        var searchFrom = start - ClashSearchWindow;
        var searchTo = end + ClashSearchWindow;
        var nearby = await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.StartsAt > searchFrom && s.StartsAt < searchTo)
            .Select(s => new
            {
                s.Title,
                s.StartsAt,
                s.EndsAt,
                s.DurationMinutes,
                s.RoomId,
                CourseCode = s.Course!.Code,
                InvigilatorIds = s.Invigilators.Select(i => i.InvigilatorId).ToList(),
                SharedStudentIds = s.Course.Enrollments.Select(e => e.StudentId).Where(id => studentIds.Contains(id)).ToList(),
            })
            .ToListAsync(cancellationToken);

        foreach (var other in nearby.Where(o => ExamSession.Overlaps(start, end, o.StartsAt, o.EndsAt)))
        {
            if (other.RoomId == request.RoomId)
            {
                problems.Add($"{room.Name} is already booked for {other.CourseCode} {other.Title} at that time.");
            }

            if (other.InvigilatorIds.Intersect(request.InvigilatorIds).Any())
            {
                problems.Add($"An invigilator is already assigned to {other.CourseCode} {other.Title} at that time.");
            }
        }

        var sharedStudents = nearby.SelectMany(o => o.SharedStudentIds).Distinct().ToList();
        var extraTime = await db.Accommodations
            .Where(a => sharedStudents.Contains(a.StudentId))
            .ToDictionaryAsync(a => a.StudentId, a => a.ExtraTimePercent, cancellationToken);

        var clashingStudents = 0;
        string? firstClash = null;
        foreach (var studentId in sharedStudents)
        {
            var percent = extraTime.GetValueOrDefault(studentId);
            var studentEnd = start.AddMinutes(request.DurationMinutes * (100 + percent) / 100.0);
            var clash = nearby.FirstOrDefault(o =>
                o.SharedStudentIds.Contains(studentId)
                && ExamSession.Overlaps(start, studentEnd, o.StartsAt, o.StartsAt.AddMinutes(o.DurationMinutes * (100 + percent) / 100.0)));
            if (clash is not null)
            {
                clashingStudents++;
                firstClash ??= $"{clash.CourseCode} {clash.Title}";
            }
        }

        if (clashingStudents > 0)
        {
            problems.Add($"{Wording.Count(clashingStudents, "student", "students")} in {course.Code} also {(clashingStudents == 1 ? "sits" : "sit")} {firstClash} at an overlapping time, counting any extra time.");
        }

        return problems;
    }

    private async Task QueueScheduledEmailsAsync(ExamSession session, CancellationToken cancellationToken)
    {
        var details = await db.Courses
            .Where(c => c.Id == session.CourseId)
            .Select(c => new { c.Code, StudentIds = c.Enrollments.Select(e => e.StudentId).ToList() })
            .SingleAsync(cancellationToken);
        var roomName = await db.Rooms.Where(r => r.Id == session.RoomId).Select(r => r.Name).SingleAsync(cancellationToken);
        var students = await userDirectory.GetByIdsAsync(details.StudentIds, cancellationToken);

        foreach (var student in students.Values)
        {
            notifier.Queue(
                student.Email,
                $"Exam scheduled: {details.Code} {session.Title}",
                $"Dear {student.FullName},\n\n{details.Code} {session.Title} is scheduled for {KigaliTime.Format(session.StartsAt)} (Kigali time) in {roomName}. " +
                "Sign in to the AUCA Exam Portal to see the details, including any extra time you receive.\n\nAUCA Exam Office");
        }
    }
}
