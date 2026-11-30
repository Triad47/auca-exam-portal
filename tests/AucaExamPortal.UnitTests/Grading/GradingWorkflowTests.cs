using AucaExamPortal.Application.Exams;
using AucaExamPortal.Application.Grading;
using AucaExamPortal.Domain.QuestionBank;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.Grading;

public sealed class GradingWorkflowTests : IDisposable
{
    private readonly TestWorld _world = new();
    private int _sessionId;
    private ExamPaperDto _alicePaper = null!;
    private ExamPaperDto _bobPaper = null!;

    private async Task TwoEssayPapersAsync()
    {
        (_, _sessionId) = await _world.AddPublishedExamAsync(QuestionType.MultipleChoice, QuestionType.Essay);
        _world.Clock.Now = TestWorld.Today.AddHours(1);
        _alicePaper = await SubmitAsync(_world.Alice);
        _world.Clock.Now = TestWorld.Today.AddHours(1).AddMinutes(5);
        _bobPaper = await SubmitAsync(_world.Bob);
        _world.SignInAs(_world.Lecturer);
    }

    private async Task<ExamPaperDto> SubmitAsync(Infrastructure.Identity.ApplicationUser student)
    {
        _world.SignInAs(student);
        var paper = (await _world.Papers().GetOrCreateAsync(_sessionId, CancellationToken.None)).Value;
        var answers = paper.Sections.SelectMany(s => s.Questions)
            .Select(q => q.Type == QuestionType.Essay ? new PaperAnswerDto(q.Id, [], "An answer.") : new PaperAnswerDto(q.Id, [], null)).ToList();
        Assert.True((await _world.Grading().SubmitAttemptAsync(paper.Id, answers, CancellationToken.None)).Succeeded);
        return paper;
    }

    private Guid EssayOf(ExamPaperDto paper) => paper.Sections.SelectMany(s => s.Questions).Single(q => q.Type == QuestionType.Essay).Id;

    [Fact]
    public async Task ListByExamAsync_TwoPapers_GroupsThemUnderOneExamWithProgress()
    {
        await TwoEssayPapersAsync();

        var exam = Assert.Single(await _world.Grading().ListByExamAsync(CancellationToken.None));

        Assert.Equal(_sessionId, exam.ExamSessionId);
        Assert.Equal(2, exam.Papers.Count);
        Assert.Equal(2, exam.EssaysToGrade);
        Assert.Equal(0, exam.ReadyToRecord);
        Assert.Equal(0, exam.Recorded);
    }

    [Fact]
    public async Task FindNextEssayAsync_GradingInOrder_MovesFromTheFirstSubmittedPaperToTheNext()
    {
        await TwoEssayPapersAsync();

        var first = await _world.Grading().FindNextEssayAsync(_sessionId, CancellationToken.None);
        var position = await _world.Grading().GetEssayPositionAsync(first!.PaperId, first.QuestionId, CancellationToken.None);
        await _world.Grading().GradeEssayAsync(first.PaperId, first.QuestionId, [new(0, 2m), new(1, 1m)], null, CancellationToken.None);
        var second = await _world.Grading().FindNextEssayAsync(_sessionId, CancellationToken.None);
        await _world.Grading().GradeEssayAsync(second!.PaperId, second.QuestionId, [new(0, 1m), new(1, 1m)], null, CancellationToken.None);

        Assert.Equal(_alicePaper.Id, first.PaperId);
        Assert.Equal(EssayOf(_alicePaper), first.QuestionId);
        Assert.Equal(new EssayPositionDto(1, 2, 2, 1, 1), position);
        Assert.Equal(_bobPaper.Id, second.PaperId);
        Assert.Null(await _world.Grading().FindNextEssayAsync(_sessionId, CancellationToken.None));
    }

    [Fact]
    public async Task RecordFinishedAsync_OneFinishedPaper_RecordsOnlyThatTotal()
    {
        await TwoEssayPapersAsync();
        await _world.Grading().GradeEssayAsync(_alicePaper.Id, EssayOf(_alicePaper), [new(0, 2m), new(1, 2m)], null, CancellationToken.None);

        var recorded = await _world.Grading().RecordFinishedAsync(_sessionId, CancellationToken.None);

        Assert.True(recorded.Succeeded, recorded.Error);
        Assert.Equal(1, recorded.Value);
        var entry = await _world.Database.CreateContext().ResultEntries.SingleAsync();
        Assert.Equal(_world.Alice.Id, entry.StudentId);
        var exam = Assert.Single(await _world.Grading().ListByExamAsync(CancellationToken.None));
        Assert.Equal(1, exam.Recorded);
        Assert.Equal(1, exam.EssaysToGrade);
    }

    [Fact]
    public async Task RecordFinishedAsync_OtherLecturer_RecordsNothing()
    {
        await TwoEssayPapersAsync();
        await _world.Grading().GradeEssayAsync(_alicePaper.Id, EssayOf(_alicePaper), [new(0, 2m), new(1, 2m)], null, CancellationToken.None);
        _world.SignInAs(_world.OtherLecturer);

        var recorded = await _world.Grading().RecordFinishedAsync(_sessionId, CancellationToken.None);

        Assert.Equal(0, recorded.Value);
        Assert.Empty(await _world.Grading().ListByExamAsync(CancellationToken.None));
        Assert.Empty(_world.Database.CreateContext().ResultEntries);
    }

    [Fact]
    public async Task GetForAppealAsync_ExamOfficer_SeesTheMarkedPaperButOthersDoNot()
    {
        await TwoEssayPapersAsync();
        await _world.Grading().GradeEssayAsync(_alicePaper.Id, EssayOf(_alicePaper), [new(0, 2m), new(1, 1m)], "Explain the second point.", CancellationToken.None);

        var asLecturer = await _world.Grading().GetForAppealAsync(_sessionId, _world.Alice.Id, CancellationToken.None);
        _world.SignInAs(_world.Officer);
        var asOfficer = await _world.Grading().GetForAppealAsync(_sessionId, _world.Alice.Id, CancellationToken.None);

        Assert.Null(asLecturer);
        var essay = asOfficer!.Questions.Single(q => q.Type == QuestionType.Essay);
        Assert.Equal(3m, essay.Score);
        Assert.Equal("Explain the second point.", essay.Feedback);
        Assert.Equal("An answer.", essay.AnswerText);
    }

    public void Dispose() => _world.Dispose();
}
