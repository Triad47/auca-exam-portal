using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.QuestionBank;

namespace AucaExamPortal.UnitTests.Exams;

public sealed class ExamBriefingTests : IDisposable
{
    private readonly TestWorld _world = new();

    [Fact]
    public async Task GetBriefingAsync_PublishedExam_CountsQuestionsAndMarksBeforeTheStudentStarts()
    {
        var (_, sessionId) = await _world.AddPublishedExamAsync(QuestionType.MultipleChoice, QuestionType.Essay, QuestionType.TrueFalse);
        _world.SignInAs(_world.Alice);

        var briefing = await _world.Papers().GetBriefingAsync(sessionId, CancellationToken.None);

        Assert.NotNull(briefing);
        Assert.True(briefing.IsPublished);
        Assert.Equal(3, briefing.QuestionCount);
        Assert.Equal(12m, briefing.MinMarks);
        Assert.Equal(12m, briefing.MaxMarks);
        Assert.Null(briefing.AttemptStatus);
    }

    [Fact]
    public async Task GetBriefingAsync_AfterStarting_ReportsTheAttemptInProgress()
    {
        var (_, sessionId) = await _world.AddPublishedExamAsync(QuestionType.MultipleChoice);
        _world.Clock.Now = TestWorld.Today.AddHours(1).AddMinutes(5);
        _world.SignInAs(_world.Alice);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(sessionId, null, CancellationToken.None);

        var briefing = await _world.Papers().GetBriefingAsync(sessionId, CancellationToken.None);

        Assert.True(started.Succeeded, started.Error);
        Assert.Equal(AttemptStatus.InProgress, briefing!.AttemptStatus);
    }

    [Fact]
    public async Task GetBriefingAsync_StudentNotEnrolled_ReturnsNothing()
    {
        var (_, sessionId) = await _world.AddPublishedExamAsync(QuestionType.MultipleChoice);
        _world.SignInAs(_world.Carol);

        Assert.Null(await _world.Papers().GetBriefingAsync(sessionId, CancellationToken.None));
    }

    public void Dispose() => _world.Dispose();
}
