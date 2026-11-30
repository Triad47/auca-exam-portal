using System.Text.Json;
using AucaExamPortal.Application.Exams;
using AucaExamPortal.Domain.QuestionBank;
using AucaExamPortal.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.Exams;

public sealed class ExamPaperServiceTests : IDisposable
{
    private readonly TestWorld _world = new();

    [Fact]
    public async Task GetOrCreateAsync_Retry_ReturnsSamePaperWithoutAnswerKeys()
    {
        var exam = await _world.AddPublishedExamAsync(Enum.GetValues<QuestionType>());
        _world.Clock.Now = TestWorld.Today.AddHours(1);
        _world.SignInAs(_world.Alice);
        var first = await _world.Papers().GetOrCreateAsync(exam.SessionId, CancellationToken.None);
        var retry = await _world.Papers().GetOrCreateAsync(exam.SessionId, CancellationToken.None);
        Assert.True(first.Succeeded, first.Error);
        Assert.Equal(JsonSerializer.Serialize(first.Value), JsonSerializer.Serialize(retry.Value));
        var json = JsonSerializer.Serialize(first.Value);
        foreach (var field in new[] { "IsCorrect", "AcceptedAnswers", "NumericAnswer", "NumericTolerance", "TrueFalseAnswer", "MarkingGuidance", "Rubric" })
        {
            Assert.DoesNotContain(field, json);
        }

        Assert.Equal(7, first.Value.Sections.Single().Questions.Count);
        _world.SignInAs(_world.Bob);
        var bobs = await _world.Papers().GetOrCreateAsync(exam.SessionId, CancellationToken.None);
        Assert.NotEqual(first.Value.Id, bobs.Value.Id);
        Assert.DoesNotContain(bobs.Value.Sections.Single().Questions.Select(q => q.Id), id => first.Value.Sections.Single().Questions.Any(q => q.Id == id));
        Assert.Equal(2, await _world.Database.Context.ExamPapers.CountAsync());
    }

    [Fact]
    public async Task GetOrCreateAsync_UnenrolledStudent_IsRejected()
    {
        var exam = await _world.AddPublishedExamAsync(QuestionType.Numeric);
        _world.Clock.Now = TestWorld.Today.AddHours(1);
        _world.SignInAs(_world.Carol);
        Assert.False((await _world.Papers().GetOrCreateAsync(exam.SessionId, CancellationToken.None)).Succeeded);
    }

    [Fact]
    public async Task GetOrCreateAsync_SessionBoundaries_UsesPersonalEndTime()
    {
        var exam = await _world.AddPublishedExamAsync(QuestionType.Numeric);
        _world.SignInAs(_world.Alice);
        Assert.False((await _world.Papers().GetOrCreateAsync(exam.SessionId, CancellationToken.None)).Succeeded);
        _world.Clock.Now = TestWorld.Today.AddHours(1);
        Assert.True((await _world.Papers().GetOrCreateAsync(exam.SessionId, CancellationToken.None)).Succeeded);
        _world.Clock.Now = TestWorld.Today.AddHours(2);
        Assert.False((await _world.Papers().GetOrCreateAsync(exam.SessionId, CancellationToken.None)).Succeeded);
        _world.Database.Context.Accommodations.Add(new Accommodation(_world.Alice.Id, 50, "Extra time"));
        await _world.Database.Context.SaveChangesAsync();
        Assert.True((await _world.Papers().GetOrCreateAsync(exam.SessionId, CancellationToken.None)).Succeeded);
        _world.Clock.Now = TestWorld.Today.AddMinutes(150);
        Assert.False((await _world.Papers().GetOrCreateAsync(exam.SessionId, CancellationToken.None)).Succeeded);
    }

    public void Dispose() => _world.Dispose();

    [Fact]
    public async Task GetOrCreateAsync_RandomRule_UsesFrozenPoolWithoutDuplicateQuestions()
    {
        _world.Programming.AssignLecturer(_world.Lecturer.Id);
        await _world.Database.Context.SaveChangesAsync();
        _world.SignInAs(_world.Lecturer);
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(1), 60, _world.HallA);
        var examId = (await _world.Exams().CreateAsync(session.Id, "Random paper", CancellationToken.None)).Value;
        await _world.Exams().AddSectionAsync(examId, "Questions", CancellationToken.None);
        var sectionId = (await _world.Exams().GetAsync(examId, CancellationToken.None))!.Sections.Single().Id;
        var ids = new List<int>();
        var request = QuestionBank.QuestionBankServiceTests.Request(_world.Programming.Id);
        for (var i = 0; i < 3; i++)
        {
            var id = (await _world.Questions().CreateAsync(request, CancellationToken.None)).Value;
            ids.Add(id);
            await _world.Questions().SubmitAsync(id, CancellationToken.None);
            _world.SignInAs(_world.Moderator);
            await _world.Moderation().DecideAsync(id, true, null, CancellationToken.None);
            _world.SignInAs(_world.Lecturer);
        }

        await _world.Exams().AddQuestionAsync(examId, sectionId, ids[0], CancellationToken.None);
        await _world.Exams().AddRuleAsync(examId, sectionId, new("Transactions", QuestionDifficulty.Medium, 2, 4m, null), CancellationToken.None);
        Assert.True((await _world.Exams().PublishAsync(examId, CancellationToken.None)).Succeeded);
        await _world.Questions().UpdateAsync(ids[1], request with { Text = "Changed after publication" }, CancellationToken.None);
        _world.Clock.Now = TestWorld.Today.AddHours(1);
        _world.SignInAs(_world.Alice);
        var paper = (await _world.Papers().GetOrCreateAsync(session.Id, CancellationToken.None)).Value;
        Assert.Equal(3, paper.Sections.Single().Questions.Count);
        using var verification = _world.Database.CreateContext();
        var saved = await verification.ExamPapers.SingleAsync();
        var snapshot = JsonSerializer.Deserialize<PaperSnapshot>(saved.SnapshotJson)!;
        Assert.Equal(3, snapshot.Sections.Single().Questions.Select(q => q.SourceQuestionId).Distinct().Count());
        Assert.DoesNotContain("Changed after publication", saved.SnapshotJson);
        Assert.Equal(12m, paper.Sections.Single().Questions.Sum(q => q.Marks));
    }
}
