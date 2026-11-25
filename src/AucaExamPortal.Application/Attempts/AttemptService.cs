using System.Security.Cryptography;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Exams;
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
    string? SubmissionReference,
    DateTimeOffset? SubmittedAt,
    IReadOnlyList<SavedAnswerDto> Answers);

public sealed record SavedAnswerDto(int QuestionId, string? AnswerText, DateTimeOffset LastSavedAt);

public sealed record SaveAnswerRequest(
    int AttemptId,
    string SessionToken,
    int QuestionId,
    string? AnswerText);

public sealed record SaveAnswerOutcomeDto(
    int QuestionId,
    DateTimeOffset SavedAt);

public sealed record SubmitAttemptRequest(
    int AttemptId,
    string SessionToken);

public sealed record SubmitAttemptOutcomeDto(
    int AttemptId,
    int ExamSessionId,
    string SubmissionReference,
    DateTimeOffset SubmittedAt);

public sealed class AttemptService(
    IAppDbContext db,
    ICurrentUser currentUser,
    AuditLog auditLog,
    IExamPaperService paperService,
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
            attempt.SubmissionReference,
            attempt.SubmittedAt,
            answers));
    }

    public async Task<Result<SaveAnswerOutcomeDto>> SaveAnswerAsync(
        SaveAnswerRequest request, CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return Result<SaveAnswerOutcomeDto>.Failure("You must be signed in to save answers.");
        }

        var attempt = await db.Attempts
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == request.AttemptId, cancellationToken);

        if (attempt is null)
        {
            return Result<SaveAnswerOutcomeDto>.Failure("Exam attempt not found.");
        }

        if (attempt.StudentId != studentId)
        {
            return Result<SaveAnswerOutcomeDto>.Failure("You can only save answers to your own exam attempt.");
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            return Result<SaveAnswerOutcomeDto>.Failure($"This exam cannot be modified because its status is {attempt.Status}.");
        }

        if (!string.Equals(attempt.SessionToken, request.SessionToken, StringComparison.Ordinal))
        {
            return Result<SaveAnswerOutcomeDto>.Failure("This session was ended because the exam was opened on another device.");
        }

        var deadline = await GetDeadlineAsync(attempt, cancellationToken);
        var now = clock.GetUtcNow();
        if (now >= deadline)
        {
            return Result<SaveAnswerOutcomeDto>.Failure("Your exam time has expired. The server is submitting your attempt automatically.");
        }

        var paper = await paperService.GetPaperForSessionAsync(attempt.ExamSessionId, cancellationToken);
        if (paper is null || paper.ExamSessionId != attempt.ExamSessionId)
        {
            return Result<SaveAnswerOutcomeDto>.Failure("The exam paper for this session is unavailable. Contact the invigilator.");
        }

        if (!paper.Questions.Any(question => question.QuestionId == request.QuestionId))
        {
            return Result<SaveAnswerOutcomeDto>.Failure("This question is not part of the exam paper for this session.");
        }

        var answer = attempt.RecordAnswer(request.QuestionId, request.AnswerText, now);
        await db.SaveChangesAsync(cancellationToken);

        return Result<SaveAnswerOutcomeDto>.Success(new SaveAnswerOutcomeDto(answer.QuestionId, answer.LastSavedAt));
    }

    public async Task<Result<SubmitAttemptOutcomeDto>> SubmitAttemptAsync(
        SubmitAttemptRequest request, CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return Result<SubmitAttemptOutcomeDto>.Failure("You must be signed in to submit an exam.");
        }

        var attempt = await db.Attempts
            .SingleOrDefaultAsync(a => a.Id == request.AttemptId, cancellationToken);

        if (attempt is null)
        {
            return Result<SubmitAttemptOutcomeDto>.Failure("Exam attempt not found.");
        }

        if (attempt.StudentId != studentId)
        {
            return Result<SubmitAttemptOutcomeDto>.Failure("You can only submit your own exam attempt.");
        }

        if (attempt.Status == AttemptStatus.Submitted)
        {
            return Result<SubmitAttemptOutcomeDto>.Success(
                new SubmitAttemptOutcomeDto(attempt.Id, attempt.ExamSessionId, attempt.SubmissionReference!, attempt.SubmittedAt!.Value));
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            return Result<SubmitAttemptOutcomeDto>.Failure($"This exam cannot be submitted because its status is {attempt.Status}.");
        }

        if (!string.Equals(attempt.SessionToken, request.SessionToken, StringComparison.Ordinal))
        {
            return Result<SubmitAttemptOutcomeDto>.Failure("This session was ended because the exam was opened on another device.");
        }

        var now = clock.GetUtcNow();
        var deadline = await GetDeadlineAsync(attempt, cancellationToken);
        if (now >= deadline)
        {
            return Result<SubmitAttemptOutcomeDto>.Failure("Your exam time has expired. The server is submitting your attempt automatically.");
        }

        var receipt = GenerateSubmissionReference(attempt.Id);
        attempt.Submit(receipt, now);

        auditLog.Record("ExamAttemptSubmitted", nameof(Attempt), attempt.Id.ToString(), $"Reference {receipt}");
        await db.SaveChangesAsync(cancellationToken);

        return Result<SubmitAttemptOutcomeDto>.Success(
            new SubmitAttemptOutcomeDto(attempt.Id, attempt.ExamSessionId, receipt, attempt.SubmittedAt!.Value));
    }

    public async Task<int> SubmitExpiredAttemptsAsync(CancellationToken cancellationToken)
    {
        var activeAttempts = await (
            from attempt in db.Attempts
            join session in db.ExamSessions on attempt.ExamSessionId equals session.Id
            where attempt.Status == AttemptStatus.InProgress
            select new { Attempt = attempt, Session = session })
            .ToListAsync(cancellationToken);

        if (activeAttempts.Count == 0)
        {
            return 0;
        }

        var studentIds = activeAttempts.Select(entry => entry.Attempt.StudentId).Distinct().ToList();
        var extraTimeByStudent = await db.Accommodations
            .Where(accommodation => studentIds.Contains(accommodation.StudentId))
            .ToDictionaryAsync(accommodation => accommodation.StudentId, accommodation => accommodation.ExtraTimePercent, cancellationToken);

        var now = clock.GetUtcNow();
        var submittedCount = 0;
        foreach (var entry in activeAttempts)
        {
            var deadline = entry.Session.EndsAtFor(extraTimeByStudent.GetValueOrDefault(entry.Attempt.StudentId))
                .AddMinutes(entry.Attempt.ExtraMinutes);
            if (now < deadline)
            {
                continue;
            }

            var receipt = GenerateSubmissionReference(entry.Attempt.Id);
            entry.Attempt.Submit(receipt, deadline);
            auditLog.Record(
                "ExamAttemptAutoSubmitted",
                nameof(Attempt),
                entry.Attempt.Id.ToString(),
                $"Deadline {deadline:u}. Reference {receipt}");
            submittedCount++;
        }

        if (submittedCount > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return submittedCount;
    }

    private async Task<DateTimeOffset> GetDeadlineAsync(Attempt attempt, CancellationToken cancellationToken)
    {
        var session = await db.ExamSessions
            .AsNoTracking()
            .SingleAsync(session => session.Id == attempt.ExamSessionId, cancellationToken);
        var extraTimePercent = await db.Accommodations
            .Where(accommodation => accommodation.StudentId == attempt.StudentId)
            .Select(accommodation => accommodation.ExtraTimePercent)
            .SingleOrDefaultAsync(cancellationToken);

        return session.EndsAtFor(extraTimePercent).AddMinutes(attempt.ExtraMinutes);
    }

    public static string GenerateSubmissionReference(int attemptId)
    {
        var randomSuffix = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToUpperInvariant();
        return $"AUCA-{attemptId:D4}-{randomSuffix}";
    }

    private static string GenerateSessionToken() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
}
