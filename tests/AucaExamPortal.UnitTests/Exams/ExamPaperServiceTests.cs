using AucaExamPortal.Application.Exams;

namespace AucaExamPortal.UnitTests.Exams;

public sealed class ExamPaperServiceTests : IDisposable
{
    private readonly TestWorld _world = new();

    [Fact]
    public async Task GetPaperForSessionAsync_ExistingSession_ReturnsPaperWithQuestions()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddDays(1), 120, _world.HallA);
        var service = new FakeExamPaperService(_world.Database.Context);

        var paper = await service.GetPaperForSessionAsync(session.Id, CancellationToken.None);

        Assert.NotNull(paper);
        Assert.Equal(session.Id, paper.ExamSessionId);
        Assert.Equal(4, paper.Questions.Count);
        Assert.Equal(30, paper.TotalMarks);
        Assert.Equal(QuestionType.MultipleChoice, paper.Questions[0].Type);
        Assert.Equal(4, paper.Questions[0].Choices.Count);
    }

    [Fact]
    public async Task GetPaperForSessionAsync_NonExistentSession_ReturnsNull()
    {
        var service = new FakeExamPaperService(_world.Database.Context);

        var paper = await service.GetPaperForSessionAsync(99999, CancellationToken.None);

        Assert.Null(paper);
    }

    public void Dispose() => _world.Dispose();
}
