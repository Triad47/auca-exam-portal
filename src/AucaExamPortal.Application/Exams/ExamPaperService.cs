using System.Security.Cryptography;
using System.Text.Json;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application.QuestionBank;
using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Domain.Exams;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Exams;

public sealed class ExamPaperService(
    IAppDbContext db, ICurrentUser currentUser, CourseService courses, ScheduleService scheduling, TimeProvider clock)
{
    // The portal runs on one server. Serial creation makes simultaneous retries return the same paper.
    private static readonly SemaphoreSlim CreationLock = new(1, 1);

    public async Task<Result<ExamPaperDto>> GetOrCreateAsync(int examSessionId, CancellationToken cancellationToken)
    {
        var session = await scheduling.GetForCurrentStudentAsync(examSessionId, cancellationToken);
        var now = clock.GetUtcNow();
        if (session is null || now < session.StartsAt || now >= session.EndsAt)
        {
            return Result<ExamPaperDto>.Failure("This exam is unavailable. Check your enrollment and the scheduled exam time.");
        }

        await CreationLock.WaitAsync(cancellationToken);
        try
        {
            var existing = await db.ExamPapers.AsNoTracking()
                .Where(p => p.ExamSessionId == examSessionId && p.StudentId == currentUser.UserId)
                .Select(p => new { p.Id, p.SnapshotJson }).SingleOrDefaultAsync(cancellationToken);
            if (existing is not null) { return Result<ExamPaperDto>.Success(ToStudentDto(existing.Id, examSessionId, Read(existing.SnapshotJson))); }
            var exam = await db.Exams.AsNoTracking().Where(e => e.ExamSessionId == examSessionId && e.PublishedAt != null)
                .Select(e => new { e.Id, e.CourseId, e.PublishedContentJson }).SingleOrDefaultAsync(cancellationToken);
            if (exam is null) { return Result<ExamPaperDto>.Failure("The exam paper has not been published. Ask the invigilator to contact your lecturer."); }
            var published = JsonSerializer.Deserialize<PublishedExamContent>(exam.PublishedContentJson!)!;
            var snapshot = Generate(published);
            var paper = new ExamPaper(exam.Id, examSessionId, exam.CourseId, currentUser.UserId!, JsonSerializer.Serialize(snapshot), now);
            db.ExamPapers.Add(paper);
            await db.SaveChangesAsync(cancellationToken);
            return Result<ExamPaperDto>.Success(ToStudentDto(paper.Id, examSessionId, snapshot));
        }
        finally { CreationLock.Release(); }
    }

    public async Task<ExamBriefingDto?> GetBriefingAsync(int examSessionId, CancellationToken cancellationToken)
    {
        var session = await scheduling.GetForCurrentStudentAsync(examSessionId, cancellationToken);
        if (session is null) { return null; }

        var attempt = await db.Attempts.AsNoTracking()
            .Where(a => a.ExamSessionId == examSessionId && a.StudentId == currentUser.UserId)
            .Select(a => new { a.Status, a.ExtraMinutes }).SingleOrDefaultAsync(cancellationToken);
        var json = await db.Exams.AsNoTracking().Where(e => e.ExamSessionId == examSessionId && e.PublishedAt != null)
            .Select(e => e.PublishedContentJson).SingleOrDefaultAsync(cancellationToken);

        var count = 0;
        decimal minMarks = 0, maxMarks = 0;
        if (json is not null)
        {
            foreach (var section in JsonSerializer.Deserialize<PublishedExamContent>(json)!.Sections)
            {
                count += section.FixedQuestions.Count + section.Pools.Sum(p => p.Count);
                var fixedMarks = section.FixedQuestions.Sum(q => q.Content.Marks);
                minMarks += fixedMarks + section.Pools.Sum(p => p.Questions.Select(q => q.Content.Marks).Order().Take(p.Count).Sum());
                maxMarks += fixedMarks + section.Pools.Sum(p => p.Questions.Select(q => q.Content.Marks).OrderDescending().Take(p.Count).Sum());
            }
        }

        return new ExamBriefingDto(session.Id, session.CourseCode, session.Title, session.RoomName, session.StartsAt,
            session.EndsAt.AddMinutes(attempt?.ExtraMinutes ?? 0), session.ExtraTimePercent, json is not null,
            count, minMarks, maxMarks, attempt?.Status);
    }

    // For the Attempts feature, which already checked that the attempt belongs to this student and enforces
    // the deadline itself, including time an invigilator added. That is why there is no session window check here.
    internal async Task<ExamPaperDto?> GetSavedPaperAsync(Guid paperId, string studentId, CancellationToken cancellationToken)
    {
        var paper = await db.ExamPapers.AsNoTracking()
            .Where(p => p.Id == paperId && p.StudentId == studentId)
            .Select(p => new { p.Id, p.ExamSessionId, p.SnapshotJson })
            .SingleOrDefaultAsync(cancellationToken);
        return paper is null ? null : ToStudentDto(paper.Id, paper.ExamSessionId, Read(paper.SnapshotJson));
    }

    // For submissions made without the student signed in: the timer worker at the deadline, or an invigilator's force submit.
    internal async Task<PaperForGradingDto?> GetForAttemptSubmissionAsync(Guid paperId, CancellationToken cancellationToken)
    {
        var paper = await db.ExamPapers.AsNoTracking().Where(p => p.Id == paperId)
            .Select(p => new { p.Id, p.ExamSessionId, p.CourseId, p.StudentId, p.SnapshotJson }).SingleOrDefaultAsync(cancellationToken);
        return paper is null ? null : new PaperForGradingDto(paper.Id, paper.ExamSessionId, paper.CourseId, paper.StudentId, Read(paper.SnapshotJson));
    }

    internal async Task<PaperForGradingDto?> GetForGradingAsync(Guid paperId, CancellationToken cancellationToken)
    {
        var paper = await db.ExamPapers.AsNoTracking().Where(p => p.Id == paperId)
            .Select(p => new { p.Id, p.ExamSessionId, p.CourseId, p.StudentId, p.SnapshotJson }).SingleOrDefaultAsync(cancellationToken);
        if (paper is null || !await courses.CanTeachAsync(paper.CourseId, cancellationToken)) { return null; }
        return new PaperForGradingDto(paper.Id, paper.ExamSessionId, paper.CourseId, paper.StudentId, Read(paper.SnapshotJson));
    }

    private static PaperSnapshot Read(string snapshotJson) => JsonSerializer.Deserialize<PaperSnapshot>(snapshotJson)!;

    private static ExamPaperDto ToStudentDto(Guid paperId, int sessionId, PaperSnapshot snapshot) => new(paperId, sessionId,
        snapshot.Sections.Select(s => new PaperSectionDto(s.Title, s.Questions.Select(q =>
            new PaperQuestionDto(q.Id, q.Content.Text, q.Content.Type, q.Content.Marks,
                q.Options.Select(o => new PaperOptionDto(o.Id, o.Text)).ToList())).ToList())).ToList());

    private static PaperSnapshot Generate(PublishedExamContent published) => new(published.Sections.Select(section =>
    {
        var selected = new List<ApprovedQuestionDto>(section.FixedQuestions);
        foreach (var pool in section.Pools) { selected.AddRange(Shuffle(pool.Questions).Take(pool.Count)); }
        var questions = Shuffle(selected).Select(question => new PaperQuestionSnapshot(Guid.NewGuid(), question.Id, question.Content,
            Shuffle(question.Content.Options).Select(o => new PaperOptionSnapshot(Guid.NewGuid(), o.Text, o.IsCorrect)).ToList())).ToList();
        return new PaperSectionSnapshot(section.Title, questions);
    }).ToList());

    private static IReadOnlyList<T> Shuffle<T>(IReadOnlyList<T> values)
    {
        var shuffled = values.ToArray();
        for (var i = shuffled.Length - 1; i > 0; i--)
        {
            var other = RandomNumberGenerator.GetInt32(i + 1);
            (shuffled[i], shuffled[other]) = (shuffled[other], shuffled[i]);
        }

        return shuffled;
    }
}
