using System.Text.Json;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Exams;
using AucaExamPortal.Application.Results;
using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Grading;
using AucaExamPortal.Domain.QuestionBank;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Grading;

public sealed class GradingService(
    IAppDbContext db, ExamPaperService papers, CourseService courses,
    ResultService results, ScheduleService scheduling, AuditLog auditLog, TimeProvider clock, IUserDirectory users)
{
    private const string AccessError = "This submission is unavailable. Choose a submission for a course assigned to you.";
    private static readonly SemaphoreSlim SubmissionLock = new(1, 1);
    private static readonly SemaphoreSlim FinalizationLock = new(1, 1);

    // The only way answers reach grading. Attempts calls it for every submission: by the student, at the deadline,
    // or forced by an invigilator, after it has checked who owns the attempt and that it is still open.
    internal async Task<Result> SubmitAttemptAsync(Guid paperId, IReadOnlyList<PaperAnswerDto> answers, CancellationToken cancellationToken)
    {
        var paper = await papers.GetForAttemptSubmissionAsync(paperId, cancellationToken);
        if (paper is null) { return Result.Failure("The paper for this attempt no longer exists. Contact the exam office."); }
        return await SubmitPaperAsync(paper, answers, cancellationToken);
    }

    private async Task<Result> SubmitPaperAsync(PaperForGradingDto paper, IReadOnlyList<PaperAnswerDto> answers, CancellationToken cancellationToken)
    {
        var paperId = paper.Id;
        await SubmissionLock.WaitAsync(cancellationToken);
        try
        {
            if (await db.GradingSubmissions.AnyAsync(s => s.Id == paperId, cancellationToken)) { return Result.Success(); }
            var questions = paper.Content.Sections.SelectMany(s => s.Questions).ToList();
            if (FindAnswerProblem(questions, answers) is { } problem) { return Result.Failure(problem); }
            var submission = new GradingSubmission(paperId, paper.ExamSessionId, paper.CourseId, paper.StudentId,
                JsonSerializer.Serialize(answers), clock.GetUtcNow());
            var byQuestion = answers.ToDictionary(a => a.QuestionId);
            foreach (var question in questions)
            {
                var answer = byQuestion.GetValueOrDefault(question.Id) ?? new PaperAnswerDto(question.Id, [], null);
                submission.Grades.Add(new QuestionGrade(paperId, question.Id, question.Content.Type, question.Content.Marks, ObjectiveGrader.Grade(question, answer)));
            }

            db.GradingSubmissions.Add(submission);
            await db.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        finally { SubmissionLock.Release(); }
    }

    public async Task<PagedList<GradingQueueRowDto>> ListAsync(int page, CancellationToken cancellationToken)
    {
        var taught = (await courses.ListTaughtByCurrentUserAsync(cancellationToken)).Select(c => c.Id).ToList();
        var submissions = await db.GradingSubmissions.AsNoTracking().Where(s => taught.Contains(s.CourseId))
            .OrderBy(s => s.RecordedAt != null).ThenBy(s => s.SubmittedAt).ThenBy(s => s.Id)
            .Select(s => new GradingQueueRowDto(s.Id, s.ExamSessionId, s.StudentId, s.Grades.Count(g => g.Score == null), s.RecordedAt != null, null, null))
            .ToPagedListAsync(page, cancellationToken);
        var students = await users.GetByIdsAsync(submissions.Items.Select(s => s.StudentId).Distinct().ToList(), cancellationToken);
        var sessions = await scheduling.GetSessionNamesAsync(submissions.Items.Select(s => s.ExamSessionId).Distinct().ToList(), cancellationToken);
        return new PagedList<GradingQueueRowDto>(submissions.Items.Select(s => s with
            {
                StudentName = students[s.StudentId].FullName,
                SessionName = sessions.GetValueOrDefault(s.ExamSessionId),
            }).ToList(),
            submissions.Page, submissions.PageSize, submissions.TotalCount);
    }

    public async Task<GradingDetailsDto?> GetAsync(Guid paperId, CancellationToken cancellationToken)
    {
        var paper = await papers.GetForGradingAsync(paperId, cancellationToken);
        if (paper is null) { return null; }
        var submission = await db.GradingSubmissions.AsNoTracking().Where(s => s.Id == paperId)
            .Select(s => new { s.AnswersJson, s.RecordedAt, Grades = s.Grades.Select(g => new
                { g.PaperQuestionId, g.Score, g.RubricScoresJson, g.Feedback }).ToList() }).SingleOrDefaultAsync(cancellationToken);
        if (submission is null) { return null; }
        var answers = JsonSerializer.Deserialize<List<PaperAnswerDto>>(submission.AnswersJson)!.ToDictionary(a => a.QuestionId);
        var grades = submission.Grades.ToDictionary(g => g.PaperQuestionId);
        var questions = paper.Content.Sections.SelectMany(s => s.Questions).Select(q =>
        {
            var answer = answers.GetValueOrDefault(q.Id);
            var grade = grades[q.Id];
            return new GradingQuestionDto(q.Id, q.Content.Type, q.Content.Text, q.Content.Marks, grade.Score, answer?.Text,
                q.Options.Where(o => answer?.OptionIds.Contains(o.Id) == true).Select(o => o.Text).ToList(),
                q.Content.MarkingGuidance, q.Content.Rubric,
                grade.RubricScoresJson is null ? [] : JsonSerializer.Deserialize<List<CriterionScoreRequest>>(grade.RubricScoresJson)!, grade.Feedback);
        }).ToList();
        var students = await users.GetByIdsAsync([paper.StudentId], cancellationToken);
        var sessions = await scheduling.GetSessionNamesAsync([paper.ExamSessionId], cancellationToken);
        return new GradingDetailsDto(paperId, paper.ExamSessionId, paper.StudentId, submission.RecordedAt.HasValue, questions,
            students[paper.StudentId].FullName, sessions.GetValueOrDefault(paper.ExamSessionId));
    }

    public async Task<Result> GradeEssayAsync(Guid paperId, Guid questionId, IReadOnlyList<CriterionScoreRequest> scores,
        string? feedback, CancellationToken cancellationToken)
    {
        var details = await GetAsync(paperId, cancellationToken);
        var question = details?.Questions.SingleOrDefault(q => q.QuestionId == questionId);
        if (details is null || question is null) { return Result.Failure(AccessError); }
        if (details.Recorded || question.Type != QuestionType.Essay)
        {
            return Result.Failure("Choose an essay from an unrecorded submission. Recorded marks require the Results correction process.");
        }

        if (FindRubricProblem(question, scores, feedback) is { } problem) { return Result.Failure(problem); }
        var submission = await db.GradingSubmissions.Include(s => s.Grades).SingleAsync(s => s.Id == paperId, cancellationToken);
        if (submission.RecordedAt.HasValue) { return Result.Failure("This total has already been recorded. Reload the grading queue."); }
        submission.Grades.Single(g => g.PaperQuestionId == questionId).GradeEssay(scores.Sum(c => c.Score), JsonSerializer.Serialize(scores), feedback);
        submission.Touch();
        auditLog.Record("EssayGraded", nameof(GradingSubmission), paperId.ToString(), $"Paper question {questionId}");
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return Result.Failure("Another lecturer changed this submission. Reload it before grading again."); }
        return Result.Success();
    }

    public async Task<Result> FinalizeAsync(Guid paperId, CancellationToken cancellationToken)
    {
        var paper = await papers.GetForGradingAsync(paperId, cancellationToken);
        if (paper is null) { return Result.Failure(AccessError); }
        await FinalizationLock.WaitAsync(cancellationToken);
        try
        {
            var submission = await db.GradingSubmissions.Include(s => s.Grades).SingleOrDefaultAsync(s => s.Id == paperId, cancellationToken);
            if (submission is null) { return Result.Failure("This paper has not been submitted. Return to the grading queue."); }
            if (submission.RecordedAt.HasValue) { return Result.Success(); }
            if (submission.Grades.Any(g => g.Score is null)) { return Result.Failure("Grade every essay before recording this student's total."); }
            var score = submission.Grades.Sum(g => g.Score!.Value);
            var maxScore = submission.Grades.Sum(g => g.MaxScore);
            var version = submission.Version;
            submission.Record(clock.GetUtcNow());
            var entry = auditLog.Record("GradingFinalized", nameof(GradingSubmission), paperId.ToString(), $"Session {paper.ExamSessionId}");
            // Save the completion marker with the result so a retry cannot append the same total twice.
            var recorded = await results.RecordAsync(new RecordResultRequest(paper.ExamSessionId, paper.StudentId, score, maxScore, "Graded"), cancellationToken);
            if (!recorded.Succeeded)
            {
                submission.CancelRecording(version);
                auditLog.DiscardPending(entry);
                return Result.Failure(recorded.Error!);
            }

            return Result.Success();
        }
        catch (DbUpdateConcurrencyException) { return Result.Failure("Another lecturer changed this submission. Reload it before recording the total."); }
        finally { FinalizationLock.Release(); }
    }

    private static string? FindAnswerProblem(IReadOnlyList<PaperQuestionSnapshot> questions, IReadOnlyList<PaperAnswerDto> answers)
    {
        if (answers.Count > questions.Count || answers.Select(a => a.QuestionId).Distinct().Count() != answers.Count)
        {
            return "Send each paper question at most once. Reload the saved paper before submitting.";
        }

        var byId = questions.ToDictionary(q => q.Id);
        foreach (var answer in answers)
        {
            if (!byId.TryGetValue(answer.QuestionId, out var question) || answer.Text?.Length > Question.MaxTextLength ||
                answer.OptionIds.Count != answer.OptionIds.Distinct().Count() || answer.OptionIds.Any(id => !question.Options.Any(o => o.Id == id)) ||
                (question.Content.Type == QuestionType.MultipleChoice && answer.OptionIds.Count > 1))
            {
                return "Use only question and option IDs from your saved paper, with one option for multiple choice and at most 10000 characters per answer.";
            }
        }

        return null;
    }

    private static string? FindRubricProblem(GradingQuestionDto question, IReadOnlyList<CriterionScoreRequest> scores, string? feedback)
    {
        if (feedback?.Length > 2000 || scores.Count != question.Rubric.Count || scores.Select(s => s.CriterionIndex).Distinct().Count() != scores.Count ||
            scores.Any(s => s.CriterionIndex < 0 || s.CriterionIndex >= question.Rubric.Count || s.Score < 0 ||
                s.Score > question.Rubric[s.CriterionIndex].Marks || decimal.Round(s.Score, 2) != s.Score))
        {
            return "Score every rubric criterion once, between zero and its maximum, using up to two decimal places. Keep feedback to 2000 characters or fewer.";
        }

        return null;
    }
}
