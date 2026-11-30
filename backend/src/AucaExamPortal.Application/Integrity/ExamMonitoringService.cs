using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application.Attempts;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Integrity;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Integrity;

public sealed record SessionMonitoringOverviewDto(
    int ExamSessionId,
    string CourseCode,
    string CourseTitle,
    string ExamTitle,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int DurationMinutes,
    string RoomName,
    IReadOnlyList<StudentMonitoringDto> Students,
    IReadOnlyList<MonitoringFlagDto> RecentFlags,
    bool HasEnded = false,
    bool HasStarted = true);

public sealed record MonitoringFlagDto(
    long Id,
    int AttemptId,
    string StudentName,
    IntegrityEventType EventType,
    DateTimeOffset Timestamp,
    string Details,
    bool Reviewed,
    string? ReviewNotes);

public sealed record StudentMonitoringDto(
    string StudentId,
    string? StudentNumber,
    string FullName,
    int? AttemptId,
    AttemptStatus? Status,
    DateTimeOffset? StartedAt,
    DateTimeOffset? EndsAt,
    int ExtraMinutes,
    long? RemainingSeconds,
    bool IsActive,
    int FlagCount,
    DateTimeOffset? SubmittedAt);

public sealed record WarnStudentRequest(
    int ExamSessionId,
    int AttemptId,
    string Message);

public sealed record ExtendStudentTimeRequest(
    int ExamSessionId,
    int AttemptId,
    int ExtraMinutes,
    string Reason);

public sealed record ExtendStudentTimeOutcomeDto(
    int AttemptId,
    int TotalExtraMinutes,
    DateTimeOffset NewEndsAt,
    long RemainingSeconds);

public sealed record ForceSubmitRequest(
    int ExamSessionId,
    int AttemptId,
    string Reason);

public sealed record ForceSubmitOutcomeDto(
    int AttemptId,
    string SubmissionReference,
    DateTimeOffset SubmittedAt);

public sealed record BroadcastAnnouncementRequest(
    int ExamSessionId,
    string Message);

public sealed class ExamMonitoringService(
    IAppDbContext db,
    ScheduleService scheduling,
    CourseService courses,
    AuditLog auditLog,
    AttemptService attempts,
    TimeProvider clock)
{
    public const int MaxMessageLength = 250;
    public const int MaxReasonLength = 500;
    public const int MaxExtraMinutes = 120;

    private const string NotAssignedError = "You are not assigned to invigilate this exam session. Open a session from My sessions.";

    public async Task<Result<SessionMonitoringOverviewDto>> GetMonitoringOverviewAsync(
        int examSessionId, CancellationToken cancellationToken)
    {
        if (!await scheduling.CanInvigilateAsync(examSessionId, cancellationToken))
        {
            return Result<SessionMonitoringOverviewDto>.Failure(NotAssignedError);
        }

        var session = (await scheduling.GetSessionAsync(examSessionId, cancellationToken))!;
        var students = (await courses.GetDetailsAsync(session.CourseId, cancellationToken))?.Students ?? [];
        var attemptsByStudent = (await attempts.ListForSessionAsync(examSessionId, cancellationToken))
            .ToDictionary(a => a.StudentId);
        var flagCounts = await db.IntegrityEvents
            .AsNoTracking()
            .Where(e => e.ExamSessionId == examSessionId)
            .GroupBy(e => e.StudentId)
            .Select(group => new { StudentId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.StudentId, group => group.Count, cancellationToken);
        var names = students.ToDictionary(s => s.Id, s => s.FullName);
        var recentFlags = (await db.IntegrityEvents
            .AsNoTracking()
            .Where(e => e.ExamSessionId == examSessionId)
            .OrderByDescending(e => e.Timestamp)
            .Take(50)
            .ToListAsync(cancellationToken))
            .Select(e => new MonitoringFlagDto(e.Id, e.AttemptId, names.GetValueOrDefault(e.StudentId, "Student no longer enrolled"),
                e.EventType, e.Timestamp, e.Details, e.Reviewed, e.ReviewNotes))
            .ToList();

        var now = clock.GetUtcNow();
        var rows = students.Select(student =>
        {
            var attempt = attemptsByStudent.GetValueOrDefault(student.Id);
            long? remaining = attempt is null ? null : Math.Max(0, (long)(attempt.EndsAt - now).TotalSeconds);
            return new StudentMonitoringDto(
                student.Id,
                student.StudentNumber,
                student.FullName,
                attempt?.AttemptId,
                attempt?.Status,
                attempt?.StartedAt,
                attempt?.EndsAt,
                attempt?.ExtraMinutes ?? 0,
                remaining,
                attempt?.Status == AttemptStatus.InProgress && remaining > 0,
                flagCounts.GetValueOrDefault(student.Id),
                attempt?.SubmittedAt);
        }).OrderBy(s => s.FullName).ToList();

        return Result<SessionMonitoringOverviewDto>.Success(new SessionMonitoringOverviewDto(
            session.Id,
            session.CourseCode,
            session.CourseTitle,
            session.Title,
            session.StartsAt,
            session.EndsAt,
            session.DurationMinutes,
            session.RoomName,
            rows,
            recentFlags,
            // Over once the scheduled end has passed and nobody is still writing, for example with extra time.
            HasEnded: clock.GetUtcNow() >= session.EndsAt && !rows.Any(r => r.IsActive),
            HasStarted: clock.GetUtcNow() >= session.StartsAt));
    }

    public async Task<Result> WarnStudentAsync(
        WarnStudentRequest request, CancellationToken cancellationToken)
    {
        if (!await scheduling.CanInvigilateAsync(request.ExamSessionId, cancellationToken))
        {
            return Result.Failure(NotAssignedError);
        }

        if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Trim().Length > MaxMessageLength)
        {
            return Result.Failure($"Enter a warning of {MaxMessageLength} characters or fewer.");
        }

        var attempt = (await attempts.ListForSessionAsync(request.ExamSessionId, cancellationToken))
            .SingleOrDefault(a => a.AttemptId == request.AttemptId);
        if (attempt is null || attempt.Status != AttemptStatus.InProgress)
        {
            return Result.Failure("This student is not sitting the exam right now. Reload the monitor.");
        }

        var message = request.Message.Trim();
        db.IntegrityEvents.Add(new IntegrityEvent(
            request.ExamSessionId,
            attempt.StudentId,
            attempt.AttemptId,
            IntegrityEventType.InvigilatorWarning,
            clock.GetUtcNow(),
            message));
        auditLog.Record("StudentWarned", "Attempt", attempt.AttemptId.ToString(), message);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<ExtendStudentTimeOutcomeDto>> ExtendStudentTimeAsync(
        ExtendStudentTimeRequest request, CancellationToken cancellationToken)
    {
        if (!await scheduling.CanInvigilateAsync(request.ExamSessionId, cancellationToken))
        {
            return Result<ExtendStudentTimeOutcomeDto>.Failure(NotAssignedError);
        }

        if (request.ExtraMinutes is < 1 or > MaxExtraMinutes)
        {
            return Result<ExtendStudentTimeOutcomeDto>.Failure($"Enter between 1 and {MaxExtraMinutes} extra minutes.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > MaxReasonLength)
        {
            return Result<ExtendStudentTimeOutcomeDto>.Failure($"Enter a reason of {MaxReasonLength} characters or fewer.");
        }

        // Attempts owns the attempt rows, so the change goes through its service.
        var extended = await attempts.ExtendTimeAsync(
            request.AttemptId, request.ExamSessionId, request.ExtraMinutes, request.Reason, cancellationToken);
        if (!extended.Succeeded)
        {
            return Result<ExtendStudentTimeOutcomeDto>.Failure(extended.Error!);
        }

        var attempt = (await attempts.ListForSessionAsync(request.ExamSessionId, cancellationToken))
            .Single(a => a.AttemptId == request.AttemptId);
        return Result<ExtendStudentTimeOutcomeDto>.Success(new ExtendStudentTimeOutcomeDto(
            request.AttemptId,
            attempt.ExtraMinutes,
            attempt.EndsAt,
            Math.Max(0, (long)(attempt.EndsAt - clock.GetUtcNow()).TotalSeconds)));
    }

    public async Task<Result<ForceSubmitOutcomeDto>> ForceSubmitStudentAsync(
        ForceSubmitRequest request, CancellationToken cancellationToken)
    {
        if (!await scheduling.CanInvigilateAsync(request.ExamSessionId, cancellationToken))
        {
            return Result<ForceSubmitOutcomeDto>.Failure(NotAssignedError);
        }

        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > MaxReasonLength)
        {
            return Result<ForceSubmitOutcomeDto>.Failure($"Enter a reason of {MaxReasonLength} characters or fewer.");
        }

        // Force submit goes through Attempts so the student's saved answers still reach grading.
        var submitted = await attempts.ForceSubmitAsync(
            request.AttemptId, request.ExamSessionId, $"Force submitted by an invigilator. Reason: {request.Reason.Trim()}", cancellationToken);
        if (!submitted.Succeeded)
        {
            return Result<ForceSubmitOutcomeDto>.Failure(submitted.Error!);
        }

        return Result<ForceSubmitOutcomeDto>.Success(new ForceSubmitOutcomeDto(
            submitted.Value.AttemptId,
            submitted.Value.SubmissionReference,
            submitted.Value.SubmittedAt));
    }

    public async Task<Result> BroadcastAnnouncementAsync(
        BroadcastAnnouncementRequest request, CancellationToken cancellationToken)
    {
        if (!await scheduling.CanInvigilateAsync(request.ExamSessionId, cancellationToken))
        {
            return Result.Failure(NotAssignedError);
        }

        if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Trim().Length > MaxMessageLength)
        {
            return Result.Failure($"Enter an announcement of {MaxMessageLength} characters or fewer.");
        }

        // Announcements reach students who have the exam open, so before the start and after the end nobody would see them.
        var session = await scheduling.GetSessionAsync(request.ExamSessionId, cancellationToken);
        if (session is not null && clock.GetUtcNow() < session.StartsAt)
        {
            return Result.Failure($"This session has not started yet. Announcements reach students once they open the exam, from {KigaliTime.FormatTime(session.StartsAt)}.");
        }

        if (await scheduling.IsOverAsync(request.ExamSessionId, cancellationToken))
        {
            return Result.Failure("This session has ended and nobody is still writing, so there is no one to send an announcement to.");
        }

        auditLog.Record("SessionAnnouncement", "ExamSession", request.ExamSessionId.ToString(), request.Message.Trim());
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
