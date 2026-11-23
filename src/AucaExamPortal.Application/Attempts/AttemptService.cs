using System.Security.Cryptography;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Domain.Attempts;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Attempts;

public sealed record StartAttemptOutcomeDto(
    int AttemptId,
    int ExamSessionId,
    string SessionToken,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    AttemptStatus Status);

public sealed record AttemptAccessDto(
    int AttemptId,
    int ExamSessionId,
    string StudentId,
    AttemptStatus Status,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int ExtraMinutes,
    bool IsActiveSession,
    IReadOnlyList<SavedAnswerDto> Answers);

public sealed record SavedAnswerDto(int QuestionId, string? AnswerText, DateTimeOffset LastSavedAt);

public sealed class AttemptService(
    IAppDbContext db,
    ICurrentUser currentUser,
    AuditLog auditLog,
    TimeProvider clock)
{
    public async Task<Result<StartAttemptOutcomeDto>> StartOrResumeAttemptAsync(
        int examSessionId, string? ipAddress, CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return Result<StartAttemptOutcomeDto>.Failure("You must be signed in to start an exam.");
        }

        var now = clock.GetUtcNow();

        var session = await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.Id == examSessionId)
            .Select(s => new
            {
                s.Id,
                s.StartsAt,
                s.DurationMinutes,
                IsEnrolled = s.Course!.Enrollments.Any(e => e.StudentId == studentId),
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (session is null)
        {
            return Result<StartAttemptOutcomeDto>.Failure(
                "The selected exam session does not exist. Return to your exams list and choose an available session.");
        }

        if (!session.IsEnrolled)
        {
            return Result<StartAttemptOutcomeDto>.Failure(
                "You are not enrolled in the course for this exam. Contact the registrar's office if this is an error.");
        }

        var extraTimePercent = await db.Accommodations
            .Where(a => a.StudentId == studentId)
            .Select(a => a.ExtraTimePercent)
            .SingleOrDefaultAsync(cancellationToken);

        var scheduledEnd = session.StartsAt.AddMinutes(session.DurationMinutes * (100 + extraTimePercent) / 100.0);

        if (now < session.StartsAt)
        {
            return Result<StartAttemptOutcomeDto>.Failure(
                $"This exam has not started yet. It begins at {KigaliTime.Format(session.StartsAt)}.");
        }

        // Enforce one active session per student across the portal: end any other in-progress attempts.
        var otherActiveAttempts = await db.Attempts
            .Where(a => a.StudentId == studentId && a.ExamSessionId != examSessionId && a.Status == AttemptStatus.InProgress)
            .ToListAsync(cancellationToken);

        foreach (var other in otherActiveAttempts)
        {
            other.EndForNewSession();
        }

        var attempt = await db.Attempts
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.ExamSessionId == examSessionId && a.StudentId == studentId, cancellationToken);

        var newSessionToken = GenerateSessionToken();

        if (attempt is not null)
        {
            if (attempt.Status == AttemptStatus.Submitted)
            {
                return Result<StartAttemptOutcomeDto>.Failure(
                    "You have already submitted this exam. Each student may submit only once.");
            }

            var effectiveEnd = scheduledEnd.AddMinutes(attempt.ExtraMinutes);
            if (now >= effectiveEnd)
            {
                return Result<StartAttemptOutcomeDto>.Failure(
                    "This exam session has ended. Submissions are no longer accepted.");
            }

            // Starting on a second device generates a new session token, invalidating the previous device.
            if (attempt.Status == AttemptStatus.InProgress)
            {
                attempt.ReplaceSessionToken(newSessionToken, ipAddress);
            }
            else
            {
                attempt.Resume(newSessionToken, ipAddress);
            }

            await db.SaveChangesAsync(cancellationToken);

            return Result<StartAttemptOutcomeDto>.Success(new StartAttemptOutcomeDto(
                attempt.Id,
                attempt.ExamSessionId,
                newSessionToken,
                session.StartsAt,
                effectiveEnd,
                attempt.Status));
        }

        if (now >= scheduledEnd)
        {
            return Result<StartAttemptOutcomeDto>.Failure(
                "This exam session has ended. Submissions are no longer accepted.");
        }

        attempt = new Attempt(examSessionId, studentId, newSessionToken, now, ipAddress);
        db.Attempts.Add(attempt);
        await db.SaveChangesAsync(cancellationToken);

        auditLog.Record("ExamAttemptStarted", nameof(Attempt), attempt.Id.ToString(), $"Session {examSessionId}");
        await db.SaveChangesAsync(cancellationToken);

        return Result<StartAttemptOutcomeDto>.Success(new StartAttemptOutcomeDto(
            attempt.Id,
            attempt.ExamSessionId,
            newSessionToken,
            session.StartsAt,
            scheduledEnd,
            attempt.Status));
    }

    public async Task<Result<AttemptAccessDto>> GetAttemptForStudentAsync(
        int attemptId, string sessionToken, CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return Result<AttemptAccessDto>.Failure("You must be signed in to view your exam attempt.");
        }

        var attempt = await db.Attempts
            .AsNoTracking()
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == attemptId, cancellationToken);

        if (attempt is null)
        {
            return Result<AttemptAccessDto>.Failure("The requested exam attempt was not found.");
        }

        if (attempt.StudentId != studentId)
        {
            return Result<AttemptAccessDto>.Failure("You can only access your own exam attempts.");
        }

        var session = await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.Id == attempt.ExamSessionId)
            .Select(s => new { s.StartsAt, s.DurationMinutes })
            .SingleAsync(cancellationToken);

        var extraTimePercent = await db.Accommodations
            .Where(a => a.StudentId == studentId)
            .Select(a => a.ExtraTimePercent)
            .SingleOrDefaultAsync(cancellationToken);

        var endsAt = session.StartsAt.AddMinutes(session.DurationMinutes * (100 + extraTimePercent) / 100.0)
            .AddMinutes(attempt.ExtraMinutes);

        var isActiveSession = attempt.Status == AttemptStatus.InProgress
            && string.Equals(attempt.SessionToken, sessionToken, StringComparison.Ordinal);

        var answers = attempt.Answers
            .Select(ans => new SavedAnswerDto(ans.QuestionId, ans.AnswerText, ans.LastSavedAt))
            .ToList();

        return Result<AttemptAccessDto>.Success(new AttemptAccessDto(
            attempt.Id,
            attempt.ExamSessionId,
            attempt.StudentId,
            attempt.Status,
            session.StartsAt,
            endsAt,
            attempt.ExtraMinutes,
            isActiveSession,
            answers));
    }

    private static string GenerateSessionToken() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
}
