using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Integrity;

public sealed record InvigilatedSessionDto(int Id, string Name, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Room);

public sealed record AttendanceRowDto(string StudentId, string StudentName, string? StudentNumber, AttendanceStatus? Status, string? ExamActivity);

public sealed record AttendanceSheetDto(InvigilatedSessionDto Session, IReadOnlyList<AttendanceRowDto> Rows, DateTimeOffset? LastMarkedAt)
{
    public int Count(AttendanceStatus status) => Rows.Count(r => r.Status == status);

    public int NotMarked => Rows.Count(r => r.Status is null);
}

public sealed record AttendanceMark(string StudentId, AttendanceStatus Status);

public sealed record IncidentDto(
    int Id, DateTimeOffset OccurredAt, IncidentCategory Category, string? StudentName, string? StudentNumber, string Description, string ReportedBy);

public sealed record IncidentLogDto(InvigilatedSessionDto Session, IReadOnlyList<IncidentDto> Incidents, IReadOnlyList<AttendanceRowDto> Students);

public sealed record ReportIncidentRequest(int ExamSessionId, string? StudentId, IncidentCategory Category, string Description);

// Attendance and incident reports for a session. Only invigilators assigned to the session write them;
// the exam office reads them. Like integrity flags, neither changes a student's attempt or mark.
public sealed class InvigilationService(
    IAppDbContext db, ICurrentUser currentUser, IUserDirectory users, ScheduleService scheduling, AuditLog auditLog, TimeProvider clock)
{
    private const string AccessError = "This session is unavailable. Choose one of the sessions assigned to you.";
    private static readonly TimeSpan OpensBeforeStart = TimeSpan.FromHours(1);
    // Long enough to write up what happened; after that the exam office has decided on these records and they stay as they are.
    private static readonly TimeSpan ClosesAfterEnd = TimeSpan.FromDays(3);

    public async Task<Result<AttendanceSheetDto>> GetAttendanceAsync(int sessionId, CancellationToken cancellationToken)
    {
        if (!await CanReadAsync(sessionId, cancellationToken)) { return Result<AttendanceSheetDto>.Failure(AccessError); }
        var session = await LoadSessionAsync(sessionId, cancellationToken);
        var rows = await LoadStudentsAsync(sessionId, cancellationToken);
        var lastMarked = await db.AttendanceRecords.AsNoTracking().Where(a => a.ExamSessionId == sessionId)
            .Select(a => (DateTimeOffset?)a.MarkedAt).MaxAsync(cancellationToken);
        return Result<AttendanceSheetDto>.Success(new AttendanceSheetDto(session, rows, lastMarked));
    }

    public async Task<Result> SaveAttendanceAsync(int sessionId, IReadOnlyList<AttendanceMark> marks, CancellationToken cancellationToken)
    {
        if (!await IsAssignedAsync(sessionId, cancellationToken)) { return Result.Failure(AccessError); }
        var session = await LoadSessionAsync(sessionId, cancellationToken);
        var now = clock.GetUtcNow();
        if (now < session.StartsAt - OpensBeforeStart)
        {
            return Result.Failure($"Attendance opens one hour before the exam, at {KigaliTime.FormatTime(session.StartsAt - OpensBeforeStart)}.");
        }

        if (now > session.EndsAt + ClosesAfterEnd)
        {
            return Result.Failure("Attendance for this exam closed three days after it ended. Ask the exam office if a mark is wrong.");
        }

        var enrolled = await EnrolledStudentIdsAsync(sessionId, cancellationToken);
        if (marks.Any(m => !enrolled.Contains(m.StudentId) || !Enum.IsDefined(m.Status)) || marks.Select(m => m.StudentId).Distinct().Count() != marks.Count)
        {
            return Result.Failure("Mark each student on this session's list once, as present, late or absent. Reload the page and try again.");
        }

        var existing = await db.AttendanceRecords.Where(a => a.ExamSessionId == sessionId).ToDictionaryAsync(a => a.StudentId, cancellationToken);
        foreach (var mark in marks)
        {
            if (existing.TryGetValue(mark.StudentId, out var record))
            {
                if (record.Status != mark.Status) { record.Mark(mark.Status, currentUser.UserId!, now); }
            }
            else
            {
                db.AttendanceRecords.Add(new AttendanceRecord(sessionId, mark.StudentId, mark.Status, currentUser.UserId!, now));
            }
        }

        auditLog.Record("AttendanceTaken", "ExamSession", sessionId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            $"{marks.Count(m => m.Status == AttendanceStatus.Present)} present, {marks.Count(m => m.Status == AttendanceStatus.Late)} late, {marks.Count(m => m.Status == AttendanceStatus.Absent)} absent");
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<IncidentLogDto>> GetIncidentsAsync(int sessionId, CancellationToken cancellationToken)
    {
        if (!await CanReadAsync(sessionId, cancellationToken)) { return Result<IncidentLogDto>.Failure(AccessError); }
        var session = await LoadSessionAsync(sessionId, cancellationToken);
        var reports = await db.IncidentReports.AsNoTracking().Where(i => i.ExamSessionId == sessionId)
            .OrderByDescending(i => i.OccurredAt).ToListAsync(cancellationToken);
        var people = await users.GetByIdsAsync(
            reports.SelectMany(r => new[] { r.StudentId, r.ReportedById }).OfType<string>().Distinct().ToList(), cancellationToken);
        var incidents = reports.Select(r =>
        {
            var student = r.StudentId is null ? null : people.GetValueOrDefault(r.StudentId);
            return new IncidentDto(r.Id, r.OccurredAt, r.Category, student?.FullName, student?.StudentNumber, r.Description,
                people.GetValueOrDefault(r.ReportedById)?.FullName ?? "Invigilator");
        }).ToList();
        return Result<IncidentLogDto>.Success(new IncidentLogDto(session, incidents, await LoadStudentsAsync(sessionId, cancellationToken)));
    }

    public async Task<Result> ReportIncidentAsync(ReportIncidentRequest request, CancellationToken cancellationToken)
    {
        if (!await IsAssignedAsync(request.ExamSessionId, cancellationToken)) { return Result.Failure(AccessError); }
        var session = await LoadSessionAsync(request.ExamSessionId, cancellationToken);
        var now = clock.GetUtcNow();
        if (now < session.StartsAt - OpensBeforeStart)
        {
            return Result.Failure("Incident reports open one hour before the exam starts.");
        }

        if (now > session.EndsAt + ClosesAfterEnd)
        {
            return Result.Failure("Incident reports for this exam closed three days after it ended. Tell the exam office directly.");
        }

        if (!Enum.IsDefined(request.Category))
        {
            return Result.Failure("Choose what kind of incident this was.");
        }

        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length > IncidentReport.MaxDescriptionLength)
        {
            return Result.Failure($"Describe what happened in {IncidentReport.MaxDescriptionLength} characters or fewer.");
        }

        var studentId = string.IsNullOrWhiteSpace(request.StudentId) ? null : request.StudentId;
        if (studentId is not null && !(await EnrolledStudentIdsAsync(request.ExamSessionId, cancellationToken)).Contains(studentId))
        {
            return Result.Failure("Choose a student from this session's list, or leave the student empty for the whole room.");
        }

        var report = new IncidentReport(request.ExamSessionId, studentId, request.Category, request.Description, currentUser.UserId!, now, now);
        db.IncidentReports.Add(report);
        auditLog.Record("IncidentReported", nameof(IncidentReport), request.ExamSessionId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            $"{request.Category} in {session.Name}");
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<bool> IsAssignedAsync(int sessionId, CancellationToken cancellationToken) =>
        currentUser.IsInRole(Roles.Invigilator) && await scheduling.CanInvigilateAsync(sessionId, cancellationToken);

    private async Task<bool> CanReadAsync(int sessionId, CancellationToken cancellationToken) =>
        (currentUser.IsInRole(Roles.ExamOfficer) && await db.ExamSessions.AnyAsync(s => s.Id == sessionId, cancellationToken))
        || await IsAssignedAsync(sessionId, cancellationToken);

    private async Task<InvigilatedSessionDto> LoadSessionAsync(int sessionId, CancellationToken cancellationToken) =>
        await db.ExamSessions.AsNoTracking().Where(s => s.Id == sessionId)
            .Select(s => new InvigilatedSessionDto(s.Id, s.Course!.Code + " " + s.Title, s.StartsAt, s.EndsAt, s.Room!.Name))
            .SingleAsync(cancellationToken);

    private async Task<HashSet<string>> EnrolledStudentIdsAsync(int sessionId, CancellationToken cancellationToken) =>
        (await db.ExamSessions.AsNoTracking().Where(s => s.Id == sessionId)
            .SelectMany(s => s.Course!.Enrollments.Select(e => e.StudentId)).ToListAsync(cancellationToken)).ToHashSet();

    private async Task<List<AttendanceRowDto>> LoadStudentsAsync(int sessionId, CancellationToken cancellationToken)
    {
        var studentIds = await EnrolledStudentIdsAsync(sessionId, cancellationToken);
        var people = await users.GetByIdsAsync(studentIds, cancellationToken);
        var marks = await db.AttendanceRecords.AsNoTracking().Where(a => a.ExamSessionId == sessionId)
            .ToDictionaryAsync(a => a.StudentId, a => a.Status, cancellationToken);
        var attempts = await db.Attempts.AsNoTracking().Where(a => a.ExamSessionId == sessionId)
            .Select(a => new { a.StudentId, a.Status }).ToListAsync(cancellationToken);

        return studentIds.Where(people.ContainsKey).Select(id =>
        {
            var statuses = attempts.Where(a => a.StudentId == id).Select(a => a.Status).ToList();
            var activity = statuses.Contains(AttemptStatus.Submitted) ? "Submitted the exam"
                : statuses.Count > 0 ? "Opened the exam" : null;
            return new AttendanceRowDto(id, people[id].FullName, people[id].StudentNumber, marks.TryGetValue(id, out var status) ? status : null, activity);
        }).OrderBy(r => r.StudentNumber).ThenBy(r => r.StudentName).ToList();
    }
}
