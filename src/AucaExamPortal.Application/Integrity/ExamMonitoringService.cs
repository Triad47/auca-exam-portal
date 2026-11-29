using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Attempts;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Scheduling;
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
    IReadOnlyList<IntegrityEventListItemDto> RecentFlags);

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
    ICurrentUser currentUser,
    IUserDirectory userDirectory,
    AuditLog auditLog,
    TimeProvider clock)
{
    public async Task<bool> IsInvigilatorAssignedAsync(
        int examSessionId, string? invigilatorId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(invigilatorId))
        {
            return false;
        }

        return await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.Id == examSessionId)
            .AnyAsync(s => s.Invigilators.Any(i => i.InvigilatorId == invigilatorId), cancellationToken);
    }

    public async Task<Result<SessionMonitoringOverviewDto>> GetMonitoringOverviewAsync(
        int examSessionId, CancellationToken cancellationToken)
    {
        var invigilatorId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(invigilatorId))
        {
            return Result<SessionMonitoringOverviewDto>.Failure("You must be signed in to view session monitoring.");
        }

        var session = await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.Id == examSessionId)
            .Select(s => new
            {
                s.Id,
                CourseCode = s.Course!.Code,
                CourseTitle = s.Course.Title,
                ExamTitle = s.Title,
                s.StartsAt,
                s.EndsAt,
                s.DurationMinutes,
                RoomName = s.Room!.Name,
                IsAssigned = s.Invigilators.Any(i => i.InvigilatorId == invigilatorId),
                EnrolledStudentIds = s.Course.Enrollments.Select(e => e.StudentId).ToList(),
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (session is null)
        {
            return Result<SessionMonitoringOverviewDto>.Failure("Exam session not found.");
        }

        if (!session.IsAssigned)
        {
            return Result<SessionMonitoringOverviewDto>.Failure("You are not assigned to invigilate this exam session.");
        }

        var userMap = await userDirectory.GetByIdsAsync(session.EnrolledStudentIds, cancellationToken);

        var attempts = await db.Attempts
            .AsNoTracking()
            .Where(a => a.ExamSessionId == examSessionId)
            .Select(a => new
            {
                a.Id,
                a.StudentId,
                a.Status,
                a.StartedAt,
                a.SubmittedAt,
                a.ExtraMinutes,
            })
            .ToListAsync(cancellationToken);

        var accommodations = await db.Accommodations
            .AsNoTracking()
            .Where(a => session.EnrolledStudentIds.Contains(a.StudentId))
            .ToDictionaryAsync(a => a.StudentId, a => a.ExtraTimePercent, cancellationToken);

        var flagCounts = await db.IntegrityEvents
            .AsNoTracking()
            .Where(e => e.ExamSessionId == examSessionId)
            .GroupBy(e => e.StudentId)
            .Select(group => new { StudentId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.StudentId, group => group.Count, cancellationToken);

        var recentFlags = await db.IntegrityEvents
            .AsNoTracking()
            .Where(e => e.ExamSessionId == examSessionId)
            .OrderByDescending(e => e.Timestamp)
            .Take(50)
            .Select(e => new IntegrityEventListItemDto(
                e.Id,
                e.ExamSessionId,
                e.StudentId,
                e.AttemptId,
                e.EventType,
                e.Timestamp,
                e.Details,
                e.Reviewed,
                e.ReviewedById,
                e.ReviewedAt,
                e.ReviewNotes))
            .ToListAsync(cancellationToken);

        var now = clock.GetUtcNow();
        var studentDtos = new List<StudentMonitoringDto>();

        foreach (var studentId in session.EnrolledStudentIds)
        {
            userMap.TryGetValue(studentId, out var user);
            var attempt = attempts.FirstOrDefault(a => a.StudentId == studentId);
            var extraTimePercent = accommodations.GetValueOrDefault(studentId, 0);

            DateTimeOffset? endsAt = null;
            long? remainingSeconds = null;
            bool isActive = false;

            if (attempt is not null)
            {
                endsAt = session.StartsAt
                    .AddMinutes(session.DurationMinutes * (100 + extraTimePercent) / 100.0)
                    .AddMinutes(attempt.ExtraMinutes);

                remainingSeconds = Math.Max(0, (long)(endsAt.Value - now).TotalSeconds);
                isActive = attempt.Status == AttemptStatus.InProgress && remainingSeconds > 0;
            }

            var studentFlagCount = flagCounts.GetValueOrDefault(studentId);

            studentDtos.Add(new StudentMonitoringDto(
                studentId,
                user?.StudentNumber,
                user?.FullName ?? "Unknown Student",
                attempt?.Id,
                attempt?.Status,
                attempt?.StartedAt,
                endsAt,
                attempt?.ExtraMinutes ?? 0,
                remainingSeconds,
                isActive,
                studentFlagCount,
                attempt?.SubmittedAt));
        }

        return Result<SessionMonitoringOverviewDto>.Success(new SessionMonitoringOverviewDto(
            session.Id,
            session.CourseCode,
            session.CourseTitle,
            session.ExamTitle,
            session.StartsAt,
            session.EndsAt,
            session.DurationMinutes,
            session.RoomName,
            studentDtos.OrderBy(s => s.FullName).ToList(),
            recentFlags));
    }

    public async Task<Result> WarnStudentAsync(
        WarnStudentRequest request, CancellationToken cancellationToken)
    {
        var invigilatorId = currentUser.UserId;
        if (!await IsInvigilatorAssignedAsync(request.ExamSessionId, invigilatorId, cancellationToken))
        {
            return Result.Failure("You are not assigned to invigilate this exam session.");
        }

        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return Result.Failure("Enter a warning message to send to the student.");
        }

        var attempt = await db.Attempts
            .SingleOrDefaultAsync(a => a.Id == request.AttemptId, cancellationToken);

        if (attempt is null || attempt.ExamSessionId != request.ExamSessionId)
        {
            return Result.Failure("Exam attempt not found in this session.");
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            return Result.Failure($"Cannot warn a student whose attempt is {attempt.Status}.");
        }

        var now = clock.GetUtcNow();
        var warningEvent = new IntegrityEvent(
            request.ExamSessionId,
            attempt.StudentId,
            attempt.Id,
            IntegrityEventType.InvigilatorWarning,
            now,
            $"Invigilator warning: {request.Message.Trim()}");

        db.IntegrityEvents.Add(warningEvent);
        auditLog.Record("StudentWarned", nameof(Attempt), attempt.Id.ToString(), $"Warning from {invigilatorId}: {request.Message.Trim()}");
        await db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result<ExtendStudentTimeOutcomeDto>> ExtendStudentTimeAsync(
        ExtendStudentTimeRequest request, CancellationToken cancellationToken)
    {
        var invigilatorId = currentUser.UserId;
        if (!await IsInvigilatorAssignedAsync(request.ExamSessionId, invigilatorId, cancellationToken))
        {
            return Result<ExtendStudentTimeOutcomeDto>.Failure("You are not assigned to invigilate this exam session.");
        }

        if (request.ExtraMinutes <= 0)
        {
            return Result<ExtendStudentTimeOutcomeDto>.Failure("Extra time must be at least 1 minute.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return Result<ExtendStudentTimeOutcomeDto>.Failure("Enter a reason for the extra time extension.");
        }

        var attempt = await db.Attempts
            .SingleOrDefaultAsync(a => a.Id == request.AttemptId, cancellationToken);

        if (attempt is null || attempt.ExamSessionId != request.ExamSessionId)
        {
            return Result<ExtendStudentTimeOutcomeDto>.Failure("Exam attempt not found in this session.");
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            return Result<ExtendStudentTimeOutcomeDto>.Failure($"Cannot extend time on an attempt that is {attempt.Status}.");
        }

        var session = await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.Id == request.ExamSessionId)
            .Select(s => new { s.StartsAt, s.DurationMinutes })
            .SingleAsync(cancellationToken);

        var extraTimePercent = await db.Accommodations
            .Where(a => a.StudentId == attempt.StudentId)
            .Select(a => a.ExtraTimePercent)
            .SingleOrDefaultAsync(cancellationToken);

        attempt.ExtendDuration(request.ExtraMinutes);
        auditLog.Record("ExamTimeExtended", nameof(Attempt), attempt.Id.ToString(), $"Added {request.ExtraMinutes}m. Reason: {request.Reason.Trim()}");
        await db.SaveChangesAsync(cancellationToken);

        var newEndsAt = session.StartsAt
            .AddMinutes(session.DurationMinutes * (100 + extraTimePercent) / 100.0)
            .AddMinutes(attempt.ExtraMinutes);

        var now = clock.GetUtcNow();
        var remainingSeconds = Math.Max(0, (long)(newEndsAt - now).TotalSeconds);

        return Result<ExtendStudentTimeOutcomeDto>.Success(new ExtendStudentTimeOutcomeDto(
            attempt.Id,
            attempt.ExtraMinutes,
            newEndsAt,
            remainingSeconds));
    }

    public async Task<Result<ForceSubmitOutcomeDto>> ForceSubmitStudentAsync(
        ForceSubmitRequest request, CancellationToken cancellationToken)
    {
        var invigilatorId = currentUser.UserId;
        if (!await IsInvigilatorAssignedAsync(request.ExamSessionId, invigilatorId, cancellationToken))
        {
            return Result<ForceSubmitOutcomeDto>.Failure("You are not assigned to invigilate this exam session.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return Result<ForceSubmitOutcomeDto>.Failure("Enter a reason for force submitting the exam.");
        }

        var attempt = await db.Attempts
            .SingleOrDefaultAsync(a => a.Id == request.AttemptId, cancellationToken);

        if (attempt is null || attempt.ExamSessionId != request.ExamSessionId)
        {
            return Result<ForceSubmitOutcomeDto>.Failure("Exam attempt not found in this session.");
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            return Result<ForceSubmitOutcomeDto>.Failure($"Cannot force submit an attempt that is {attempt.Status}.");
        }

        var now = clock.GetUtcNow();
        var receipt = AttemptService.GenerateSubmissionReference(attempt.Id);
        attempt.Submit(receipt, now);

        auditLog.Record("ExamAttemptForceSubmitted", nameof(Attempt), attempt.Id.ToString(), $"Force submitted by {invigilatorId}. Reason: {request.Reason.Trim()} Reference: {receipt}");
        await db.SaveChangesAsync(cancellationToken);

        return Result<ForceSubmitOutcomeDto>.Success(new ForceSubmitOutcomeDto(
            attempt.Id,
            receipt,
            attempt.SubmittedAt!.Value));
    }

    public async Task<Result> BroadcastAnnouncementAsync(
        BroadcastAnnouncementRequest request, CancellationToken cancellationToken)
    {
        var invigilatorId = currentUser.UserId;
        if (!await IsInvigilatorAssignedAsync(request.ExamSessionId, invigilatorId, cancellationToken))
        {
            return Result.Failure("You are not assigned to invigilate this exam session.");
        }

        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return Result.Failure("Enter announcement text to send to all students.");
        }

        auditLog.Record("SessionAnnouncement", nameof(ExamSession), request.ExamSessionId.ToString(), request.Message.Trim());
        await db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
