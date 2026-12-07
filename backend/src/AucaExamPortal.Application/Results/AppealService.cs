using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Notifications;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Results;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Results;

public sealed record AppealListItemDto(
    int Id, string StudentName, string? StudentNumber, string CourseCode, string SessionTitle, DateTimeOffset SubmittedAt, AppealStatus Status);

public sealed record AppealDetailsDto(
    int Id,
    int ExamSessionId,
    string StudentId,
    string StudentName,
    string? StudentNumber,
    string CourseCode,
    string SessionTitle,
    string Reason,
    DateTimeOffset SubmittedAt,
    AppealStatus Status,
    string? Response,
    decimal CurrentScore,
    decimal MaxScore);

public sealed record MyAppealDto(int Id, string CourseCode, string SessionTitle, DateTimeOffset SubmittedAt, AppealStatus Status, string? Response);

public sealed record LecturerAppealDto(
    int Id, string StudentName, string? StudentNumber, string CourseCode, string SessionTitle, string Reason, DateTimeOffset SubmittedAt,
    AppealStatus Status, string? Response, DateTimeOffset? DecidedAt);

public sealed record DecideAppealRequest(int AppealId, bool Upheld, string Response, decimal? NewScore);

public sealed class AppealService(
    IAppDbContext db,
    ICurrentUser currentUser,
    IUserDirectory userDirectory,
    ResultService resultService,
    AuditLog auditLog,
    Notifier notifier,
    TimeProvider clock)
{
    public const int MaxAppealsPerExam = 2;
    private static readonly SemaphoreSlim AppealWrites = new(1, 1);

    public async Task<Result> SubmitAsync(int examSessionId, string reason, CancellationToken cancellationToken)
    {
        await AppealWrites.WaitAsync(cancellationToken);
        try { return await SubmitCoreAsync(examSessionId, reason, cancellationToken); }
        finally { AppealWrites.Release(); }
    }

    private async Task<Result> SubmitCoreAsync(int examSessionId, string reason, CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId
            ?? throw new InvalidOperationException("Only a signed in student can appeal.");

        var resultIsPublished = await db.ResultPublications.AnyAsync(p => p.ExamSessionId == examSessionId, cancellationToken)
            && await db.ResultEntries.AnyAsync(r => r.ExamSessionId == examSessionId && r.StudentId == studentId, cancellationToken);
        if (!resultIsPublished)
        {
            return Result.Failure("You can only appeal a result that has been published to you.");
        }

        var windowDays = await db.PortalSettings.Select(s => (int?)s.AppealWindowDays).SingleOrDefaultAsync(cancellationToken) ?? 0;
        if (windowDays > 0)
        {
            var publishedAt = await db.ResultPublications.Where(p => p.ExamSessionId == examSessionId)
                .Select(p => p.PublishedAt).SingleAsync(cancellationToken);
            if (clock.GetUtcNow() > publishedAt.AddDays(windowDays))
            {
                return Result.Failure($"Appeals for this exam closed on {KigaliTime.FormatDate(publishedAt.AddDays(windowDays))}, {windowDays} days after results were published. Contact the exam office if you have a serious reason.");
            }
        }

        if (await db.Appeals.AnyAsync(
                a => a.ExamSessionId == examSessionId && a.StudentId == studentId && a.Status == AppealStatus.Open, cancellationToken))
        {
            return Result.Failure("You already have an open appeal for this exam. Wait for the decision before appealing again.");
        }

        // A decided appeal can be followed by one more, for example with new evidence. After that the exam office
        // has answered twice, and more appeals would only add to the lecturers' workload.
        if (await db.Appeals.CountAsync(a => a.ExamSessionId == examSessionId && a.StudentId == studentId, cancellationToken) >= MaxAppealsPerExam)
        {
            return Result.Failure($"You have already appealed this exam {MaxAppealsPerExam} times. Contact the exam office in person if you still disagree with the result.");
        }

        db.Appeals.Add(new Appeal(examSessionId, studentId, reason, clock.GetUtcNow()));
        auditLog.Record("AppealSubmitted", "ExamSession", examSessionId.ToString());
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<IReadOnlyList<MyAppealDto>> ListForCurrentStudentAsync(CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId;
        return await (
            from appeal in db.Appeals
            join session in db.ExamSessions on appeal.ExamSessionId equals session.Id
            where appeal.StudentId == studentId
            orderby appeal.SubmittedAt descending
            select new MyAppealDto(appeal.Id, session.Course!.Code, session.Title, appeal.SubmittedAt, appeal.Status, appeal.Response))
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AppealListItemDto>> ListAsync(bool openOnly, CancellationToken cancellationToken)
    {
        var appeals = await (
            from appeal in db.Appeals
            join session in db.ExamSessions on appeal.ExamSessionId equals session.Id
            where !openOnly || appeal.Status == AppealStatus.Open
            orderby appeal.SubmittedAt
            select new { appeal.Id, appeal.StudentId, CourseCode = session.Course!.Code, session.Title, appeal.SubmittedAt, appeal.Status })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var students = await userDirectory.GetByIdsAsync(appeals.Select(a => a.StudentId).Distinct().ToList(), cancellationToken);
        return appeals
            .Select(a => new AppealListItemDto(
                a.Id, students[a.StudentId].FullName, students[a.StudentId].StudentNumber, a.CourseCode, a.Title, a.SubmittedAt, a.Status))
            .ToList();
    }

    // Lecturers see appeals on their own courses so they can advise the exam office, which decides them.
    public async Task<IReadOnlyList<LecturerAppealDto>> ListForCurrentLecturerAsync(CancellationToken cancellationToken)
    {
        var lecturerId = currentUser.UserId;
        var everyCourse = currentUser.IsInRole(Roles.Administrator);
        var appeals = await (
            from appeal in db.Appeals
            join session in db.ExamSessions on appeal.ExamSessionId equals session.Id
            where everyCourse || session.Course!.Lecturers.Any(l => l.LecturerId == lecturerId)
            orderby appeal.SubmittedAt descending
            select new
            {
                appeal.Id, appeal.StudentId, CourseCode = session.Course!.Code, session.Title, appeal.Reason, appeal.SubmittedAt,
                appeal.Status, appeal.Response, appeal.DecidedAt,
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var students = await userDirectory.GetByIdsAsync(appeals.Select(a => a.StudentId).Distinct().ToList(), cancellationToken);
        return appeals.Select(a => new LecturerAppealDto(a.Id, students[a.StudentId].FullName, students[a.StudentId].StudentNumber,
            a.CourseCode, a.Title, a.Reason, a.SubmittedAt, a.Status, a.Response, a.DecidedAt)).ToList();
    }

    public async Task<AppealDetailsDto?> GetAsync(int appealId, CancellationToken cancellationToken)
    {
        var appeal = await (
            from a in db.Appeals
            join session in db.ExamSessions on a.ExamSessionId equals session.Id
            where a.Id == appealId
            select new { a, CourseCode = session.Course!.Code, session.Title })
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        if (appeal is null)
        {
            return null;
        }

        var current = await db.ResultEntries
            .AsNoTracking()
            .Where(r => r.ExamSessionId == appeal.a.ExamSessionId && r.StudentId == appeal.a.StudentId)
            .OrderByDescending(r => r.Id)
            .FirstAsync(cancellationToken);
        var students = await userDirectory.GetByIdsAsync([appeal.a.StudentId], cancellationToken);
        var student = students[appeal.a.StudentId];

        return new AppealDetailsDto(
            appeal.a.Id, appeal.a.ExamSessionId, appeal.a.StudentId, student.FullName, student.StudentNumber, appeal.CourseCode, appeal.Title,
            appeal.a.Reason, appeal.a.SubmittedAt, appeal.a.Status, appeal.a.Response, current.Score, current.MaxScore);
    }

    public async Task<Result> DecideAsync(DecideAppealRequest request, CancellationToken cancellationToken)
    {
        await AppealWrites.WaitAsync(cancellationToken);
        try { return await DecideCoreAsync(request, cancellationToken); }
        finally { AppealWrites.Release(); }
    }

    private async Task<Result> DecideCoreAsync(DecideAppealRequest request, CancellationToken cancellationToken)
    {
        var deciderId = currentUser.UserId
            ?? throw new InvalidOperationException("Only a signed in staff member can decide an appeal.");

        var details = await GetAsync(request.AppealId, cancellationToken);
        if (details is null)
        {
            return Result.Failure("This appeal no longer exists.");
        }

        if (details.Status != AppealStatus.Open)
        {
            return Result.Failure("This appeal has already been decided.");
        }

        if (request.Upheld && request.NewScore is null)
        {
            return Result.Failure("Enter the corrected score. Upholding an appeal records a new mark.");
        }

        if (request.Upheld)
        {
            // The result transaction also saves the appeal decision and its notification.
            return await resultService.RecordAsync(
                new RecordResultRequest(
                    details.ExamSessionId,
                    details.StudentId,
                    request.NewScore!.Value,
                    details.MaxScore,
                    $"Corrected after appeal #{request.AppealId}"),
                token => StageDecisionAsync(request, details, deciderId, token),
                cancellationToken);
        }

        await StageDecisionAsync(request, details, deciderId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task StageDecisionAsync(DecideAppealRequest request, AppealDetailsDto details, string deciderId, CancellationToken cancellationToken)
    {
        var appeal = await db.Appeals.SingleAsync(a => a.Id == request.AppealId, cancellationToken);
        appeal.Decide(request.Upheld, request.Response, deciderId, clock.GetUtcNow());
        auditLog.Record(request.Upheld ? "AppealUpheld" : "AppealRejected", nameof(Appeal), appeal.Id.ToString(),
            request.Upheld ? $"Mark corrected to {request.NewScore!.Value:0.##} of {details.MaxScore:0.##}" : "Original mark stands");

        var student = (await userDirectory.GetByIdsAsync([appeal.StudentId], cancellationToken))[appeal.StudentId];
        if (await db.PortalSettings.Select(s => (bool?)s.EmailOnAppealDecided).SingleOrDefaultAsync(cancellationToken) ?? true)
        {
            notifier.Queue(
                student.Email,
                $"Appeal decided: {details.CourseCode} {details.SessionTitle}",
                $"Dear {student.FullName},\n\nYour appeal for {details.CourseCode} {details.SessionTitle} has been " +
                $"{(request.Upheld ? "upheld and your result corrected" : "reviewed and the original result stands")}.\n\n" +
                $"Response from the exam office:\n{request.Response.Trim()}\n\nAUCA Exam Office");
        }
    }
}
