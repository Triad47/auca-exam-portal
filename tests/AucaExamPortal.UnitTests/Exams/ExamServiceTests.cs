using AucaExamPortal.Application.Exams;
using AucaExamPortal.Domain.QuestionBank;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.Exams;

public sealed class ExamServiceTests : IDisposable
{
    private readonly TestWorld _world = new();

    public ExamServiceTests()
    {
        _world.Programming.AssignLecturer(_world.Lecturer.Id);
        _world.Database.Context.SaveChanges();
        _world.SignInAs(_world.Lecturer);
    }

    [Fact]
    public async Task CreateAsync_UnassignedSession_IsRejected()
    {
        var session = _world.AddSession(_world.Databases, TestWorld.Today.AddHours(1), 60, _world.HallA);
        Assert.False((await _world.Exams().CreateAsync(session.Id, "Exam", CancellationToken.None)).Succeeded);
    }

    [Fact]
    public async Task CreateAsync_SessionAlreadyLinked_IsRejected()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(1), 60, _world.HallA);
        Assert.True((await _world.Exams().CreateAsync(session.Id, "Exam", CancellationToken.None)).Succeeded);
        Assert.False((await _world.Exams().CreateAsync(session.Id, "Duplicate", CancellationToken.None)).Succeeded);
        Assert.Single((await _world.Exams().ListAsync(1, CancellationToken.None)).Items);
    }

    [Fact]
    public async Task PublishAsync_InsufficientApprovedPool_IsRejectedThenFreezesContent()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(1), 60, _world.HallA);
        var examId = (await _world.Exams().CreateAsync(session.Id, "Exam", CancellationToken.None)).Value;
        await _world.Exams().AddSectionAsync(examId, "Questions", CancellationToken.None);
        var sectionId = (await _world.Exams().GetAsync(examId, CancellationToken.None))!.Sections.Single().Id;
        var rule = new SelectionRuleRequest("Transactions", QuestionDifficulty.Medium, 1, 4m, null);
        Assert.True((await _world.Exams().AddRuleAsync(examId, sectionId, rule, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Exams().PublishAsync(examId, CancellationToken.None)).Succeeded);
        var request = QuestionBank.QuestionBankServiceTests.Request(_world.Programming.Id);
        var questionId = (await _world.Questions().CreateAsync(request, CancellationToken.None)).Value;
        Assert.False((await _world.Exams().AddQuestionAsync(examId, sectionId, questionId, CancellationToken.None)).Succeeded);
        await _world.Questions().SubmitAsync(questionId, CancellationToken.None);
        _world.SignInAs(_world.Moderator);
        await _world.Moderation().DecideAsync(questionId, true, null, CancellationToken.None);
        _world.SignInAs(_world.Lecturer);
        Assert.True((await _world.Exams().PublishAsync(examId, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Exams().AddSectionAsync(examId, "Extra", CancellationToken.None)).Succeeded);
        Assert.False((await _world.Exams().PublishAsync(examId, CancellationToken.None)).Succeeded);
        Assert.True((await _world.Questions().UpdateAsync(questionId, request with { Text = "Revised text" }, CancellationToken.None)).Succeeded);
        using var verification = _world.Database.CreateContext();
        var saved = await verification.Exams.SingleAsync();
        Assert.Contains("Choose the transaction property.", saved.PublishedContentJson);
        Assert.DoesNotContain("Revised text", saved.PublishedContentJson);
        Assert.Single(await verification.AuditEntries.Where(a => a.Action == "ExamPublished").ToListAsync());
    }

    [Fact]
    public async Task ExamMethods_OtherLecturer_CannotReadOrChangeExam()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(1), 60, _world.HallA);
        var examId = (await _world.Exams().CreateAsync(session.Id, "Exam", CancellationToken.None)).Value;
        await _world.Exams().AddSectionAsync(examId, "Section", CancellationToken.None);
        var sectionId = (await _world.Exams().GetAsync(examId, CancellationToken.None))!.Sections.Single().Id;
        _world.SignInAs(_world.OtherLecturer);
        Assert.Null(await _world.Exams().GetAsync(examId, CancellationToken.None));
        Assert.False((await _world.Exams().ListQuestionsAsync(examId, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Exams().AddSectionAsync(examId, "Stolen", CancellationToken.None)).Succeeded);
        Assert.False((await _world.Exams().AddRuleAsync(examId, sectionId, new("Transactions", QuestionDifficulty.Medium, 1, 4m, null), CancellationToken.None)).Succeeded);
        Assert.False((await _world.Exams().AddQuestionAsync(examId, sectionId, 1, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Exams().RemoveAsync(examId, sectionId, "section", sectionId, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Exams().PublishAsync(examId, CancellationToken.None)).Succeeded);
        Assert.Empty((await _world.Exams().ListAsync(1, CancellationToken.None)).Items);
    }

    [Fact]
    public async Task RemoveAsync_OwnDraft_RemovesOnlyRequestedEntry()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(1), 60, _world.HallA);
        var examId = (await _world.Exams().CreateAsync(session.Id, "Exam", CancellationToken.None)).Value;
        await _world.Exams().AddSectionAsync(examId, "Section", CancellationToken.None);
        var sectionId = (await _world.Exams().GetAsync(examId, CancellationToken.None))!.Sections.Single().Id;
        await _world.Exams().AddRuleAsync(examId, sectionId, new("Transactions", QuestionDifficulty.Medium, 1, 4m, null), CancellationToken.None);
        var ruleId = (await _world.Exams().GetAsync(examId, CancellationToken.None))!.Sections.Single().Rules.Single().Id;
        Assert.True((await _world.Exams().RemoveAsync(examId, sectionId, "rule", ruleId, CancellationToken.None)).Succeeded);
        Assert.Empty((await _world.Exams().GetAsync(examId, CancellationToken.None))!.Sections.Single().Rules);
    }

    [Fact]
    public async Task UnpublishAsync_BeforeSessionStarts_ReturnsExamToDraftAndAfterStartIsRejected()
    {
        var (examId, sessionId) = await _world.AddPublishedExamAsync(QuestionType.MultipleChoice);

        Assert.True((await _world.Exams().UnpublishAsync(examId, CancellationToken.None)).Succeeded);
        Assert.Null((await _world.Exams().GetAsync(examId, CancellationToken.None))!.PublishedAt);
        Assert.True((await _world.Exams().PublishAsync(examId, CancellationToken.None)).Succeeded);

        _world.Clock.Now = TestWorld.Today.AddHours(1);
        Assert.False((await _world.Exams().UnpublishAsync(examId, CancellationToken.None)).Succeeded);
        Assert.NotNull((await _world.Exams().GetAsync(examId, CancellationToken.None))!.PublishedAt);
        Assert.Equal(sessionId, (await _world.Exams().GetAsync(examId, CancellationToken.None))!.ExamSessionId);
    }

    public void Dispose() => _world.Dispose();
}
