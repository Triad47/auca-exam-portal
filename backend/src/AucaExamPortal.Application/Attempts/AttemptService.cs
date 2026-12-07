using System.Security.Cryptography;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Exams;
using AucaExamPortal.Application.Grading;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.QuestionBank;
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
    string ExamTitle,
    string StudentId,
    AttemptStatus Status,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int ExtraMinutes,
    bool IsActiveSession,
    string? SubmissionReference,
    DateTimeOffset? SubmittedAt,
    ExamPaperDto? Paper,
    IReadOnlyList<SavedAnswerDto> Answers);

public sealed record SavedAnswerDto(Guid QuestionId, IReadOnlyList<Guid> OptionIds, string? AnswerText, DateTimeOffset LastSavedAt);

public sealed record SaveAnswerRequest(
    int AttemptId,
    string SessionToken,
    Guid QuestionId,
    IReadOnlyList<Guid> OptionIds,
    string? AnswerText);

public sealed record SaveAnswerOutcomeDto(
    Guid QuestionId,
    DateTimeOffset SavedAt);

public sealed record SubmitAttemptRequest(
    int AttemptId,
    string SessionToken);

public sealed record SubmitAttemptOutcomeDto(
    int AttemptId,
    int ExamSessionId,
    string SubmissionReference,
    DateTimeOffset SubmittedAt);

public sealed record ExpiredSubmissionOutcome(IReadOnlyList<SubmitAttemptOutcomeDto> Submitted, int Failed);

public sealed record SessionAttemptDto(
    int AttemptId,
    string StudentId,
    AttemptStatus Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? SubmittedAt,
    int ExtraMinutes,
    DateTimeOffset EndsAt);

public sealed class AttemptService(
    IAppDbContext db,
    ICurrentUser currentUser,
    AuditLog auditLog,
    ExamPaperService papers,
    GradingService grading,
    TimeProvider clock)
{
    // The portal runs in one process. A student's saves, hand in and device changes must see each other's writes.
    private static readonly SemaphoreSlim[] StudentLocks = Enumerable.Range(0, 256)
        .Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    public async Task<Result<StartAttemptOutcomeDto>> StartOrResumeAttemptAsync(
        int examSessionId, string? ipAddress, CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return Result<StartAttemptOutcomeDto>.Failure("You must be signed in to start an exam.");
        }

        return await WithStudentLockAsync(studentId, () => StartAsync(examSessionId, studentId, ipAddress, cancellationToken), cancellationToken);
    }

    private async Task<Result<StartAttemptOutcomeDto>> StartAsync(
        int examSessionId, string studentId, string? ipAddress, CancellationToken cancellationToken)
    {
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

        var extraTimePercent = await ExtraTimePercentAsync(studentId, cancellationToken);
        var scheduledEnd = session.StartsAt.AddMinutes(session.DurationMinutes * (100 + extraTimePercent) / 100.0);

        if (now < session.StartsAt)
        {
            return Result<StartAttemptOutcomeDto>.Failure(
                $"This exam has not started yet. It begins at {KigaliTime.Format(session.StartsAt)}.");
        }

        var attempt = await db.Attempts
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

            await EndOtherAttemptsAsync(examSessionId, studentId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);

            return Result<StartAttemptOutcomeDto>.Success(new StartAttemptOutcomeDto(
                attempt.Id,
                attempt.ExamSessionId,
                newSessionToken,
                session.StartsAt,
                effectiveEnd,
                attempt.Status));
        }

        // Extra time lengthens the exam for someone who started; it does not let anyone begin after classmates have
        // finished and left the room, when the questions may already be known.
        if (now >= session.StartsAt.AddMinutes(session.DurationMinutes))
        {
            return Result<StartAttemptOutcomeDto>.Failure(
                "This exam session has ended, so it can no longer be started. Contact the exam office if you were prevented from sitting it.");
        }

        // The Exams feature creates this student's own shuffled paper, or returns it if it already exists.
        var paper = await papers.GetOrCreateAsync(examSessionId, cancellationToken);
        if (!paper.Succeeded)
        {
            return Result<StartAttemptOutcomeDto>.Failure(paper.Error!);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await EndOtherAttemptsAsync(examSessionId, studentId, cancellationToken);
        attempt = new Attempt(examSessionId, studentId, paper.Value.Id, newSessionToken, now, ipAddress);
        db.Attempts.Add(attempt);
        await db.SaveChangesAsync(cancellationToken);

        auditLog.Record("ExamAttemptStarted", nameof(Attempt), attempt.Id.ToString(), $"Session {examSessionId}");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result<StartAttemptOutcomeDto>.Success(new StartAttemptOutcomeDto(
            attempt.Id,
            attempt.ExamSessionId,
            newSessionToken,
            session.StartsAt,
            scheduledEnd,
            attempt.Status));
    }

    private async Task EndOtherAttemptsAsync(int examSessionId, string studentId, CancellationToken cancellationToken)
    {
        var others = await db.Attempts
            .Where(a => a.StudentId == studentId && a.ExamSessionId != examSessionId && a.Status == AttemptStatus.InProgress)
            .ToListAsync(cancellationToken);
        foreach (var other in others)
        {
            other.EndForNewSession();
        }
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

        if (attempt is null || attempt.StudentId != studentId)
        {
            return Result<AttemptAccessDto>.Failure("This exam attempt is not available. Open your exam from My exams.");
        }

        var session = await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.Id == attempt.ExamSessionId)
            .Select(s => new { s.StartsAt, s.DurationMinutes, Title = s.Course!.Code + " " + s.Title })
            .SingleAsync(cancellationToken);

        var extraTimePercent = await ExtraTimePercentAsync(studentId, cancellationToken);
        var endsAt = session.StartsAt.AddMinutes(session.DurationMinutes * (100 + extraTimePercent) / 100.0)
            .AddMinutes(attempt.ExtraMinutes);

        var isActiveSession = attempt.Status == AttemptStatus.InProgress
            && string.Equals(attempt.SessionToken, sessionToken, StringComparison.Ordinal);

        var paper = isActiveSession ? await papers.GetSavedPaperAsync(attempt.PaperId, studentId, cancellationToken) : null;
        var answers = isActiveSession ? attempt.Answers
            .Select(answer => new SavedAnswerDto(answer.QuestionId, answer.OptionIds, answer.AnswerText, answer.LastSavedAt))
            .ToList() : [];

        return Result<AttemptAccessDto>.Success(new AttemptAccessDto(
            attempt.Id,
            attempt.ExamSessionId,
            session.Title,
            attempt.StudentId,
            attempt.Status,
            session.StartsAt,
            endsAt,
            attempt.ExtraMinutes,
            isActiveSession,
            attempt.SubmissionReference,
            attempt.SubmittedAt,
            paper,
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

        return await WithStudentLockAsync(studentId, () => SaveAnswerAsync(request, studentId, cancellationToken), cancellationToken);
    }

    private async Task<Result<SaveAnswerOutcomeDto>> SaveAnswerAsync(
        SaveAnswerRequest request, string studentId, CancellationToken cancellationToken)
    {
        var attempt = await db.Attempts
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == request.AttemptId, cancellationToken);

        if (attempt is null || attempt.StudentId != studentId)
        {
            return Result<SaveAnswerOutcomeDto>.Failure("This exam attempt is not available. Open your exam from My exams.");
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            return Result<SaveAnswerOutcomeDto>.Failure("This exam is no longer open, so answers cannot change. Reload the page.");
        }

        if (!string.Equals(attempt.SessionToken, request.SessionToken, StringComparison.Ordinal))
        {
            return Result<SaveAnswerOutcomeDto>.Failure("This session was ended because the exam was opened on another device.");
        }

        var deadline = await GetDeadlineAsync(attempt, cancellationToken);
        if (clock.GetUtcNow() >= deadline)
        {
            return Result<SaveAnswerOutcomeDto>.Failure("Your exam time has expired. The server is submitting your attempt automatically.");
        }

        var paper = await papers.GetSavedPaperAsync(attempt.PaperId, studentId, cancellationToken);
        var question = paper?.Sections.SelectMany(s => s.Questions).SingleOrDefault(q => q.Id == request.QuestionId);
        if (question is null)
        {
            return Result<SaveAnswerOutcomeDto>.Failure("This question is not part of your exam paper. Reload the page.");
        }

        if (FindAnswerProblem(question, request.OptionIds, request.AnswerText) is { } problem)
        {
            return Result<SaveAnswerOutcomeDto>.Failure(problem);
        }

        var now = clock.GetUtcNow();
        if (now >= deadline)
        {
            return Result<SaveAnswerOutcomeDto>.Failure("Your exam time has expired. The server is submitting your attempt automatically.");
        }

        var answer = attempt.RecordAnswer(request.QuestionId, request.OptionIds, request.AnswerText, now);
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

        return await WithStudentLockAsync(studentId, () => SubmitAttemptAsync(request, studentId, cancellationToken), cancellationToken);
    }

    private async Task<Result<SubmitAttemptOutcomeDto>> SubmitAttemptAsync(
        SubmitAttemptRequest request, string studentId, CancellationToken cancellationToken)
    {
        var attempt = await db.Attempts
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == request.AttemptId, cancellationToken);

        if (attempt is null || attempt.StudentId != studentId)
        {
            return Result<SubmitAttemptOutcomeDto>.Failure("This exam attempt is not available. Open your exam from My exams.");
        }

        if (attempt.Status == AttemptStatus.Submitted)
        {
            return Result<SubmitAttemptOutcomeDto>.Success(
                new SubmitAttemptOutcomeDto(attempt.Id, attempt.ExamSessionId, attempt.SubmissionReference!, attempt.SubmittedAt!.Value));
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            return Result<SubmitAttemptOutcomeDto>.Failure("This exam is no longer open. Reload the page to see where it stands.");
        }

        if (!string.Equals(attempt.SessionToken, request.SessionToken, StringComparison.Ordinal))
        {
            return Result<SubmitAttemptOutcomeDto>.Failure("This session was ended because the exam was opened on another device.");
        }

        var deadline = await GetDeadlineAsync(attempt, cancellationToken);
        var now = clock.GetUtcNow();
        if (now >= deadline)
        {
            return Result<SubmitAttemptOutcomeDto>.Failure("Your exam time has expired. The server is submitting your attempt automatically.");
        }

        return await CompleteAsync(attempt, now, "ExamAttemptSubmitted", "Submitted by the student.", cancellationToken);
    }

    // Called by an invigilator's force submit. The caller has already checked the invigilator is assigned to the session.
    internal async Task<Result<SubmitAttemptOutcomeDto>> ForceSubmitAsync(
        int attemptId, int examSessionId, string details, CancellationToken cancellationToken)
    {
        var studentId = await FindStudentAsync(attemptId, examSessionId, cancellationToken);
        if (studentId is null)
        {
            return Result<SubmitAttemptOutcomeDto>.Failure("This student has no attempt in this session. Reload the monitor.");
        }

        return await WithStudentLockAsync(studentId, () => ForceSubmitLockedAsync(attemptId, examSessionId, details, cancellationToken), cancellationToken);
    }

    private async Task<Result<SubmitAttemptOutcomeDto>> ForceSubmitLockedAsync(
        int attemptId, int examSessionId, string details, CancellationToken cancellationToken)
    {
        var attempt = await db.Attempts
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == attemptId && a.ExamSessionId == examSessionId, cancellationToken);

        if (attempt is null)
        {
            return Result<SubmitAttemptOutcomeDto>.Failure("This student has no attempt in this session. Reload the monitor.");
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            return Result<SubmitAttemptOutcomeDto>.Failure("This student is no longer sitting the exam. Reload the monitor.");
        }

        return await CompleteAsync(attempt, clock.GetUtcNow(), "ExamAttemptForceSubmitted", details, cancellationToken);
    }

    // For the invigilator monitor. The caller has already checked the invigilator is assigned to the session.
    internal async Task<IReadOnlyList<SessionAttemptDto>> ListForSessionAsync(int examSessionId, CancellationToken cancellationToken)
    {
        var session = await db.ExamSessions.AsNoTracking().SingleOrDefaultAsync(s => s.Id == examSessionId, cancellationToken);
        if (session is null)
        {
            return [];
        }

        var attempts = await db.Attempts.AsNoTracking().Where(a => a.ExamSessionId == examSessionId).ToListAsync(cancellationToken);
        var studentIds = attempts.Select(a => a.StudentId).Distinct().ToList();
        var extraTime = await db.Accommodations.AsNoTracking()
            .Where(a => studentIds.Contains(a.StudentId))
            .ToDictionaryAsync(a => a.StudentId, a => a.ExtraTimePercent, cancellationToken);
        return attempts.Select(a => new SessionAttemptDto(a.Id, a.StudentId, a.Status, a.StartedAt, a.SubmittedAt, a.ExtraMinutes,
            session.EndsAtFor(extraTime.GetValueOrDefault(a.StudentId)).AddMinutes(a.ExtraMinutes))).ToList();
    }

    // Called by an invigilator. The caller has already checked the invigilator is assigned to the session.
    public const int MaxTotalExtraMinutes = 240;

    internal async Task<Result<DateTimeOffset>> ExtendTimeAsync(
        int attemptId, int examSessionId, int minutes, string reason, CancellationToken cancellationToken)
    {
        var studentId = await FindStudentAsync(attemptId, examSessionId, cancellationToken);
        if (studentId is null)
        {
            return Result<DateTimeOffset>.Failure("This student has no attempt in this session. Reload the monitor.");
        }

        return await WithStudentLockAsync(studentId, () => ExtendTimeLockedAsync(attemptId, examSessionId, minutes, reason, cancellationToken), cancellationToken);
    }

    private async Task<Result<DateTimeOffset>> ExtendTimeLockedAsync(
        int attemptId, int examSessionId, int minutes, string reason, CancellationToken cancellationToken)
    {
        var attempt = await db.Attempts.SingleOrDefaultAsync(a => a.Id == attemptId && a.ExamSessionId == examSessionId, cancellationToken);
        if (attempt is null)
        {
            return Result<DateTimeOffset>.Failure("This student has no attempt in this session. Reload the monitor.");
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            return Result<DateTimeOffset>.Failure("This student is no longer sitting the exam. Reload the monitor.");
        }

        // Extra time is given in steps during an exam. A cap on the total stops a slip or a misused account keeping
        // a student in the exam for hours. Planned extra time for a disability is set by the exam office, not here.
        if (attempt.ExtraMinutes + minutes > MaxTotalExtraMinutes)
        {
            return Result<DateTimeOffset>.Failure(
                $"This student already has {attempt.ExtraMinutes} extra minutes. The total cannot pass {MaxTotalExtraMinutes}. Ask the exam office if more is needed.");
        }

        attempt.ExtendDuration(minutes);
        auditLog.Record("ExamTimeExtended", nameof(Attempt), attempt.Id.ToString(),
            $"Added {minutes} minutes, {attempt.ExtraMinutes} in total. Reason: {reason.Trim()}");
        await db.SaveChangesAsync(cancellationToken);
        return Result<DateTimeOffset>.Success(await GetDeadlineAsync(attempt, cancellationToken));
    }

    public async Task<ExpiredSubmissionOutcome> SubmitExpiredAttemptsAsync(CancellationToken cancellationToken)
    {
        var activeAttempts = await (
            from attempt in db.Attempts
            join session in db.ExamSessions on attempt.ExamSessionId equals session.Id
            // An attempt ended because the student opened another exam still holds saved answers, so it is submitted too.
            where attempt.Status == AttemptStatus.InProgress || attempt.Status == AttemptStatus.EndedByNewSession
            select new { attempt.Id, attempt.StudentId, attempt.ExtraMinutes, session.StartsAt, session.DurationMinutes })
            .ToListAsync(cancellationToken);

        if (activeAttempts.Count == 0)
        {
            return new ExpiredSubmissionOutcome([], 0);
        }

        var studentIds = activeAttempts.Select(entry => entry.StudentId).Distinct().ToList();
        var extraTimeByStudent = await db.Accommodations
            .Where(accommodation => studentIds.Contains(accommodation.StudentId))
            .ToDictionaryAsync(accommodation => accommodation.StudentId, accommodation => accommodation.ExtraTimePercent, cancellationToken);

        var now = clock.GetUtcNow();
        var submitted = new List<SubmitAttemptOutcomeDto>();
        var failed = 0;
        foreach (var entry in activeAttempts)
        {
            var extraTimePercent = extraTimeByStudent.GetValueOrDefault(entry.StudentId);
            var deadline = entry.StartsAt.AddMinutes(entry.DurationMinutes * (100 + extraTimePercent) / 100.0 + entry.ExtraMinutes);
            if (now < deadline)
            {
                continue;
            }

            var completed = await WithStudentLockAsync(entry.StudentId,
                () => SubmitIfExpiredAsync(entry.Id, cancellationToken), cancellationToken);
            if (completed is null) { continue; }
            if (completed.Succeeded)
            {
                submitted.Add(completed.Value);
            }
            else
            {
                failed++;
            }
        }

        return new ExpiredSubmissionOutcome(submitted, failed);
    }

    private async Task<Result<SubmitAttemptOutcomeDto>?> SubmitIfExpiredAsync(int attemptId, CancellationToken cancellationToken)
    {
        var attempt = await db.Attempts.Include(a => a.Answers)
            .SingleAsync(a => a.Id == attemptId, cancellationToken);
        if (attempt.Status == AttemptStatus.Submitted) { return null; }

        var deadline = await GetDeadlineAsync(attempt, cancellationToken);
        return clock.GetUtcNow() < deadline ? null : await CompleteAsync(
            attempt, deadline, "ExamAttemptAutoSubmitted", $"Time ran out at {deadline:u}.", cancellationToken);
    }

    private Task<string?> FindStudentAsync(int attemptId, int examSessionId, CancellationToken cancellationToken) =>
        db.Attempts.Where(a => a.Id == attemptId && a.ExamSessionId == examSessionId)
            .Select(a => a.StudentId).SingleOrDefaultAsync(cancellationToken);

    private static async Task<T> WithStudentLockAsync<T>(string studentId, Func<Task<T>> action, CancellationToken cancellationToken)
    {
        var gate = StudentLocks[(uint)StringComparer.Ordinal.GetHashCode(studentId) % StudentLocks.Length];
        await gate.WaitAsync(cancellationToken);
        try { return await action(); }
        finally { gate.Release(); }
    }

    public static string GenerateSubmissionReference(int attemptId)
    {
        var randomSuffix = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToUpperInvariant();
        return $"AUCA-{attemptId:D4}-{randomSuffix}";
    }

    // Every way an attempt ends goes through here, so the answers always reach grading. The attempt and its
    // grading submission are saved together: if grading refuses, nothing is saved and the attempt stays open.
    private async Task<Result<SubmitAttemptOutcomeDto>> CompleteAsync(
        Attempt attempt, DateTimeOffset submittedAt, string auditAction, string details, CancellationToken cancellationToken)
    {
        var receipt = GenerateSubmissionReference(attempt.Id);
        var answers = attempt.Answers
            .Select(answer => new PaperAnswerDto(answer.QuestionId, answer.OptionIds, answer.AnswerText))
            .ToList();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var graded = await grading.SubmitAttemptAsync(attempt.PaperId, answers, cancellationToken);
        if (!graded.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Result<SubmitAttemptOutcomeDto>.Failure(graded.Error!);
        }

        attempt.Submit(receipt, submittedAt);
        auditLog.Record(auditAction, nameof(Attempt), attempt.Id.ToString(), $"{details} Reference {receipt}");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<SubmitAttemptOutcomeDto>.Success(
            new SubmitAttemptOutcomeDto(attempt.Id, attempt.ExamSessionId, receipt, attempt.SubmittedAt!.Value));
    }

    private static string? FindAnswerProblem(PaperQuestionDto question, IReadOnlyList<Guid> optionIds, string? answerText)
    {
        if (answerText?.Length > Question.MaxTextLength)
        {
            return "Your answer is too long. Keep it to 10000 characters or fewer.";
        }

        var usesOptions = question.Type is QuestionType.MultipleChoice or QuestionType.MultipleResponse;
        if (!usesOptions && optionIds.Count > 0)
        {
            return "This question takes a written answer, not a choice. Reload the page.";
        }

        if (optionIds.Distinct().Count() != optionIds.Count || optionIds.Any(id => question.Options.All(o => o.Id != id)))
        {
            return "Choose only options shown for this question. Reload the page.";
        }

        if (question.Type == QuestionType.MultipleChoice && optionIds.Count > 1)
        {
            return "Choose one option for this question.";
        }

        if (question.Type == QuestionType.TrueFalse && answerText is not (null or "" or "true" or "false"))
        {
            return "Choose True or False for this question.";
        }

        return null;
    }

    private Task<int> ExtraTimePercentAsync(string studentId, CancellationToken cancellationToken) =>
        db.Accommodations
            .Where(accommodation => accommodation.StudentId == studentId)
            .Select(accommodation => accommodation.ExtraTimePercent)
            .SingleOrDefaultAsync(cancellationToken);

    private async Task<DateTimeOffset> GetDeadlineAsync(Attempt attempt, CancellationToken cancellationToken)
    {
        var session = await db.ExamSessions
            .AsNoTracking()
            .SingleAsync(session => session.Id == attempt.ExamSessionId, cancellationToken);

        return session.EndsAtFor(await ExtraTimePercentAsync(attempt.StudentId, cancellationToken)).AddMinutes(attempt.ExtraMinutes);
    }

    private static string GenerateSessionToken() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
}
