using AucaExamPortal.Application.Exams;
using AucaExamPortal.Application.Grading;
using AucaExamPortal.Domain.QuestionBank;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.Grading;

public sealed class GradingServiceTests : IDisposable
{
    private readonly TestWorld _world = new();

    [Fact]
    public async Task FinalizeAsync_AllQuestionTypes_RecordsTotalOnceAndResultsControlsPublication()
    {
        var exam = await _world.AddPublishedExamAsync(Enum.GetValues<QuestionType>());
        _world.Clock.Now = TestWorld.Today.AddHours(1);
        _world.SignInAs(_world.Alice);
        var paper = (await _world.Papers().GetOrCreateAsync(exam.SessionId, CancellationToken.None)).Value;
        var answers = CorrectAnswers(paper);
        Assert.True((await _world.Grading().SubmitAttemptAsync(paper.Id, answers, CancellationToken.None)).Succeeded);
        Assert.True((await _world.Grading().SubmitAttemptAsync(paper.Id, [], CancellationToken.None)).Succeeded);
        _world.SignInAs(_world.Lecturer);
        var grades = (await _world.Grading().GetAsync(paper.Id, CancellationToken.None))!;
        Assert.Equal(24m, grades.Questions.Where(q => q.Type != QuestionType.Essay).Sum(q => q.Score));
        Assert.False((await _world.Grading().FinalizeAsync(paper.Id, CancellationToken.None)).Succeeded);
        var essay = grades.Questions.Single(q => q.Type == QuestionType.Essay);
        Assert.True((await _world.Grading().GradeEssayAsync(paper.Id, essay.QuestionId, [new(0, 1.5m), new(1, 2m)], "Good explanation.", CancellationToken.None)).Succeeded);
        Assert.True((await _world.Grading().FinalizeAsync(paper.Id, CancellationToken.None)).Succeeded);
        Assert.True((await _world.Grading().FinalizeAsync(paper.Id, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Grading().GradeEssayAsync(paper.Id, essay.QuestionId, [new(0, 2m), new(1, 2m)], null, CancellationToken.None)).Succeeded);
        using var verification = _world.Database.CreateContext();
        var recorded = await verification.ResultEntries.SingleAsync();
        Assert.Equal(27.5m, recorded.Score);
        Assert.Equal(28m, recorded.MaxScore);
        Assert.Equal(exam.SessionId, recorded.ExamSessionId);
        Assert.Equal(_world.Alice.Id, recorded.StudentId);
        Assert.Equal(_world.Lecturer.Id, recorded.RecordedById);
        Assert.Equal("Graded", recorded.Reason);
        Assert.True((await _world.Results().VerifyChainAsync(CancellationToken.None)).IsIntact);
        _world.SignInAs(_world.Alice);
        Assert.Empty(await _world.Results().ListPublishedForCurrentStudentAsync(CancellationToken.None));
        _world.SignInAs(_world.Bob);
        var bobsPaper = (await _world.Papers().GetOrCreateAsync(exam.SessionId, CancellationToken.None)).Value;
        await _world.Grading().SubmitAttemptAsync(bobsPaper.Id, [], CancellationToken.None);
        _world.SignInAs(_world.Lecturer);
        Assert.True((await _world.Grading().FinalizeAsync(bobsPaper.Id, CancellationToken.None)).Succeeded);
        _world.SignInAs(_world.Officer);
        _world.Clock.Now = TestWorld.Today.AddDays(1);
        Assert.True((await _world.Results().PublishAsync(exam.SessionId, CancellationToken.None)).Succeeded);
        _world.SignInAs(_world.Alice);
        Assert.Equal(27.5m, Assert.Single(await _world.Results().ListPublishedForCurrentStudentAsync(CancellationToken.None)).Score);
    }

    [Fact]
    public async Task GradingMethods_Student_CannotReadOrRecordSubmission()
    {
        var paper = await CreatePaperAsync(QuestionType.Numeric);
        await _world.Grading().SubmitAttemptAsync(paper.Id, [], CancellationToken.None);
        _world.SignInAs(_world.Bob);
        Assert.Null(await _world.Grading().GetAsync(paper.Id, CancellationToken.None));
        Assert.False((await _world.Grading().FinalizeAsync(paper.Id, CancellationToken.None)).Succeeded);
        Assert.Empty(await _world.Database.Context.ResultEntries.ToListAsync());
    }

    [Fact]
    public async Task GradingMethods_OtherLecturer_CannotReadOrChangeSubmission()
    {
        var paper = await CreatePaperAsync(QuestionType.Essay);
        await _world.Grading().SubmitAttemptAsync(paper.Id, CorrectAnswers(paper), CancellationToken.None);
        _world.SignInAs(_world.OtherLecturer);
        Assert.Null(await _world.Grading().GetAsync(paper.Id, CancellationToken.None));
        Assert.Empty((await _world.Grading().ListAsync(1, CancellationToken.None)).Items);
        Assert.False((await _world.Grading().GradeEssayAsync(paper.Id, paper.Sections.Single().Questions.Single().Id, [new(0, 2m), new(1, 2m)], null, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Grading().FinalizeAsync(paper.Id, CancellationToken.None)).Succeeded);
    }

    [Fact]
    public async Task SubmitAttemptAsync_ForeignOrDuplicateIds_IsRejected()
    {
        var paper = await CreatePaperAsync(QuestionType.MultipleChoice);
        var question = paper.Sections.Single().Questions.Single();
        var answer = new PaperAnswerDto(question.Id, [question.Options[0].Id], null);
        Assert.False((await _world.Grading().SubmitAttemptAsync(paper.Id, [answer, answer], CancellationToken.None)).Succeeded);
        Assert.False((await _world.Grading().SubmitAttemptAsync(paper.Id, [answer with { QuestionId = Guid.NewGuid() }], CancellationToken.None)).Succeeded);
        Assert.False((await _world.Grading().SubmitAttemptAsync(paper.Id, [answer with { OptionIds = [Guid.NewGuid()] }], CancellationToken.None)).Succeeded);
        Assert.False((await _world.Grading().SubmitAttemptAsync(paper.Id, [answer with { OptionIds = [question.Options[0].Id, question.Options[0].Id] }], CancellationToken.None)).Succeeded);
        Assert.Empty(await _world.Database.Context.GradingSubmissions.ToListAsync());
    }

    [Fact]
    public async Task GradeEssayAsync_InvalidRubricScores_AreRejected()
    {
        var paper = await CreatePaperAsync(QuestionType.Essay);
        await _world.Grading().SubmitAttemptAsync(paper.Id, CorrectAnswers(paper), CancellationToken.None);
        _world.SignInAs(_world.Lecturer);
        var questionId = paper.Sections.Single().Questions.Single().Id;
        Assert.False((await _world.Grading().GradeEssayAsync(paper.Id, questionId, [new(0, 3m), new(1, 0m)], null, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Grading().GradeEssayAsync(paper.Id, questionId, [new(0, -1m), new(1, 1m)], null, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Grading().GradeEssayAsync(paper.Id, questionId, [new(0, 1m)], null, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Grading().GradeEssayAsync(paper.Id, questionId, [new(0, 1m), new(0, 1m)], null, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Grading().GradeEssayAsync(paper.Id, Guid.NewGuid(), [new(0, 1m), new(1, 1m)], null, CancellationToken.None)).Succeeded);
        Assert.Null((await _world.Grading().GetAsync(paper.Id, CancellationToken.None))!.Questions.Single().Score);
    }

    [Fact]
    public async Task FinalizeAsync_ResultsRejectsEnrollment_DoesNotMarkSubmissionRecorded()
    {
        var paper = await CreatePaperAsync(QuestionType.Numeric);
        await _world.Grading().SubmitAttemptAsync(paper.Id, [], CancellationToken.None);
        var enrollment = _world.Programming.Enrollments.Single(e => e.StudentId == _world.Alice.Id);
        _world.Programming.Enrollments.Remove(enrollment);
        await _world.Database.Context.SaveChangesAsync();
        _world.SignInAs(_world.Lecturer);
        Assert.False((await _world.Grading().FinalizeAsync(paper.Id, CancellationToken.None)).Succeeded);
        await _world.Database.Context.SaveChangesAsync();
        using var verification = _world.Database.CreateContext();
        Assert.Null((await verification.GradingSubmissions.SingleAsync()).RecordedAt);
        Assert.Empty(await verification.ResultEntries.ToListAsync());
        Assert.Empty(await verification.AuditEntries.Where(a => a.Action == "GradingFinalized").ToListAsync());
    }

    private async Task<ExamPaperDto> CreatePaperAsync(QuestionType type)
    {
        var exam = await _world.AddPublishedExamAsync(type);
        _world.Clock.Now = TestWorld.Today.AddHours(1);
        _world.SignInAs(_world.Alice);
        return (await _world.Papers().GetOrCreateAsync(exam.SessionId, CancellationToken.None)).Value;
    }

    private static IReadOnlyList<PaperAnswerDto> CorrectAnswers(ExamPaperDto paper) =>
        paper.Sections.SelectMany(s => s.Questions).Select(q => q.Type switch
        {
            QuestionType.MultipleChoice or QuestionType.MultipleResponse => new PaperAnswerDto(q.Id, [q.Options.Single(o => o.Text == "Atomicity").Id], null),
            QuestionType.Numeric => new PaperAnswerDto(q.Id, [], "4"),
            QuestionType.TrueFalse => new PaperAnswerDto(q.Id, [], "true"),
            QuestionType.Essay => new PaperAnswerDto(q.Id, [], "Atomicity prevents partially committed transactions."),
            _ => new PaperAnswerDto(q.Id, [], "Atomicity"),
        }).ToList();

    public void Dispose() => _world.Dispose();

    [Fact]
    public async Task GradeEssayAsync_ZeroAndMaximumScores_AreAcceptedAndExtraPrecisionIsRejected()
    {
        var paper = await CreatePaperAsync(QuestionType.Essay);
        await _world.Grading().SubmitAttemptAsync(paper.Id, CorrectAnswers(paper), CancellationToken.None);
        _world.SignInAs(_world.Lecturer);
        var questionId = paper.Sections.Single().Questions.Single().Id;
        Assert.True((await _world.Grading().GradeEssayAsync(paper.Id, questionId, [new(0, 0m), new(1, 0m)], null, CancellationToken.None)).Succeeded);
        Assert.Equal(0m, (await _world.Grading().GetAsync(paper.Id, CancellationToken.None))!.Questions.Single().Score);
        Assert.True((await _world.Grading().GradeEssayAsync(paper.Id, questionId, [new(0, 2m), new(1, 2m)], null, CancellationToken.None)).Succeeded);
        Assert.Equal(4m, (await _world.Grading().GetAsync(paper.Id, CancellationToken.None))!.Questions.Single().Score);
        Assert.False((await _world.Grading().GradeEssayAsync(paper.Id, questionId, [new(0, 1.001m), new(1, 1m)], null, CancellationToken.None)).Succeeded);
    }
}
