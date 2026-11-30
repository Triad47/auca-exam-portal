using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Domain.QuestionBank;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.QuestionBank;

public sealed class QuestionBankService(
    IAppDbContext db, ICurrentUser currentUser, CourseService courses, AuditLog auditLog, TimeProvider clock)
{
    private const string AccessError = "This question or course is unavailable. Choose a course assigned to you.";

    public Task<IReadOnlyList<CourseListItemDto>> ListCoursesAsync(CancellationToken cancellationToken) =>
        courses.ListTaughtByCurrentUserAsync(cancellationToken);

    public async Task<Result<PagedList<QuestionRowDto>>> ListAsync(int courseId, int page, CancellationToken cancellationToken)
    {
        if (!await courses.CanTeachAsync(courseId, cancellationToken))
        {
            return Result<PagedList<QuestionRowDto>>.Failure(AccessError);
        }

        return Result<PagedList<QuestionRowDto>>.Success(await db.Questions.AsNoTracking()
            .Where(q => q.CourseId == courseId).OrderByDescending(q => q.Id)
            .Select(q => new QuestionRowDto(q.Id, q.CourseId, q.Text, q.Topic, q.Type, q.Difficulty, q.Marks, q.Status))
            .ToPagedListAsync(page, cancellationToken));
    }

    public async Task<QuestionDetailsDto?> GetAsync(int questionId, CancellationToken cancellationToken)
    {
        var question = await Project(db.Questions.Where(q => q.Id == questionId)).SingleOrDefaultAsync(cancellationToken);
        return question is not null && await courses.CanTeachAsync(question.Question.CourseId, cancellationToken) ? question : null;
    }

    public async Task<Result<int>> CreateAsync(SaveQuestionRequest request, CancellationToken cancellationToken)
    {
        if (!await courses.CanTeachAsync(request.CourseId, cancellationToken))
        {
            return Result<int>.Failure(AccessError);
        }

        if (QuestionValidation.FindProblem(request) is { } problem)
        {
            return Result<int>.Failure(problem);
        }

        var question = new Question(request.CourseId, request.Text, request.Type, request.Topic,
            request.Difficulty, request.Marks, currentUser.UserId!, clock.GetUtcNow());
        ApplyAnswers(question, request);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Questions.Add(question);
        await db.SaveChangesAsync(cancellationToken);
        auditLog.Record("QuestionCreated", nameof(Question), question.Id.ToString(), $"Course {question.CourseId}");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<int>.Success(question.Id);
    }

    // All or nothing: every row is checked with the same rules as the form first, so a file with one mistake adds
    // nothing and the lecturer fixes the listed rows and uploads it again, without creating duplicates.
    public async Task<QuestionImportOutcome> ImportAsync(int courseId, string csv, CancellationToken cancellationToken)
    {
        if (!await courses.CanTeachAsync(courseId, cancellationToken))
        {
            return new QuestionImportOutcome(0, [AccessError]);
        }

        var (rows, problems) = QuestionImport.Parse(courseId, csv);
        var allProblems = problems.Concat(rows
            .Select(row => QuestionValidation.FindProblem(row.Question) is { } problem ? $"Row {row.Row}: {problem}" : null)
            .OfType<string>())
            .OrderBy(problem => problem.StartsWith("Row ", StringComparison.Ordinal) && int.TryParse(problem[4..problem.IndexOf(':')], out var row) ? row : 0)
            .ToList();
        if (allProblems.Count > 0)
        {
            return new QuestionImportOutcome(0, allProblems);
        }

        if (rows.Count == 0)
        {
            return new QuestionImportOutcome(0, ["The file has no questions. Add one question per row below the heading row, without # at the start of the type."]);
        }

        var now = clock.GetUtcNow();
        var created = rows.Select(row =>
        {
            var request = row.Question;
            var question = new Question(courseId, request.Text, request.Type, request.Topic, request.Difficulty, request.Marks, currentUser.UserId!, now);
            ApplyAnswers(question, request);
            return question;
        }).ToList();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Questions.AddRange(created);
        await db.SaveChangesAsync(cancellationToken);
        foreach (var question in created)
        {
            auditLog.Record("QuestionImported", nameof(Question), question.Id.ToString(), $"Course {courseId}, from a file of {created.Count}");
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new QuestionImportOutcome(created.Count, []);
    }

    public async Task<Result> UpdateAsync(int questionId, SaveQuestionRequest request, CancellationToken cancellationToken)
    {
        var question = await db.Questions.Include(q => q.Options).Include(q => q.AcceptedAnswers).Include(q => q.Rubric)
            .SingleOrDefaultAsync(q => q.Id == questionId, cancellationToken);
        if (question is null || !await courses.CanTeachAsync(question.CourseId, cancellationToken))
        {
            return Result.Failure(AccessError);
        }

        if (request.CourseId != question.CourseId || request.Type != question.Type || question.Status == QuestionStatus.Submitted)
        {
            return Result.Failure("Keep the original course and type. Wait for moderation before editing a submitted question.");
        }

        if (QuestionValidation.FindProblem(request) is { } problem)
        {
            return Result.Failure(problem);
        }

        question.Revise(request.Text, request.Topic, request.Difficulty, request.Marks);
        ApplyAnswers(question, request);
        auditLog.Record("QuestionUpdated", nameof(Question), question.Id.ToString(), "Returned to draft for approval");
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return Result.Failure("This question changed during moderation. Reload it before saving again."); }
        return Result.Success();
    }

    public async Task<Result> SubmitAsync(int questionId, CancellationToken cancellationToken)
    {
        var question = await db.Questions.SingleOrDefaultAsync(q => q.Id == questionId, cancellationToken);
        if (question is null || !await courses.CanTeachAsync(question.CourseId, cancellationToken))
        {
            return Result.Failure(AccessError);
        }

        if (question.Status is not (QuestionStatus.Draft or QuestionStatus.Returned))
        {
            return Result.Failure("Only draft or returned questions can be submitted. Open another question.");
        }

        question.Submit();
        auditLog.Record("QuestionSubmitted", nameof(Question), question.Id.ToString(), "Submitted for moderation");
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return Result.Failure("This question changed before submission. Reload it before submitting again."); }
        return Result.Success();
    }

    public async Task<Result<IReadOnlyList<ApprovedQuestionDto>>> ListApprovedAsync(int courseId, CancellationToken cancellationToken)
    {
        if (!await courses.CanTeachAsync(courseId, cancellationToken))
        {
            return Result<IReadOnlyList<ApprovedQuestionDto>>.Failure(AccessError);
        }

        var approved = await Project(db.Questions.Where(q => q.CourseId == courseId && q.Status == QuestionStatus.Approved).OrderBy(q => q.Id))
            .ToListAsync(cancellationToken);
        return Result<IReadOnlyList<ApprovedQuestionDto>>.Success(approved.Select(q => new ApprovedQuestionDto(q.Id, q.Question)).ToList());
    }

    internal static IQueryable<QuestionDetailsDto> Project(IQueryable<Question> questions) => questions.AsNoTracking()
        .Select(q => new QuestionDetailsDto(q.Id, q.Status, q.ReturnComment,
            new SaveQuestionRequest(q.CourseId, q.Text, q.Type, q.Topic, q.Difficulty, q.Marks,
                q.Options.OrderBy(o => o.DisplayOrder).Select(o => new QuestionOptionRequest(o.Text, o.IsCorrect)).ToList(),
                q.AcceptedAnswers.OrderBy(a => a.Id).Select(a => a.Text).ToList(), q.NumericAnswer, q.NumericTolerance,
                q.TrueFalseAnswer, q.MarkingGuidance,
                q.Rubric.OrderBy(c => c.DisplayOrder).Select(c => new RubricCriterionRequest(c.Description, c.Marks)).ToList())));

    private static void ApplyAnswers(Question question, SaveQuestionRequest request)
    {
        switch (request.Type)
        {
            case QuestionType.MultipleChoice:
            case QuestionType.MultipleResponse:
                foreach (var option in request.Options) { question.AddOption(option.Text, option.IsCorrect); }
                break;
            case QuestionType.FillInTheBlank:
            case QuestionType.ShortAnswer:
                foreach (var answer in request.AcceptedAnswers) { question.AddAcceptedAnswer(answer); }
                break;
            case QuestionType.Numeric:
                question.SetNumericAnswer(request.NumericAnswer!.Value, request.NumericTolerance!.Value);
                break;
            case QuestionType.TrueFalse:
                question.SetTrueFalseAnswer(request.TrueFalseAnswer!.Value);
                break;
            case QuestionType.Essay:
                question.SetMarkingGuidance(request.MarkingGuidance!);
                foreach (var criterion in request.Rubric) { question.AddRubricCriterion(criterion.Description, criterion.Marks); }
                break;
        }
    }
}
