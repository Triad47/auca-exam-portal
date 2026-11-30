using System.Globalization;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Integrity;

public sealed record ConductFlagDto(
    long Id, IntegrityEventType Type, DateTimeOffset At, string Details, bool Reviewed, string? ReviewedBy, string? ReviewNotes);

public sealed record ConductIncidentDto(int Id, IncidentCategory Category, DateTimeOffset At, string Description, string ReportedBy);

public sealed record ConductCaseDto(IntegrityOutcome Outcome, string Notes, string DecidedBy, DateTimeOffset DecidedAt);

public sealed record ConductStudentDto(
    string StudentId, string Name, string? StudentNumber, AttendanceStatus? Attendance,
    IReadOnlyList<ConductFlagDto> Flags, IReadOnlyList<ConductIncidentDto> Incidents, ConductCaseDto? Case)
{
    public int Unreviewed => Flags.Count(f => !f.Reviewed);

    public bool NeedsDecision => Case is null && (Flags.Count > 0 || Incidents.Count > 0);
}

public sealed record ConductReportDto(
    int SessionId, string CourseCode, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Room, int Enrolled,
    bool CanDecide, IReadOnlyList<ConductStudentDto> Students, IReadOnlyList<ConductIncidentDto> RoomIncidents, bool IsOver = true)
{
    public int FlagCount => Students.Sum(s => s.Flags.Count);

    public int Unreviewed => Students.Sum(s => s.Unreviewed);

    public int AwaitingDecision => Students.Count(s => s.NeedsDecision);
}

public sealed record ConductSummaryDto(
    int SessionId, string CourseCode, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
    int StudentsConcerned, int Flags, int Unreviewed, int Incidents, int AwaitingDecision);

public sealed record ConductMarkDto(int Flags, IntegrityOutcome? Outcome);

public sealed record DecideConductRequest(int SessionId, string StudentId, IntegrityOutcome Outcome, string Notes);

// Brings together everything recorded about how students behaved in an exam: the exam room's automatic flags, the
// invigilator's review notes and incident reports, attendance, and the exam office's decision. It reports; it never
// changes a mark or labels anyone a cheat on its own.
public sealed class ConductReportService(
    IAppDbContext db, ICurrentUser currentUser, IUserDirectory users, ScheduleService scheduling, AuditLog auditLog, TimeProvider clock)
{
    // For opening the report on screen. Each opening is recorded, because it shows named students' flags and incidents.
    public async Task<ConductReportDto?> OpenReportAsync(int sessionId, CancellationToken cancellationToken)
    {
        var report = await GetReportAsync(sessionId, cancellationToken);
        if (report is not null)
        {
            await auditLog.RecordViewAsync("ConductReportViewed", "ExamSession", sessionId.ToString(CultureInfo.InvariantCulture), null, cancellationToken);
        }

        return report;
    }

    public async Task<ConductReportDto?> GetReportAsync(int sessionId, CancellationToken cancellationToken)
    {
        if (!await CanReadAsync(sessionId, cancellationToken)) { return null; }
        var session = await db.ExamSessions.AsNoTracking().Where(s => s.Id == sessionId)
            .Select(s => new { s.Id, CourseCode = s.Course!.Code, s.Title, s.StartsAt, s.DurationMinutes, Room = s.Room!.Name, Enrolled = s.Course.Enrollments.Count })
            .SingleOrDefaultAsync(cancellationToken);
        if (session is null) { return null; }

        var flags = await db.IntegrityEvents.AsNoTracking().Where(e => e.ExamSessionId == sessionId && e.EventType != IntegrityEventType.InvigilatorWarning)
            .OrderBy(e => e.Timestamp).ToListAsync(cancellationToken);
        var incidents = await db.IncidentReports.AsNoTracking().Where(i => i.ExamSessionId == sessionId)
            .OrderBy(i => i.OccurredAt).ToListAsync(cancellationToken);
        var cases = await db.IntegrityCases.AsNoTracking().Where(c => c.ExamSessionId == sessionId).ToListAsync(cancellationToken);
        var attendance = await db.AttendanceRecords.AsNoTracking().Where(a => a.ExamSessionId == sessionId)
            .ToDictionaryAsync(a => a.StudentId, a => a.Status, cancellationToken);

        var studentIds = flags.Select(f => f.StudentId).Concat(incidents.Where(i => i.StudentId != null).Select(i => i.StudentId!))
            .Concat(cases.Select(c => c.StudentId)).Distinct().ToList();
        var people = await users.GetByIdsAsync(
            studentIds.Concat(flags.Where(f => f.ReviewedById != null).Select(f => f.ReviewedById!))
                .Concat(incidents.Select(i => i.ReportedById)).Concat(cases.Select(c => c.DecidedById)).Distinct().ToList(),
            cancellationToken);
        string NameOf(string? id) => id is not null && people.TryGetValue(id, out var p) ? p.FullName : "Unknown";

        ConductIncidentDto Incident(IncidentReport i) => new(i.Id, i.Category, i.OccurredAt, i.Description, NameOf(i.ReportedById));

        var students = studentIds.Select(id =>
            {
                var own = cases.SingleOrDefault(c => c.StudentId == id);
                return new ConductStudentDto(id, NameOf(id), people.GetValueOrDefault(id)?.StudentNumber,
                    attendance.TryGetValue(id, out var status) ? status : null,
                    flags.Where(f => f.StudentId == id).Select(f => new ConductFlagDto(
                        f.Id, f.EventType, f.Timestamp, f.Details, f.Reviewed, f.ReviewedById is null ? null : NameOf(f.ReviewedById), f.ReviewNotes)).ToList(),
                    incidents.Where(i => i.StudentId == id).Select(Incident).ToList(),
                    own is null ? null : new ConductCaseDto(own.Outcome, own.Notes, NameOf(own.DecidedById), own.DecidedAt));
            })
            // Students still waiting for a decision first, then those with the most recorded.
            .OrderBy(s => !s.NeedsDecision).ThenByDescending(s => s.Flags.Count + (s.Incidents.Count * 2)).ThenBy(s => s.Name)
            .ToList();

        var isOver = await scheduling.IsOverAsync(session.Id, cancellationToken);
        return new ConductReportDto(session.Id, session.CourseCode, session.Title, session.StartsAt, session.StartsAt.AddMinutes(session.DurationMinutes),
            session.Room, session.Enrolled, currentUser.IsInRole(Roles.ExamOfficer) && isOver, students,
            incidents.Where(i => i.StudentId == null).Select(Incident).ToList(), isOver);
    }

    public async Task<Result> DecideAsync(DecideConductRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.ExamOfficer) || currentUser.UserId is not { } deciderId)
        {
            return Result.Failure("Only the exam office records a decision about a student's conduct.");
        }

        if (!Enum.IsDefined(request.Outcome)) { return Result.Failure("Choose an outcome."); }
        // A decision is about the whole sitting, so it waits until every student has finished and every flag is in.
        if (!await scheduling.IsOverAsync(request.SessionId, cancellationToken))
        {
            return Result.Failure("This exam has not finished yet. Record a decision once every student has finished, when the full report is in.");
        }
        var notes = request.Notes?.Trim() ?? string.Empty;
        if (notes.Length == 0 || notes.Length > IntegrityCase.MaxNotesLength)
        {
            return Result.Failure($"Explain the decision in {IntegrityCase.MaxNotesLength} characters or fewer. The student may ask to see it.");
        }

        var enrolled = await db.ExamSessions.AnyAsync(
            s => s.Id == request.SessionId && s.Course!.Enrollments.Any(e => e.StudentId == request.StudentId), cancellationToken);
        if (!enrolled) { return Result.Failure("This student is not enrolled in the course for this exam."); }

        var now = clock.GetUtcNow();
        var existing = await db.IntegrityCases.SingleOrDefaultAsync(
            c => c.ExamSessionId == request.SessionId && c.StudentId == request.StudentId, cancellationToken);
        if (existing is null)
        {
            db.IntegrityCases.Add(new IntegrityCase(request.SessionId, request.StudentId, request.Outcome, notes, deciderId, now));
        }
        else
        {
            existing.Decide(request.Outcome, notes, deciderId, now);
        }

        auditLog.Record(existing is null ? "ConductDecided" : "ConductDecisionChanged", nameof(IntegrityCase),
            $"{request.SessionId.ToString(CultureInfo.InvariantCulture)}/{request.StudentId}", $"{request.Outcome}: {notes}");
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    // Every exam that has anything recorded, newest first, for the exam office's list of reports.
    public async Task<IReadOnlyList<ConductSummaryDto>> ListAsync(CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.ExamOfficer)) { return []; }
        var flags = await db.IntegrityEvents.AsNoTracking().Where(e => e.EventType != IntegrityEventType.InvigilatorWarning)
            .Select(e => new { e.ExamSessionId, e.StudentId, e.Reviewed }).ToListAsync(cancellationToken);
        var incidents = await db.IncidentReports.AsNoTracking().Select(i => new { i.ExamSessionId, i.StudentId }).ToListAsync(cancellationToken);
        var cases = await db.IntegrityCases.AsNoTracking().Select(c => new { c.ExamSessionId, c.StudentId }).ToListAsync(cancellationToken);
        var sessionIds = flags.Select(f => f.ExamSessionId).Concat(incidents.Select(i => i.ExamSessionId)).Distinct().ToList();
        var sessions = await db.ExamSessions.AsNoTracking().Where(s => sessionIds.Contains(s.Id))
            .Select(s => new { s.Id, CourseCode = s.Course!.Code, s.Title, s.StartsAt, s.DurationMinutes }).ToListAsync(cancellationToken);

        return sessions.Select(s =>
            {
                var concerned = flags.Where(f => f.ExamSessionId == s.Id).Select(f => f.StudentId)
                    .Concat(incidents.Where(i => i.ExamSessionId == s.Id && i.StudentId != null).Select(i => i.StudentId!)).Distinct().ToList();
                var decided = cases.Where(c => c.ExamSessionId == s.Id).Select(c => c.StudentId).ToHashSet();
                return new ConductSummaryDto(s.Id, s.CourseCode, s.Title, s.StartsAt, s.StartsAt.AddMinutes(s.DurationMinutes), concerned.Count,
                    flags.Count(f => f.ExamSessionId == s.Id), flags.Count(f => f.ExamSessionId == s.Id && !f.Reviewed),
                    incidents.Count(i => i.ExamSessionId == s.Id), concerned.Count(id => !decided.Contains(id)));
            })
            .OrderByDescending(s => s.StartsAt).ToList();
    }

    // Flag counts and decisions per student for one exam, shown beside each mark on the results page.
    public async Task<IReadOnlyDictionary<string, ConductMarkDto>> MarksForSessionAsync(int sessionId, CancellationToken cancellationToken)
    {
        if (!await CanReadAsync(sessionId, cancellationToken)) { return new Dictionary<string, ConductMarkDto>(); }
        var flags = await db.IntegrityEvents.AsNoTracking()
            .Where(e => e.ExamSessionId == sessionId && e.EventType != IntegrityEventType.InvigilatorWarning)
            .GroupBy(e => e.StudentId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        var cases = await db.IntegrityCases.AsNoTracking().Where(c => c.ExamSessionId == sessionId)
            .ToDictionaryAsync(c => c.StudentId, c => c.Outcome, cancellationToken);
        return flags.Keys.Concat(cases.Keys).Distinct().ToDictionary(id => id,
            id => new ConductMarkDto(flags.GetValueOrDefault(id), cases.TryGetValue(id, out var outcome) ? outcome : null));
    }

    private async Task<bool> CanReadAsync(int sessionId, CancellationToken cancellationToken) =>
        currentUser.IsInRole(Roles.ExamOfficer) || await scheduling.CanInvigilateAsync(sessionId, cancellationToken);
}
