using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.QuestionBank;

namespace AucaExamPortal.UnitTests.Exams;

public sealed class PaperOrderTests : IDisposable
{
    private readonly TestWorld _world = new();

    [Fact]
    public async Task GetOrCreateAsync_LowLevel_KeepsTheLecturersOrderForQuestionsAndOptions()
    {
        var (_, sessionId) = await _world.AddPublishedExamAsync(QuestionType.MultipleChoice, QuestionType.TrueFalse, QuestionType.Essay, QuestionType.Numeric);
        _world.Clock.Now = TestWorld.Today.AddHours(1);
        _world.SignInAs(_world.Alice);

        var paper = (await _world.Papers().GetOrCreateAsync(sessionId, CancellationToken.None)).Value;

        var questions = paper.Sections.Single().Questions;
        Assert.Equal([QuestionType.MultipleChoice, QuestionType.TrueFalse, QuestionType.Essay, QuestionType.Numeric], questions.Select(q => q.Type));
        Assert.Equal(["Atomicity", "Latency"], questions[0].Options.Select(o => o.Text));
    }

    [Fact]
    public async Task GetOrCreateAsync_HighLevel_DrawsTheSameQuestionsInAnyOrder()
    {
        var (_, sessionId) = await _world.AddPublishedExamAsync(QuestionType.MultipleChoice, QuestionType.TrueFalse, QuestionType.Essay, QuestionType.Numeric);
        _world.Database.Context.ExamIntegrityPolicies.Add(ExamIntegrityPolicy.CreateHigh(sessionId));
        await _world.Database.Context.SaveChangesAsync();
        _world.Clock.Now = TestWorld.Today.AddHours(1);
        _world.SignInAs(_world.Alice);

        var paper = (await _world.Papers().GetOrCreateAsync(sessionId, CancellationToken.None)).Value;

        Assert.Equal(4, paper.Sections.Single().Questions.Count);
        Assert.Equal(4, paper.Sections.Single().Questions.Select(q => q.Type).Distinct().Count());
    }

    public void Dispose() => _world.Dispose();
}
