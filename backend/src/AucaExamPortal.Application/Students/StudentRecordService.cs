using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Results;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Students;

public enum StudentExamStatus
{
    Upcoming = 1,
    OpenNotStarted,
    Writing,
    Submitted,
    DidNotSit,
}

public sealed record StudentExamRowDto(
    int SessionId, string CourseCode, string Title, DateTimeOffset StartsAt, StudentExamStatus Status, AttendanceStatus? Attendance,
    decimal? Percentage, string? Grade, bool Published, int Flags, int Incidents, IntegrityOutcome? Outcome, AppealStatus? Appeal);

public sealed record StudentCourseDto(int Id, string Code, string Title);

public sealed record StudentRecordDto(
    UserSummaryDto Student, int ExtraTimePercent, string? ExtraTimeReason, IReadOnlyList<StudentCourseDto> Courses, IReadOnlyList<StudentExamRowDto> Exams);

// One page with everything the exam office needs about a student: courses, every exam with attendance, mark,
// recorded conduct and appeals. Read only.
public sealed class StudentRecordService(IAppDbContext db, ICurrentUser currentUser, IUserDirectory users, TimeProvider clock, AuditLog auditLog)
{
    public async Task<StudentRecordDto?> GetAsync(string studentId, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.ExamOfficer) || !await users.IsInRoleAsync(studentId, Roles.Student, cancellationToken)) { return null; }
        var student = (await users.GetByIdsAsync([studentId], cancellationToken)).GetValueOrDefault(studentId);
        if (student is null) { return null; }

        var now = clock.GetUtcNow();
        var extra = await db.Accommodations.AsNoTracking().Where(a => a.StudentId == studentId)
            .Select(a => new { a.ExtraTimePercent, a.Note }).SingleOrDefaultAsync(cancellationToken);
        var courses = await db.Courses.AsNoTracking().Where(c => c.Enrollments.Any(e => e.StudentId == studentId))
            .OrderBy(c => c.Code).Select(c => new StudentCourseDto(c.Id, c.Code, c.Title)).ToListAsync(cancellationToken);
        var courseIds = courses.Select(c => c.Id).ToList();
        var sessions = await db.ExamSessions.AsNoTracking().Where(s => courseIds.Contains(s.CourseId))
            .OrderByDescending(s => s.StartsAt)
            .Select(s => new { s.Id, CourseCode = s.Course!.Code, s.Title, s.StartsAt, s.DurationMinutes }).ToListAsync(cancellationToken);
        var sessionIds = sessions.Select(s => s.Id).ToList();

        var attempts = await db.Attempts.AsNoTracking().Where(a => a.StudentId == studentId && sessionIds.Contains(a.ExamSessionId))
            .ToDictionaryAsync(a => a.ExamSessionId, a => a.Status, cancellationToken);
        var attendance = await db.AttendanceRecords.AsNoTracking().Where(a => a.StudentId == studentId)
            .ToDictionaryAsync(a => a.ExamSessionId, a => a.Status, cancellationToken);
        var marks = (await db.ResultEntries.AsNoTracking().Where(r => r.StudentId == studentId).ToListAsync(cancellationToken))
            .GroupBy(r => r.ExamSessionId).ToDictionary(g => g.Key, g => g.MaxBy(r => r.Id)!);
        var published = await db.ResultPublications.AsNoTracking().Where(p => sessionIds.Contains(p.ExamSessionId))
            .Select(p => p.ExamSessionId).ToListAsync(cancellationToken);
        var flags = await db.IntegrityEvents.AsNoTracking()
            .Where(e => e.StudentId == studentId && e.EventType != IntegrityEventType.InvigilatorWarning)
            .GroupBy(e => e.ExamSessionId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        var incidents = await db.IncidentReports.AsNoTracking().Where(i => i.StudentId == studentId)
            .GroupBy(i => i.ExamSessionId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        var cases = await db.IntegrityCases.AsNoTracking().Where(c => c.StudentId == studentId)
            .ToDictionaryAsync(c => c.ExamSessionId, c => c.Outcome, cancellationToken);
        var appeals = (await db.Appeals.AsNoTracking().Where(a => a.StudentId == studentId).ToListAsync(cancellationToken))
            .GroupBy(a => a.ExamSessionId).ToDictionary(g => g.Key, g => g.MaxBy(a => a.Id)!.Status);

        var rows = sessions.Select(s =>
        {
            var ends = s.StartsAt.AddMinutes(s.DurationMinutes * (100 + (extra?.ExtraTimePercent ?? 0)) / 100.0);
            // A recorded mark means the student sat the exam, even when it was marked on paper outside the portal.
            var status = marks.ContainsKey(s.Id) && !attempts.ContainsKey(s.Id) ? StudentExamStatus.Submitted
                : attempts.TryGetValue(s.Id, out var attempt)
                ? attempt == AttemptStatus.InProgress && now < ends ? StudentExamStatus.Writing : StudentExamStatus.Submitted
                : now < s.StartsAt ? StudentExamStatus.Upcoming : now < ends ? StudentExamStatus.OpenNotStarted : StudentExamStatus.DidNotSit;
            var mark = marks.GetValueOrDefault(s.Id);
            return new StudentExamRowDto(s.Id, s.CourseCode, s.Title, s.StartsAt, status, attendance.TryGetValue(s.Id, out var a) ? a : null,
                mark?.Percentage, mark is null ? null : GradeScale.GradeFor(mark.Percentage), published.Contains(s.Id),
                flags.GetValueOrDefault(s.Id), incidents.GetValueOrDefault(s.Id), cases.TryGetValue(s.Id, out var o) ? o : null,
                appeals.TryGetValue(s.Id, out var ap) ? ap : null);
        }).ToList();

        // Personal records are recorded when opened, so it is clear later who looked at a student and when.
        await auditLog.RecordViewAsync("StudentRecordViewed", "User", studentId, student.FullName, cancellationToken);
        return new StudentRecordDto(student, extra?.ExtraTimePercent ?? 0, extra?.Note, courses, rows);
    }
}
