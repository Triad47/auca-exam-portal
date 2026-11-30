using System.Net;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Attempts;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Domain.Attempts;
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
    AttemptService attempts,
    ScheduleService scheduling,
    TimeProvider clock)
{
    public const int MaxEventsPerAttempt = 500;

    public const int MaxTabSwitchLimit = 50;

    // The browser may only report what it can see. Network mismatches are detected by the server and warnings
    // come from invigilators, so a student cannot forge either kind.
    private static readonly IntegrityEventType[] BrowserEventTypes =
        [IntegrityEventType.TabSwitched, IntegrityEventType.FullscreenExited, IntegrityEventType.CopyPasteAttempted, IntegrityEventType.DeveloperToolsOpened];

    public async Task<IntegrityPolicyDto?> GetPolicyForSessionAsync(
        int examSessionId, CancellationToken cancellationToken)
    {
        var session = await scheduling.GetSessionAsync(examSessionId, cancellationToken);
        if (session is null)
        {
            return null;
        }

        var policy = await db.ExamIntegrityPolicies
            .AsNoTracking()
            .SingleOrDefaultAsync(p => p.ExamSessionId == examSessionId, cancellationToken)
            ?? (await db.IntegrityDefaults.AsNoTracking().SingleOrDefaultAsync(cancellationToken))?.CreatePolicyFor(examSessionId)
            ?? ExamIntegrityPolicy.CreateLow(examSessionId);

        return new IntegrityPolicyDto(
            examSessionId,
            policy.PresetLevel,
            policy.RandomizeQuestions,
            policy.BlockCopyPaste,
            policy.TrackTabSwitches,
            policy.MaxTabSwitchesAllowed,
            policy.EnforceFullscreen,
            policy.ShowWatermark,
            policy.RequireIpMatch,
            policy.AllowedIpRange,
            clock.GetUtcNow() >= session.StartsAt);
    }

    public async Task<Result> ConfigurePolicyAsync(
        ConfigurePolicyRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.ExamOfficer) && !currentUser.IsInRole(Roles.Administrator))
        {
            return Result.Failure("Only the exam office can change integrity settings. Ask an exam officer to make this change.");
        }

        var session = await scheduling.GetSessionAsync(request.ExamSessionId, cancellationToken);
        if (session is null)
        {
            return Result.Failure("This exam session does not exist. Choose a session from the schedule.");
        }

        var now = clock.GetUtcNow();
        if (now >= session.StartsAt)
        {
            return Result.Failure("Integrity settings cannot be modified after the exam session has started.");
        }

        if (!Enum.IsDefined(request.PresetLevel))
        {
            return Result.Failure("Choose one of the listed integrity levels.");
        }

        var range = string.IsNullOrWhiteSpace(request.AllowedIpRange) ? null : request.AllowedIpRange.Trim();
        if (range is not null && (range.Length > ExamIntegrityPolicy.MaxAllowedIpRangeLength || !TryParseNetwork(range, out _)))
        {
            return Result.Failure("Enter the allowed network as an address range such as 10.20.0.0/16, or leave it empty.");
        }

        if (request.MaxTabSwitchesAllowed is < 1 or > MaxTabSwitchLimit)
        {
            return Result.Failure($"Allow between 1 and {MaxTabSwitchLimit} tab switches, or leave the limit empty.");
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
                range is not null,
                range);
        }
        else
        {
            policy.ApplyPreset(request.PresetLevel, session.StartsAt, now, range);
        }

        auditLog.Record("ExamIntegrityPolicyConfigured", nameof(ExamIntegrityPolicy), policy.ExamSessionId.ToString(),
            range is null ? $"Preset {policy.PresetLevel}" : $"Preset {policy.PresetLevel}, network {range}");
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    // Integrity events are strictly flags for human review. They never automatically fail or penalize a student.
    // Returns the new flag's id, so the live monitor can offer to review it straight away.
    public async Task<Result<long>> RecordEventAsync(
        RecordIntegrityEventRequest request, CancellationToken cancellationToken)
    {
        if (!BrowserEventTypes.Contains(request.EventType))
        {
            return Result<long>.Failure("This kind of event cannot be reported from the exam room.");
        }

        var details = request.Details?.Trim();
        if (string.IsNullOrEmpty(details) || details.Length > IntegrityEvent.MaxDetailsLength)
        {
            return Result<long>.Failure($"Describe the event in {IntegrityEvent.MaxDetailsLength} characters or fewer.");
        }

        var attempt = await FindOpenAttemptAsync(request.AttemptId, request.SessionToken, cancellationToken);
        if (attempt is null || attempt.ExamSessionId != request.ExamSessionId)
        {
            return Result<long>.Failure("This exam is not open on this device. Reload the exam page.");
        }

        // Enough for any real exam. Beyond it, a script could fill the database and the invigilator's screen.
        if (await db.IntegrityEvents.CountAsync(e => e.AttemptId == attempt.AttemptId, cancellationToken) >= MaxEventsPerAttempt)
        {
            return Result<long>.Failure("This exam has reported the most events allowed. The invigilator has already been told.");
        }

        var integrityEvent = new IntegrityEvent(
            attempt.ExamSessionId, attempt.StudentId, attempt.AttemptId, request.EventType, clock.GetUtcNow(), details);
        db.IntegrityEvents.Add(integrityEvent);
        await db.SaveChangesAsync(cancellationToken);
        return Result<long>.Success(integrityEvent.Id);
    }

    // Called when the exam room opens. Records one flag per attempt when the student connects from outside
    // the network the exam office allowed. The student is not blocked; an invigilator decides what it means.
    public async Task<bool> CheckNetworkAsync(
        int attemptId, string sessionToken, IPAddress? address, CancellationToken cancellationToken)
    {
        var attempt = await FindOpenAttemptAsync(attemptId, sessionToken, cancellationToken);
        if (attempt is null || address is null)
        {
            return false;
        }

        var policy = await GetPolicyForSessionAsync(attempt.ExamSessionId, cancellationToken);
        if (policy is not { RequireIpMatch: true } || !TryParseNetwork(policy.AllowedIpRange!, out var network))
        {
            return false;
        }

        var client = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        if (network.Contains(client) || await db.IntegrityEvents.AnyAsync(
            e => e.AttemptId == attemptId && e.EventType == IntegrityEventType.IpMismatch, cancellationToken))
        {
            return false;
        }

        db.IntegrityEvents.Add(new IntegrityEvent(attempt.ExamSessionId, attempt.StudentId, attempt.AttemptId,
            IntegrityEventType.IpMismatch, clock.GetUtcNow(), $"Connected from {client}, outside the allowed network {policy.AllowedIpRange}."));
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<IntegrityEventListItemDto>> ListEventsForSessionAsync(
        int examSessionId, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.ExamOfficer) &&
            !await scheduling.CanInvigilateAsync(examSessionId, cancellationToken))
        {
            return [];
        }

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
        if (reviewNotes?.Trim().Length > IntegrityEvent.MaxReviewNotesLength)
        {
            return Result.Failure($"Keep review notes to {IntegrityEvent.MaxReviewNotesLength} characters or fewer.");
        }

        var evt = await db.IntegrityEvents.SingleOrDefaultAsync(e => e.Id == eventId, cancellationToken);
        if (evt is null || !await scheduling.CanInvigilateAsync(evt.ExamSessionId, cancellationToken))
        {
            return Result.Failure("This integrity flag is not available. Review flags only for sessions you invigilate.");
        }

        evt.MarkReviewed(currentUser.UserId!, clock.GetUtcNow(), string.IsNullOrWhiteSpace(reviewNotes) ? null : reviewNotes);
        auditLog.Record("IntegrityEventReviewed", nameof(IntegrityEvent), evt.Id.ToString(), "Reviewed by the invigilator");
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    // Accepts a range such as 10.20.0.0/16 or a single address, which is treated as a range of one.
    internal static bool TryParseNetwork(string value, out IPNetwork network)
    {
        if (IPNetwork.TryParse(value, out network))
        {
            return true;
        }

        if (IPAddress.TryParse(value, out var single))
        {
            network = new IPNetwork(single, single.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 32 : 128);
            return true;
        }

        return false;
    }

    private async Task<AttemptAccessDto?> FindOpenAttemptAsync(int attemptId, string sessionToken, CancellationToken cancellationToken)
    {
        var access = await attempts.GetAttemptForStudentAsync(attemptId, sessionToken, cancellationToken);
        return access.Succeeded && access.Value.IsActiveSession && access.Value.Status == AttemptStatus.InProgress ? access.Value : null;
    }
}
