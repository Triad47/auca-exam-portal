using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Notifications;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Results;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Results;

public sealed record RecordResultRequest(int ExamSessionId, string StudentId, decimal Score, decimal MaxScore, string Reason);

// Why a student has no mark yet, so the exam office can see what is holding each one up.
public enum MissingMarkReason
{
    Absent = 1,
    NotOpened,
    Writing,
    WaitingForGrading,
    EssaysToGrade,
    NotRecorded,
}

public sealed record SessionResultRowDto(
    string StudentId, string StudentName, string? StudentNumber, decimal? Score, decimal? MaxScore, decimal? Percentage, string? Grade, int Revisions, int OpenAppeals,
    MissingMarkReason? Missing = null);

public sealed record SessionResultsDto(
    int SessionId, string CourseCode, string SessionTitle, DateTimeOffset StartsAt, DateTimeOffset? PublishedAt, IReadOnlyList<SessionResultRowDto> Rows,
    bool IsOver = true)
{
    public int MissingCount => Rows.Count(r => r.Score is null);

    public int MarkedCount => Rows.Count(r => r.Score is not null);
}

public sealed record MyResultDto(
    int SessionId, string CourseCode, string CourseTitle, string SessionTitle, decimal Score, decimal MaxScore, decimal Percentage, string Grade, DateTimeOffset PublishedAt, AppealStatus? AppealStatus);

public sealed record LecturerResultSummaryDto(
    int SessionId, string CourseCode, string SessionTitle, DateTimeOffset StartsAt, int Students, int MarksIn, decimal? AveragePercentage,
    DateTimeOffset? PublishedAt, IReadOnlyList<(string Grade, int Count)> Grades);

public sealed record ChainStatusDto(int EntryCount, long? FirstBrokenEntryId, bool CheckpointMatches, bool ExternalCheckpointMatches, DateTimeOffset CheckedAt)
{
    public bool IsIntact => FirstBrokenEntryId is null && CheckpointMatches && ExternalCheckpointMatches;
}

// The public entry point for marks. Grading calls RecordAsync; nothing else writes result entries.
public sealed class ResultService(
    IAppDbContext db,
    ICurrentUser currentUser,
    IUserDirectory userDirectory,
    AuditLog auditLog,
    Notifier notifier,
    Scheduling.ScheduleService scheduling,
    TimeProvider clock,
    IResultCheckpointStore checkpointStore)
{
    // The chain needs entries appended one at a time. The app runs as a single server (see docs/decisions),
    // so an in process lock is enough. The unique index on PreviousHash still stops a fork if that ever changes.
    private static readonly SemaphoreSlim AppendLock = new(1, 1);
    private static readonly SemaphoreSlim PublicationLock = new(1, 1);
    private const string CheckpointError = "The results record does not match its saved checkpoint. Ask the system administrator to check the results record.";

    public Task<Result<long>> RecordAsync(RecordResultRequest request, CancellationToken cancellationToken) =>
        RecordAsync(request, null, cancellationToken);

    internal async Task<Result<long>> RecordAsync(
        RecordResultRequest request, Func<CancellationToken, Task>? stageChanges, CancellationToken cancellationToken)
    {
        var recordedById = currentUser.UserId
            ?? throw new InvalidOperationException("Results can only be recorded by a signed in user.");

        if (request.MaxScore <= 0 || request.Score < 0 || request.Score > request.MaxScore)
        {
            return Result<long>.Failure($"The score must be between 0 and {request.MaxScore}.");
        }

        var isEnrolled = await db.ExamSessions
            .AnyAsync(s => s.Id == request.ExamSessionId && s.Course!.Enrollments.Any(e => e.StudentId == request.StudentId), cancellationToken);
        if (!isEnrolled)
        {
            return Result<long>.Failure("This student is not enrolled in the course for this exam.");
        }

        await AppendLock.WaitAsync(cancellationToken);
        try
        {
            var checkpoint = await LoadCheckpointAsync(cancellationToken);
            var previousHash = await db.ResultEntries
                .OrderByDescending(r => r.Id)
                .Select(r => r.Hash)
                .FirstOrDefaultAsync(cancellationToken) ?? ResultChain.GenesisHash;
            if (checkpoint is null || !checkpoint.ExternalCheckpointEnabled ||
                checkpoint.LastHash != previousHash || ReadExternalCheckpoint() != Capture(checkpoint))
            {
                return Result<long>.Failure(CheckpointError);
            }

            var expected = Capture(checkpoint);
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            if (stageChanges is not null) { await stageChanges(cancellationToken); }
            var entry = new ResultEntry(
                previousHash, request.ExamSessionId, request.StudentId, request.Score, request.MaxScore, clock.GetUtcNow(), recordedById, request.Reason);
            checkpoint.Append(entry);
            db.ResultEntries.Add(entry);
            await db.SaveChangesAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            // An interrupted commit must leave a mismatch instead of accepting a restored or incomplete database.
            checkpointStore.Append(expected, Capture(checkpoint));
            await transaction.CommitAsync(CancellationToken.None);
            return Result<long>.Success(entry.Id);
        }
        finally
        {
            AppendLock.Release();
        }
    }

    public async Task<bool> InitializeCheckpointAsync(CancellationToken cancellationToken)
    {
        await AppendLock.WaitAsync(cancellationToken);
        try
        {
            var checkpoint = await LoadCheckpointAsync(cancellationToken);
            if (checkpoint is null) { return false; }

            var expected = Capture(checkpoint);
            var external = ReadExternalCheckpoint();
            if (checkpoint.ExternalCheckpointEnabled) { return external == expected; }
            if (external is not null && external != expected) { return false; }

            var chain = await VerifyCoreAsync(cancellationToken);
            if (!chain.CheckpointMatches || chain.FirstBrokenEntryId is not null) { return false; }

            if (external is null) { checkpointStore.Initialize(expected); }
            checkpoint.EnableExternalCheckpoint();
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        finally { AppendLock.Release(); }
    }

    private static ResultCheckpoint Capture(ResultChainCheckpoint checkpoint) => new(checkpoint.EntryCount, checkpoint.LastHash);

    private ResultCheckpoint? ReadExternalCheckpoint()
    {
        try { return checkpointStore.Read(); }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private async Task<ResultChainCheckpoint?> LoadCheckpointAsync(CancellationToken cancellationToken)
    {
        var checkpoint = db.ResultChainCheckpoints.Local.SingleOrDefault();
        if (checkpoint is null)
        {
            return await db.ResultChainCheckpoints.SingleOrDefaultAsync(c => c.Id == ResultChainCheckpoint.SingletonId, cancellationToken);
        }

        var tracked = db.ResultChainCheckpoints.Entry(checkpoint);
        await tracked.ReloadAsync(cancellationToken);
        return tracked.State == EntityState.Detached ? null : checkpoint;
    }

    public async Task<SessionResultsDto?> GetSessionResultsAsync(int sessionId, CancellationToken cancellationToken)
    {
        var session = await db.ExamSessions
            .AsNoTracking()
            .Where(s => s.Id == sessionId)
            .Select(s => new
            {
                s.Id,
                CourseCode = s.Course!.Code,
                s.Title,
                s.StartsAt,
                StudentIds = s.Course.Enrollments.Select(e => e.StudentId).ToList(),
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (session is null)
        {
            return null;
        }

        var publishedAt = await db.ResultPublications
            .Where(p => p.ExamSessionId == sessionId)
            .Select(p => (DateTimeOffset?)p.PublishedAt)
            .SingleOrDefaultAsync(cancellationToken);
        var entries = await db.ResultEntries.AsNoTracking().Where(r => r.ExamSessionId == sessionId).ToListAsync(cancellationToken);
        var openAppeals = await db.Appeals
            .Where(a => a.ExamSessionId == sessionId && a.Status == AppealStatus.Open)
            .GroupBy(a => a.StudentId)
            .Select(g => new { StudentId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.StudentId, g => g.Count, cancellationToken);
        var students = await userDirectory.GetByIdsAsync(session.StudentIds, cancellationToken);
        var absent = await db.AttendanceRecords.AsNoTracking()
            .Where(a => a.ExamSessionId == sessionId && a.Status == AttendanceStatus.Absent)
            .Select(a => a.StudentId).ToListAsync(cancellationToken);
        var attempts = await db.Attempts.AsNoTracking().Where(a => a.ExamSessionId == sessionId)
            .Select(a => new { a.StudentId, a.Status }).ToDictionaryAsync(a => a.StudentId, a => a.Status, cancellationToken);
        var submissions = await db.GradingSubmissions.AsNoTracking().Where(g => g.ExamSessionId == sessionId)
            .Select(g => new { g.StudentId, Pending = g.Grades.Count(q => q.Score == null) })
            .ToDictionaryAsync(g => g.StudentId, g => g.Pending, cancellationToken);

        MissingMarkReason Why(string studentId) =>
            submissions.TryGetValue(studentId, out var pending) ? (pending > 0 ? MissingMarkReason.EssaysToGrade : MissingMarkReason.NotRecorded)
            : attempts.TryGetValue(studentId, out var status) ? (status == AttemptStatus.InProgress ? MissingMarkReason.Writing : MissingMarkReason.WaitingForGrading)
            : absent.Contains(studentId) ? MissingMarkReason.Absent
            : MissingMarkReason.NotOpened;

        var rows = session.StudentIds
            .Select(id =>
            {
                var history = entries.Where(e => e.StudentId == id).OrderBy(e => e.Id).ToList();
                var current = history.LastOrDefault();
                return new SessionResultRowDto(
                    id,
                    students[id].FullName,
                    students[id].StudentNumber,
                    current?.Score,
                    current?.MaxScore,
                    current?.Percentage,
                    current is null ? null : GradeScale.GradeFor(current.Percentage),
                    Math.Max(0, history.Count - 1),
                    openAppeals.GetValueOrDefault(id),
                    current is null ? Why(id) : null);
            })
            .OrderBy(r => r.StudentNumber)
            .ToList();

        return new SessionResultsDto(session.Id, session.CourseCode, session.Title, session.StartsAt, publishedAt, rows,
            await scheduling.IsOverAsync(session.Id, cancellationToken));
    }

    // Lecturers read the marks for their own courses. Publishing stays with the exam office.
    public async Task<IReadOnlyList<LecturerResultSummaryDto>> ListForCurrentLecturerAsync(CancellationToken cancellationToken)
    {
        var lecturerId = currentUser.UserId;
        var everyCourse = currentUser.IsInRole(Roles.Administrator);
        var now = clock.GetUtcNow();
        var sessions = await db.ExamSessions.AsNoTracking()
            .Where(s => s.StartsAt <= now && (everyCourse || s.Course!.Lecturers.Any(l => l.LecturerId == lecturerId)))
            .OrderByDescending(s => s.StartsAt)
            .Select(s => new { s.Id, CourseCode = s.Course!.Code, s.Title, s.StartsAt, Students = s.Course.Enrollments.Count })
            .ToListAsync(cancellationToken);
        var sessionIds = sessions.Select(s => s.Id).ToList();
        var entries = await db.ResultEntries.AsNoTracking().Where(r => sessionIds.Contains(r.ExamSessionId)).ToListAsync(cancellationToken);
        var published = await db.ResultPublications.AsNoTracking().Where(p => sessionIds.Contains(p.ExamSessionId))
            .ToDictionaryAsync(p => p.ExamSessionId, p => p.PublishedAt, cancellationToken);

        return sessions.Select(s =>
        {
            var current = entries.Where(e => e.ExamSessionId == s.Id).GroupBy(e => e.StudentId).Select(g => g.MaxBy(e => e.Id)!).ToList();
            var grades = current.GroupBy(e => GradeScale.GradeFor(e.Percentage)).ToDictionary(g => g.Key, g => g.Count());
            return new LecturerResultSummaryDto(s.Id, s.CourseCode, s.Title, s.StartsAt, s.Students, current.Count,
                current.Count == 0 ? null : decimal.Round(current.Average(e => e.Percentage), 1),
                published.TryGetValue(s.Id, out var at) ? at : null,
                GradeScale.Grades.Select(g => (g, grades.GetValueOrDefault(g))).ToList());
        }).ToList();
    }

    public async Task<SessionResultsDto?> GetSessionResultsForCurrentLecturerAsync(int sessionId, CancellationToken cancellationToken)
    {
        var lecturerId = currentUser.UserId;
        var everyCourse = currentUser.IsInRole(Roles.Administrator);
        var teaches = await db.ExamSessions.AnyAsync(s => s.Id == sessionId && (everyCourse || s.Course!.Lecturers.Any(l => l.LecturerId == lecturerId)), cancellationToken);
        return teaches ? await GetSessionResultsAsync(sessionId, cancellationToken) : null;
    }

    public async Task<Result> PublishAsync(int sessionId, CancellationToken cancellationToken)
    {
        await PublicationLock.WaitAsync(cancellationToken);
        try { return await PublishCoreAsync(sessionId, cancellationToken); }
        finally { PublicationLock.Release(); }
    }

    private async Task<Result> PublishCoreAsync(int sessionId, CancellationToken cancellationToken)
    {
        var publisherId = currentUser.UserId
            ?? throw new InvalidOperationException("Results can only be published by a signed in user.");

        var results = await GetSessionResultsAsync(sessionId, cancellationToken);
        if (results is null)
        {
            return Result.Failure("This exam session no longer exists.");
        }

        if (results.PublishedAt is not null)
        {
            return Result.Failure("These results are already published.");
        }

        // Publishing while classmates are still writing would let marks, and so answers, spread before they finish.
        if (!await scheduling.IsOverAsync(sessionId, cancellationToken))
        {
            return Result.Failure("This exam is still running, or a student on extra time is still writing. Publish once everyone has finished.");
        }

        // Students without a mark (absent, or still being graded) do not hold up the rest of the class.
        // They see nothing until their mark is recorded, which then shows to them straight away.
        if (results.MarkedCount == 0)
        {
            return Result.Failure("No student has a mark for this exam yet. Publish once the lecturer has recorded marks.");
        }

        if (!(await VerifyChainAsync(cancellationToken)).IsIntact)
        {
            return Result.Failure(CheckpointError);
        }

        db.ResultPublications.Add(new ResultPublication(sessionId, publisherId, clock.GetUtcNow()));
        auditLog.Record("ResultsPublished", "ExamSession", sessionId.ToString(),
            $"{results.CourseCode} {results.SessionTitle}: {results.MarkedCount} published, {results.MissingCount} without a mark");

        // The administrator can turn these emails off in Settings, for example while results are checked by hand.
        var sendEmails = await db.PortalSettings.Select(s => (bool?)s.EmailOnResultsPublished).SingleOrDefaultAsync(cancellationToken) ?? true;
        var students = sendEmails
            ? await userDirectory.GetByIdsAsync(results.Rows.Where(r => r.Score is not null).Select(r => r.StudentId).ToList(), cancellationToken)
            : new Dictionary<string, UserSummaryDto>();
        foreach (var student in students.Values)
        {
            notifier.Queue(
                student.Email,
                $"Results published: {results.CourseCode} {results.SessionTitle}",
                $"Dear {student.FullName},\n\nYour result for {results.CourseCode} {results.SessionTitle} is now available. " +
                "Sign in to the AUCA Exam Portal and open My results to see it.\n\nAUCA Exam Office");
        }

        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<IReadOnlyList<MyResultDto>> ListPublishedForCurrentStudentAsync(CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId;
        var published = await (
            from publication in db.ResultPublications
            join session in db.ExamSessions on publication.ExamSessionId equals session.Id
            where session.Course!.Enrollments.Any(e => e.StudentId == studentId)
            select new
            {
                session.Id,
                CourseCode = session.Course!.Code,
                CourseTitle = session.Course.Title,
                session.Title,
                publication.PublishedAt,
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var sessionIds = published.Select(p => p.Id).ToList();
        var entries = await db.ResultEntries
            .AsNoTracking()
            .Where(r => r.StudentId == studentId && sessionIds.Contains(r.ExamSessionId))
            .ToListAsync(cancellationToken);
        var appeals = await db.Appeals
            .AsNoTracking()
            .Where(a => a.StudentId == studentId && sessionIds.Contains(a.ExamSessionId))
            .ToListAsync(cancellationToken);

        return published
            .Select(p =>
            {
                var current = entries.Where(e => e.ExamSessionId == p.Id).MaxBy(e => e.Id);
                var appeal = appeals.Where(a => a.ExamSessionId == p.Id).MaxBy(a => a.Id);
                return current is null
                    ? null
                    : new MyResultDto(
                        p.Id, p.CourseCode, p.CourseTitle, p.Title, current.Score, current.MaxScore, current.Percentage,
                        GradeScale.GradeFor(current.Percentage), p.PublishedAt, appeal?.Status);
            })
            .OfType<MyResultDto>()
            .OrderByDescending(r => r.PublishedAt)
            .ToList();
    }

    public async Task<ChainStatusDto> VerifyChainAsync(CancellationToken cancellationToken)
    {
        await AppendLock.WaitAsync(cancellationToken);
        try { return await VerifyCoreAsync(cancellationToken); }
        finally { AppendLock.Release(); }
    }

    private async Task<ChainStatusDto> VerifyCoreAsync(CancellationToken cancellationToken)
    {
        var snapshot = await (
                from checkpoint in db.ResultChainCheckpoints.AsNoTracking()
                where checkpoint.Id == ResultChainCheckpoint.SingletonId
                join entry in db.ResultEntries.AsNoTracking() on checkpoint.Id equals ResultChainCheckpoint.SingletonId into entries
                from entry in entries.DefaultIfEmpty()
                orderby entry.Id
                select new { checkpoint.EntryCount, checkpoint.LastHash, checkpoint.ExternalCheckpointEnabled, Entry = entry })
                .ToListAsync(cancellationToken);
        var now = clock.GetUtcNow();
        if (snapshot.Count == 0)
        {
            return new ChainStatusDto(await db.ResultEntries.CountAsync(cancellationToken), null, false, false, now);
        }

        var recorded = snapshot.Select(row => row.Entry).OfType<ResultEntry>().ToList();
        var tail = recorded.LastOrDefault()?.Hash ?? ResultChain.GenesisHash;
        var expected = new ResultCheckpoint(recorded.Count, tail);
        var saved = snapshot[0];
        var matches = saved.EntryCount == recorded.Count && saved.LastHash == tail;
        var externalMatches = saved.ExternalCheckpointEnabled && ReadExternalCheckpoint() == expected;
        return new ChainStatusDto(recorded.Count, ResultChain.FindFirstBrokenEntry(recorded), matches, externalMatches, now);
    }
}
