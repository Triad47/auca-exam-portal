using AucaExamPortal.Application.Results;
using AucaExamPortal.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.Results;

public sealed class ResultServiceTests : IDisposable
{
    private readonly TestWorld _world = new();
    private readonly ExamSession _session;

    public ResultServiceTests()
    {
        _session = _world.AddSession(_world.Programming, TestWorld.Today.AddDays(-3), 120, _world.HallA);
        _world.SignInAs(_world.Lecturer);
    }

    [Fact]
    public async Task RecordAsync_StudentNotInTheCourse_IsRejected()
    {
        var recorded = await Record(_world.Carol.Id, 50);

        Assert.False(recorded.Succeeded);
        Assert.Equal(0, await _world.Database.CreateContext().ResultEntries.CountAsync());
    }

    [Fact]
    public async Task RecordAsync_ScoreAboveMaximum_IsRejected()
    {
        var recorded = await Record(_world.Alice.Id, 101);

        Assert.False(recorded.Succeeded);
    }

    [Fact]
    public async Task VerifyChainAsync_UntouchedResults_ReportsIntact()
    {
        await Record(_world.Alice.Id, 72);
        await Record(_world.Bob.Id, 58);
        await Record(_world.Alice.Id, 75, "Remarked");

        var status = await _world.Results().VerifyChainAsync(CancellationToken.None);

        Assert.True(status.IsIntact);
        Assert.Equal(3, status.EntryCount);
    }

    [Fact]
    public async Task VerifyChainAsync_ScoreEditedDirectlyInTheDatabase_PointsAtTheEditedEntry()
    {
        await Record(_world.Alice.Id, 72);
        var bobsEntry = (await Record(_world.Bob.Id, 58)).Value;
        await Record(_world.Alice.Id, 75, "Remarked");

        await _world.Database.Context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE ResultEntries SET Score = 98 WHERE Id = {bobsEntry}");

        var status = await _world.Results().VerifyChainAsync(CancellationToken.None);
        Assert.Equal(bobsEntry, status.FirstBrokenEntryId);
    }

    [Fact]
    public async Task VerifyChainAsync_EntryDeletedFromTheMiddle_IsDetected()
    {
        await Record(_world.Alice.Id, 72);
        var bobsEntry = (await Record(_world.Bob.Id, 58)).Value;
        var lastEntry = (await Record(_world.Alice.Id, 75, "Remarked")).Value;

        await _world.Database.Context.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM ResultEntries WHERE Id = {bobsEntry}");

        var status = await _world.Results().VerifyChainAsync(CancellationToken.None);
        Assert.Equal(lastEntry, status.FirstBrokenEntryId);
    }

    [Fact]
    public async Task GetSessionResultsAsync_Corrected_ShowsTheLatestMarkAndCountsTheRevision()
    {
        await Record(_world.Alice.Id, 72);
        await Record(_world.Alice.Id, 81, "Remarked");

        var results = await _world.Results().GetSessionResultsAsync(_session.Id, CancellationToken.None);

        var alice = results!.Rows.Single(r => r.StudentId == _world.Alice.Id);
        Assert.Equal(81m, alice.Score);
        Assert.Equal("A", alice.Grade);
        Assert.Equal(1, alice.Revisions);
    }

    [Fact]
    public async Task PublishAsync_StudentWithoutAResult_PublishesTheRestAndEmailsOnlyThem()
    {
        await Record(_world.Alice.Id, 72);
        _world.SignInAs(_world.Officer);

        var published = await _world.Results().PublishAsync(_session.Id, CancellationToken.None);
        _world.SignInAs(_world.Bob);
        var bobsResults = await _world.Results().ListPublishedForCurrentStudentAsync(CancellationToken.None);

        Assert.True(published.Succeeded, published.Error);
        Assert.Empty(bobsResults);
        Assert.Equal(1, await _world.Database.CreateContext().EmailMessages.CountAsync());
    }

    [Fact]
    public async Task PublishAsync_NoMarksAtAll_IsRefused()
    {
        _world.SignInAs(_world.Officer);

        var published = await _world.Results().PublishAsync(_session.Id, CancellationToken.None);

        Assert.False(published.Succeeded);
    }

    [Fact]
    public async Task GetSessionResultsAsync_StudentsWithoutMarks_SayWhy()
    {
        _world.Database.Context.AttendanceRecords.Add(new Domain.Integrity.AttendanceRecord(
            _session.Id, _world.Bob.Id, Domain.Integrity.AttendanceStatus.Absent, _world.Officer.Id, TestWorld.Today));
        await _world.Database.Context.SaveChangesAsync();
        _world.SignInAs(_world.Officer);

        var results = await _world.Results().GetSessionResultsAsync(_session.Id, CancellationToken.None);

        Assert.Equal(MissingMarkReason.NotOpened, results!.Rows.Single(r => r.StudentId == _world.Alice.Id).Missing);
        Assert.Equal(MissingMarkReason.Absent, results.Rows.Single(r => r.StudentId == _world.Bob.Id).Missing);
    }

    [Fact]
    public async Task ListPublishedForCurrentStudentAsync_BeforePublishing_ShowsNothing()
    {
        await Record(_world.Alice.Id, 72);
        _world.SignInAs(_world.Alice);

        var results = await _world.Results().ListPublishedForCurrentStudentAsync(CancellationToken.None);

        Assert.Empty(results);
    }

    [Fact]
    public async Task PublishAsync_EveryoneGraded_StudentsSeeOnlyTheirOwnResultAndAreEmailed()
    {
        await Record(_world.Alice.Id, 72);
        await Record(_world.Bob.Id, 45);
        _world.SignInAs(_world.Officer);

        var published = await _world.Results().PublishAsync(_session.Id, CancellationToken.None);
        _world.SignInAs(_world.Bob);
        var bobsResults = await _world.Results().ListPublishedForCurrentStudentAsync(CancellationToken.None);

        Assert.True(published.Succeeded, published.Error);
        var result = Assert.Single(bobsResults);
        Assert.Equal(45m, result.Score);
        Assert.Equal("Fail", result.Grade);
        Assert.Equal(2, await _world.Database.CreateContext().EmailMessages.CountAsync());
    }

    [Fact]
    public async Task PublishAsync_WhileTheExamIsStillRunning_IsRefused()
    {
        var running = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(-1), 120, _world.HallA);
        _world.SignInAs(_world.Lecturer);
        await _world.Results().RecordAsync(new RecordResultRequest(running.Id, _world.Alice.Id, 70, 100, "Graded"), CancellationToken.None);
        _world.SignInAs(_world.Officer);

        var published = await _world.Results().PublishAsync(running.Id, CancellationToken.None);

        Assert.False(published.Succeeded);
        Assert.Contains("still running", published.Error);
    }

    public void Dispose() => _world.Dispose();

    private Task<Application.Result<long>> Record(string studentId, decimal score, string reason = "Graded") =>
        _world.Results().RecordAsync(new RecordResultRequest(_session.Id, studentId, score, 100, reason), CancellationToken.None);
}
