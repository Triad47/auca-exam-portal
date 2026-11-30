using AucaExamPortal.Application.Results;
using AucaExamPortal.Domain.Results;
using AucaExamPortal.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.Results;

public sealed class AppealAndTranscriptTests : IDisposable
{
    private readonly TestWorld _world = new();
    private readonly ExamSession _session;

    public AppealAndTranscriptTests()
    {
        _session = _world.AddSession(_world.Programming, TestWorld.Today.AddDays(-3), 120, _world.HallA);
    }

    [Fact]
    public async Task SubmitAsync_ResultNotPublished_IsRefused()
    {
        await RecordMarks(publish: false);
        _world.SignInAs(_world.Alice);

        var submitted = await _world.Appeals().SubmitAsync(_session.Id, "Question 4 was marked wrong.", CancellationToken.None);

        Assert.False(submitted.Succeeded);
    }

    [Fact]
    public async Task SubmitAsync_SecondOpenAppeal_IsRefused()
    {
        await RecordMarks(publish: true);
        _world.SignInAs(_world.Alice);
        await _world.Appeals().SubmitAsync(_session.Id, "Question 4 was marked wrong.", CancellationToken.None);

        var second = await _world.Appeals().SubmitAsync(_session.Id, "Also question 5.", CancellationToken.None);

        Assert.False(second.Succeeded);
        Assert.Contains("already have an open appeal", second.Error);
    }

    [Fact]
    public async Task DecideAsync_Upheld_RecordsTheCorrectedMarkAndKeepsTheChainIntact()
    {
        var appealId = await PublishAndAppealAsAlice();
        _world.SignInAs(_world.Officer);

        var decided = await _world.Appeals().DecideAsync(
            new DecideAppealRequest(appealId, true, "Question 4 deserved full marks.", 80), CancellationToken.None);

        Assert.True(decided.Succeeded, decided.Error);
        var context = _world.Database.CreateContext();
        var latest = await context.ResultEntries.Where(r => r.StudentId == _world.Alice.Id).OrderByDescending(r => r.Id).FirstAsync();
        Assert.Equal(80m, latest.Score);
        Assert.Equal($"Corrected after appeal #{appealId}", latest.Reason);
        Assert.Equal(AppealStatus.Upheld, (await context.Appeals.SingleAsync()).Status);
        Assert.True((await _world.Results().VerifyChainAsync(CancellationToken.None)).IsIntact);
    }

    [Fact]
    public async Task DecideAsync_UpheldWithoutANewScore_ChangesNothing()
    {
        var appealId = await PublishAndAppealAsAlice();
        _world.SignInAs(_world.Officer);

        var decided = await _world.Appeals().DecideAsync(new DecideAppealRequest(appealId, true, "Agreed.", null), CancellationToken.None);

        Assert.False(decided.Succeeded);
        var context = _world.Database.CreateContext();
        Assert.Equal(AppealStatus.Open, (await context.Appeals.SingleAsync()).Status);
        Assert.Equal(2, await context.ResultEntries.CountAsync());
    }

    [Fact]
    public async Task IssueForCurrentStudentAsync_NoPublishedResults_IsRefused()
    {
        await RecordMarks(publish: false);
        _world.SignInAs(_world.Alice);

        var issued = await _world.Transcripts().IssueForCurrentStudentAsync(CancellationToken.None);

        Assert.False(issued.Succeeded);
    }

    [Fact]
    public async Task VerifyAsync_UnchangedTranscript_IsGenuineEvenWithLowercaseAndSpaces()
    {
        var code = await IssueAlicesTranscript();

        var verification = await _world.Transcripts().VerifyAsync($" {code[..6].ToLowerInvariant()} {code[6..]} ", CancellationToken.None);

        Assert.Equal(TranscriptVerdict.Genuine, verification.Verdict);
        Assert.Equal("SENG 2111", Assert.Single(verification.Transcript!.Lines).CourseCode);
    }

    [Fact]
    public async Task VerifyAsync_ResultCorrectedAfterIssue_SaysTheTranscriptIsOutOfDate()
    {
        var code = await IssueAlicesTranscript();
        _world.SignInAs(_world.Officer);
        await _world.Results().RecordAsync(new RecordResultRequest(_session.Id, _world.Alice.Id, 90, 100, "Remarked"), CancellationToken.None);

        var verification = await _world.Transcripts().VerifyAsync(code, CancellationToken.None);

        Assert.Equal(TranscriptVerdict.ChangedSinceIssue, verification.Verdict);
    }

    [Fact]
    public async Task VerifyAsync_ResultTamperedInTheDatabase_IsReported()
    {
        var code = await IssueAlicesTranscript();
        await _world.Database.Context.Database.ExecuteSqlRawAsync("UPDATE ResultEntries SET Score = 99");

        var verification = await _world.Transcripts().VerifyAsync(code, CancellationToken.None);

        Assert.Equal(TranscriptVerdict.RecordsTampered, verification.Verdict);
    }

    [Fact]
    public async Task VerifyAsync_UnknownCode_IsNotFound()
    {
        var verification = await _world.Transcripts().VerifyAsync("AAAAAAAAAAAA", CancellationToken.None);

        Assert.Equal(TranscriptVerdict.NotFound, verification.Verdict);
    }

    [Fact]
    public async Task GetForCurrentStudentAsync_AnotherStudentsTranscript_ReturnsNothing()
    {
        await IssueAlicesTranscript();
        var transcriptId = await _world.Database.CreateContext().Transcripts.Select(t => t.Id).SingleAsync();
        _world.SignInAs(_world.Bob);

        var transcript = await _world.Transcripts().GetForCurrentStudentAsync(transcriptId, CancellationToken.None);

        Assert.Null(transcript);
    }

    [Fact]
    public async Task SubmitAsync_AfterTwoDecidedAppeals_IsRefused()
    {
        await RecordMarks(publish: true);
        for (var i = 0; i < AppealService.MaxAppealsPerExam; i++)
        {
            var earlier = new Appeal(_session.Id, _world.Alice.Id, "Question 4 was marked wrong.", _world.Clock.GetUtcNow());
            earlier.Decide(false, "The mark stands.", _world.Officer.Id, _world.Clock.GetUtcNow());
            _world.Database.Context.Appeals.Add(earlier);
        }
        await _world.Database.Context.SaveChangesAsync();
        _world.SignInAs(_world.Alice);

        var third = await _world.Appeals().SubmitAsync(_session.Id, "Please look again.", CancellationToken.None);

        Assert.False(third.Succeeded);
        Assert.Contains("already appealed this exam", third.Error);
    }

    public void Dispose() => _world.Dispose();

    private async Task RecordMarks(bool publish)
    {
        _world.SignInAs(_world.Lecturer);
        await _world.Results().RecordAsync(new RecordResultRequest(_session.Id, _world.Alice.Id, 64, 100, "Graded"), CancellationToken.None);
        await _world.Results().RecordAsync(new RecordResultRequest(_session.Id, _world.Bob.Id, 71, 100, "Graded"), CancellationToken.None);
        if (publish)
        {
            _world.SignInAs(_world.Officer);
            await _world.Results().PublishAsync(_session.Id, CancellationToken.None);
        }
    }

    private async Task<int> PublishAndAppealAsAlice()
    {
        await RecordMarks(publish: true);
        _world.SignInAs(_world.Alice);
        await _world.Appeals().SubmitAsync(_session.Id, "Question 4 was marked wrong.", CancellationToken.None);
        return await _world.Database.CreateContext().Appeals.Select(a => a.Id).SingleAsync();
    }

    private async Task<string> IssueAlicesTranscript()
    {
        await RecordMarks(publish: true);
        _world.SignInAs(_world.Alice);
        var issued = await _world.Transcripts().IssueForCurrentStudentAsync(CancellationToken.None);
        Assert.True(issued.Succeeded, issued.Error);
        return await _world.Database.CreateContext().Transcripts.Select(t => t.VerificationCode).SingleAsync();
    }
}
