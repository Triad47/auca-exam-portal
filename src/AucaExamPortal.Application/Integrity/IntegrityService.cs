using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Integrity;

public sealed record IntegrityPolicyDto(
    int ExamSessionId,
    IntegrityPresetLevel PresetLevel,
    bool RandomizeQuestions,
    bool BlockCopyPaste,
    bool TrackTabSwitches,
    int? MaxTabSwitchesAllowed,
    bool EnforceFullscreen,
    bool ShowWatermark,
    bool RequireIpMatch,
    string? AllowedIpRange,
    bool IsLocked);

public sealed record ConfigurePolicyRequest(
    int ExamSessionId,
    IntegrityPresetLevel PresetLevel,
    bool RandomizeQuestions = false,
    bool BlockCopyPaste = false,
    bool TrackTabSwitches = false,
    int? MaxTabSwitchesAllowed = null,
    bool EnforceFullscreen = false,
    bool ShowWatermark = true,
    bool RequireIpMatch = false,
    string? AllowedIpRange = null);

public sealed record RecordIntegrityEventRequest(
    int ExamSessionId,
    int AttemptId,
    string SessionToken,
    IntegrityEventType EventType,
    string Details);

public sealed record IntegrityEventListItemDto(
    long Id,
    int ExamSessionId,
    string StudentId,
    int AttemptId,
    IntegrityEventType EventType,
    DateTimeOffset Timestamp,
    string Details,
    bool Reviewed,
    string? ReviewedById,
    DateTimeOffset? ReviewedAt,
    string? ReviewNotes);

public sealed class IntegrityService(
    IAppDbContext db,
    ICurrentUser currentUser,
    AuditLog auditLog,
    TimeProvider clock)
{
    public async Task<IntegrityPolicyDto?> GetPolicyForSessionAsync(
        int examSessionId, CancellationToken cancellationToken)
    {
        var session = await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.Id == examSessionId)
            .Select(s => new { s.Id, s.StartsAt })
            .SingleOrDefaultAsync(cancellationToken);

        if (session is null)
        {
            return null;
        }

        var policy = await db.ExamIntegrityPolicies
            .AsNoTracking()
            .SingleOrDefaultAsync(p => p.ExamSessionId == examSessionId, cancellationToken);

        var now = clock.GetUtcNow();
        var isLocked = now >= session.StartsAt;

        if (policy is null)
        {
            var defaultLow = ExamIntegrityPolicy.CreateLow(examSessionId);
            return new IntegrityPolicyDto(
                examSessionId,
                defaultLow.PresetLevel,
                defaultLow.RandomizeQuestions,
                defaultLow.BlockCopyPaste,
                defaultLow.TrackTabSwitches,
                defaultLow.MaxTabSwitchesAllowed,
                defaultLow.EnforceFullscreen,
                defaultLow.ShowWatermark,
                defaultLow.RequireIpMatch,
                defaultLow.AllowedIpRange,
                isLocked);
        }

        return new IntegrityPolicyDto(
            policy.ExamSessionId,
            policy.PresetLevel,
            policy.RandomizeQuestions,
            policy.BlockCopyPaste,
            policy.TrackTabSwitches,
            policy.MaxTabSwitchesAllowed,
            policy.EnforceFullscreen,
            policy.ShowWatermark,
            policy.RequireIpMatch,
            policy.AllowedIpRange,
            isLocked);
    }

    public async Task<Result> ConfigurePolicyAsync(
        ConfigurePolicyRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.ExamOfficer) && !currentUser.IsInRole(Roles.Administrator))
        {
            return Result.Failure("Only the exam office can change integrity settings. Ask an exam officer to make this change.");
        }

        var session = await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.Id == request.ExamSessionId)
            .Select(s => new { s.Id, s.StartsAt })
            .SingleOrDefaultAsync(cancellationToken);

        if (session is null)
        {
            return Result.Failure("The selected exam session does not exist.");
        }

        var now = clock.GetUtcNow();
        if (now >= session.StartsAt)
        {
            return Result.Failure("Integrity policy cannot be modified after the exam session has started.");
        }

        var policy = await db.ExamIntegrityPolicies
            .SingleOrDefaultAsync(p => p.ExamSessionId == request.ExamSessionId, cancellationToken);

        if (policy is null)
        {
            policy = ExamIntegrityPolicy.CreateLow(request.ExamSessionId);
            db.ExamIntegrityPolicies.Add(policy);
        }

        if (request.PresetLevel == IntegrityPresetLevel.Custom)
        {
            policy.UpdateCustom(
                session.StartsAt,
                now,
                request.RandomizeQuestions,
                request.BlockCopyPaste,
                request.TrackTabSwitches,
                request.MaxTabSwitchesAllowed,
                request.EnforceFullscreen,
                request.ShowWatermark,
                request.RequireIpMatch,
                request.AllowedIpRange);
        }
        else
        {
            policy.ApplyPreset(request.PresetLevel, session.StartsAt, now, request.AllowedIpRange);
        }

        auditLog.Record("ExamIntegrityPolicyConfigured", nameof(ExamIntegrityPolicy), policy.ExamSessionId.ToString(), $"Preset {policy.PresetLevel}");
        await db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    // Integrity events are strictly flags for human review. They never automatically fail or penalize a student.
    public async Task<Result> RecordEventAsync(
        RecordIntegrityEventRequest request, CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return Result.Failure("You must be signed in to record an integrity event.");
        }

        var attempt = await db.Attempts
            .AsNoTracking()
            .Where(a => a.Id == request.AttemptId)
            .Select(a => new { a.Id, a.StudentId, a.ExamSessionId, a.SessionToken })
            .SingleOrDefaultAsync(cancellationToken);

        if (attempt is null || attempt.StudentId != studentId)
        {
            return Result.Failure("Exam attempt not found or unauthorized.");
        }

        if (attempt.ExamSessionId != request.ExamSessionId)
        {
            return Result.Failure("Exam session does not match the attempt.");
        }

        if (!string.Equals(attempt.SessionToken, request.SessionToken, StringComparison.Ordinal))
        {
            return Result.Failure("Session token is invalid.");
        }

        var evt = new IntegrityEvent(
            request.ExamSessionId,
            studentId,
            request.AttemptId,
            request.EventType,
            clock.GetUtcNow(),
            request.Details);

        db.IntegrityEvents.Add(evt);
        await db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<IReadOnlyList<IntegrityEventListItemDto>> ListEventsForSessionAsync(
        int examSessionId, CancellationToken cancellationToken)
    {
        return await db.IntegrityEvents
            .AsNoTracking()
            .Where(e => e.ExamSessionId == examSessionId)
            .OrderByDescending(e => e.Timestamp)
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
    }

    public async Task<Result> ReviewEventAsync(
        long eventId, string? reviewNotes, CancellationToken cancellationToken)
    {
        var invigilatorId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(invigilatorId))
        {
            return Result.Failure("You must be signed in to review an integrity event.");
        }

        var evt = await db.IntegrityEvents.SingleOrDefaultAsync(e => e.Id == eventId, cancellationToken);
        var assigned = evt is not null && await db.ExamSessions.AnyAsync(
            s => s.Id == evt.ExamSessionId && s.Invigilators.Any(i => i.InvigilatorId == invigilatorId),
            cancellationToken);
        if (evt is null || !assigned)
        {
            return Result.Failure("This integrity flag is not available. Review flags only for sessions you invigilate.");
        }

        evt.MarkReviewed(invigilatorId, clock.GetUtcNow(), reviewNotes);
        auditLog.Record("IntegrityEventReviewed", nameof(IntegrityEvent), evt.Id.ToString(), $"Reviewed by {invigilatorId}");
        await db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
