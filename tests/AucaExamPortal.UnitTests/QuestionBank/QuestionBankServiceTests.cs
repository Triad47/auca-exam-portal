using AucaExamPortal.Application.QuestionBank;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Domain.QuestionBank;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.QuestionBank;

public sealed class QuestionBankServiceTests : IDisposable
{
    private readonly TestWorld _world = new();

    public QuestionBankServiceTests()
    {
        _world.Programming.AssignLecturer(_world.Lecturer.Id);
        _world.Database.Context.SaveChanges();
        _world.SignInAs(_world.Lecturer);
    }

    public static SaveQuestionRequest Request(int courseId, QuestionType type = QuestionType.MultipleChoice) =>
        new(courseId, "Choose the transaction property.", type, "Transactions", QuestionDifficulty.Medium, 4m,
            [new("Atomicity", true), new("Latency", false)], ["Atomicity"], 4m, 0.1m, true,
            "Award marks for accuracy and explanation.", [new("Accuracy", 2m), new("Explanation", 2m)]);

    [Theory]
    [InlineData(QuestionType.MultipleChoice)]
    [InlineData(QuestionType.MultipleResponse)]
    [InlineData(QuestionType.TrueFalse)]
    [InlineData(QuestionType.FillInTheBlank)]
    [InlineData(QuestionType.Numeric)]
    [InlineData(QuestionType.ShortAnswer)]
    [InlineData(QuestionType.Essay)]
    public async Task CreateAsync_ValidQuestion_SavesDraftWithAudit(QuestionType type)
    {
        var created = await _world.Questions().CreateAsync(Request(_world.Programming.Id, type), CancellationToken.None);

        Assert.True(created.Succeeded, created.Error);
        using var verification = _world.Database.CreateContext();
        var saved = await verification.Questions.SingleAsync();
        Assert.Equal(QuestionStatus.Draft, saved.Status);
        Assert.Equal(_world.Lecturer.Id, saved.CreatedById);
        Assert.Equal(type, saved.Type);
        Assert.Equal("QuestionCreated", (await verification.AuditEntries.SingleAsync()).Action);
    }

    [Fact]
    public async Task CreateAsync_UnassignedCourse_IsRejected()
    {
        var created = await _world.Questions().CreateAsync(Request(_world.Databases.Id), CancellationToken.None);
        Assert.False(created.Succeeded);
        Assert.Empty(await _world.Database.Context.Questions.ToListAsync());
    }

    [Fact]
    public async Task GetAsync_OtherLecturer_CannotReadAnswerKey()
    {
        var id = (await _world.Questions().CreateAsync(Request(_world.Programming.Id), CancellationToken.None)).Value;
        _world.SignInAs(_world.OtherLecturer);
        Assert.Null(await _world.Questions().GetAsync(id, CancellationToken.None));
        Assert.False((await _world.Questions().ListAsync(_world.Programming.Id, 1, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Questions().ListApprovedAsync(_world.Programming.Id, CancellationToken.None)).Succeeded);
    }

    [Fact]
    public async Task UpdateAsync_OtherLecturer_CannotChangeQuestion()
    {
        var request = Request(_world.Programming.Id);
        var id = (await _world.Questions().CreateAsync(request, CancellationToken.None)).Value;
        _world.SignInAs(_world.OtherLecturer);
        Assert.False((await _world.Questions().UpdateAsync(id, request with { Text = "Changed" }, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Questions().SubmitAsync(id, CancellationToken.None)).Succeeded);
        using var verification = _world.Database.CreateContext();
        Assert.Equal(request.Text, (await verification.Questions.SingleAsync()).Text);
    }

    [Fact]
    public async Task UpdateAsync_ApprovedQuestion_ResetsApprovalAndReplacesOptions()
    {
        var request = Request(_world.Programming.Id);
        var id = (await _world.Questions().CreateAsync(request, CancellationToken.None)).Value;
        await _world.Questions().SubmitAsync(id, CancellationToken.None);
        _world.SignInAs(_world.Moderator);
        Assert.True((await _world.Moderation().DecideAsync(id, true, null, CancellationToken.None)).Succeeded);
        _world.SignInAs(_world.Lecturer);

        Assert.True((await _world.Questions().UpdateAsync(id, request with { Options = [new("Durability", true), new("Speed", false)] }, CancellationToken.None)).Succeeded);
        using var verification = _world.Database.CreateContext();
        var saved = await verification.Questions.Include(q => q.Options).SingleAsync();
        Assert.Equal(QuestionStatus.Draft, saved.Status);
        Assert.Equal(2, saved.Options.Count);
        Assert.Contains(saved.Options, o => o.Text == "Durability");
        Assert.DoesNotContain(saved.Options, o => o.Text == "Atomicity");
    }

    [Fact]
    public async Task DecideAsync_SubmittedQuestion_ReturnRequiresCommentThenCanBeResubmitted()
    {
        var id = (await _world.Questions().CreateAsync(Request(_world.Programming.Id), CancellationToken.None)).Value;
        await _world.Questions().SubmitAsync(id, CancellationToken.None);
        _world.SignInAs(_world.Moderator);
        Assert.NotNull(await _world.Moderation().GetAsync(id, CancellationToken.None));
        Assert.Single((await _world.Moderation().ListAsync(1, CancellationToken.None)).Items);
        Assert.False((await _world.Moderation().DecideAsync(id, false, " ", CancellationToken.None)).Succeeded);
        Assert.True((await _world.Moderation().DecideAsync(id, false, "Clarify the wording.", CancellationToken.None)).Succeeded);
        _world.SignInAs(_world.Lecturer);
        Assert.Equal("Clarify the wording.", (await _world.Questions().GetAsync(id, CancellationToken.None))!.ReturnComment);
        Assert.True((await _world.Questions().SubmitAsync(id, CancellationToken.None)).Succeeded);
    }

    [Fact]
    public async Task DecideAsync_LecturerWithoutModeratorRole_IsRejected()
    {
        var id = (await _world.Questions().CreateAsync(Request(_world.Programming.Id), CancellationToken.None)).Value;
        await _world.Questions().SubmitAsync(id, CancellationToken.None);
        Assert.False((await _world.Moderation().DecideAsync(id, true, null, CancellationToken.None)).Succeeded);
        Assert.Null(await _world.Moderation().GetAsync(id, CancellationToken.None));
        Assert.Empty((await _world.Moderation().ListAsync(1, CancellationToken.None)).Items);
    }

    [Fact]
    public async Task DecideAsync_Approval_RecordsModeratorAndCannotBeRepeated()
    {
        var id = (await _world.Questions().CreateAsync(Request(_world.Programming.Id), CancellationToken.None)).Value;
        await _world.Questions().SubmitAsync(id, CancellationToken.None);
        _world.SignInAs(_world.Moderator);
        Assert.True((await _world.Moderation().DecideAsync(id, true, null, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Moderation().DecideAsync(id, true, null, CancellationToken.None)).Succeeded);
        using var verification = _world.Database.CreateContext();
        var approval = await verification.AuditEntries.SingleAsync(a => a.Action == "QuestionApproved");
        Assert.Equal(_world.Moderator.Id, approval.UserId);
        Assert.Equal(TestWorld.Today, approval.OccurredAt);
        _world.SignInAs(_world.Lecturer);
        Assert.Single((await _world.Questions().ListApprovedAsync(_world.Programming.Id, CancellationToken.None)).Value);
    }

    [Fact]
    public async Task CreateAsync_InvalidAnswerKeys_ReturnsErrorsWithoutSaving()
    {
        var request = Request(_world.Programming.Id);
        Assert.False((await _world.Questions().CreateAsync(request with { Options = [new("A", true), new("B", true)] }, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Questions().CreateAsync(request with { Options = [new(" A ", true), new("a", false)] }, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Questions().CreateAsync(request with { Type = QuestionType.Numeric, NumericTolerance = -1m }, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Questions().CreateAsync(request with { Type = QuestionType.ShortAnswer, AcceptedAnswers = [] }, CancellationToken.None)).Succeeded);
        Assert.False((await _world.Questions().CreateAsync(request with { Type = QuestionType.Essay, Rubric = [new("Content", 3m)] }, CancellationToken.None)).Succeeded);
        Assert.Empty(await _world.Database.Context.Questions.ToListAsync());
    }

    public void Dispose() => _world.Dispose();

    [Fact]
    public async Task DecideAsync_ConcurrentReview_ReturnsFailureWithoutSecondApproval()
    {
        var id = (await _world.Questions().CreateAsync(Request(_world.Programming.Id), CancellationToken.None)).Value;
        await _world.Questions().SubmitAsync(id, CancellationToken.None);
        _world.SignInAs(_world.Moderator);
        using var second = _world.Database.CreateContext();
        await second.Questions.SingleAsync(q => q.Id == id);
        var secondService = new QuestionModerationService(second, _world.CurrentUser, new AuditLog(second, _world.CurrentUser, _world.Clock));
        Assert.True((await _world.Moderation().DecideAsync(id, true, null, CancellationToken.None)).Succeeded);
        Assert.False((await secondService.DecideAsync(id, true, null, CancellationToken.None)).Succeeded);
        using var verification = _world.Database.CreateContext();
        Assert.Single(await verification.AuditEntries.Where(a => a.Action == "QuestionApproved").ToListAsync());
    }
}
