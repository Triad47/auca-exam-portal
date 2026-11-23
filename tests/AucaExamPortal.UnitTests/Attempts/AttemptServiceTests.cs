using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.Attempts;

public sealed class AttemptServiceTests : IDisposable
{
    private static readonly DateTimeOffset NineAm = TestWorld.Today.AddDays(7).AddHours(3);

    private readonly TestWorld _world = new();

    public AttemptServiceTests() => _world.SignInAs(_world.Alice);

    [Fact]
    public async Task StartOrResumeAttemptAsync_EnrolledStudentDuringSession_CreatesInProgressAttempt()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(15);

        var outcome = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        Assert.True(outcome.Succeeded, outcome.Error);
        Assert.Equal(AttemptStatus.InProgress, outcome.Value.Status);
        Assert.Equal(session.Id, outcome.Value.ExamSessionId);
        Assert.False(string.IsNullOrWhiteSpace(outcome.Value.SessionToken));
        Assert.Equal(NineAm, outcome.Value.StartsAt);
        Assert.Equal(NineAm.AddMinutes(120), outcome.Value.EndsAt);

        var attemptInDb = await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == outcome.Value.AttemptId);
        Assert.Equal(_world.Alice.Id, attemptInDb.StudentId);
        Assert.Equal("10.0.0.1", attemptInDb.IpAddress);
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_NotEnrolledStudent_ReturnsFailure()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(15);
        _world.SignInAs(_world.Carol); // Carol is only enrolled in Databases, not Programming.

        var outcome = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.2", CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Contains("not enrolled in the course", outcome.Error);
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_BeforeSessionStart_ReturnsFailure()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(-10);

        var outcome = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Contains("has not started yet", outcome.Error);
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_AfterSessionEndWithoutAccommodation_ReturnsFailure()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(121);

        var outcome = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Contains("session has ended", outcome.Error);
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_AfterStandardEndButWithinAccommodation_Succeeds()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Database.Context.Accommodations.Add(new Accommodation(_world.Alice.Id, 50, "Extra time"));
        _world.Database.Context.SaveChanges();

        // 120 mins + 50% = 180 mins (ends at 12:00). At 11:30 (150 mins), student can still resume/start.
        _world.Clock.Now = NineAm.AddMinutes(150);

        var outcome = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        Assert.True(outcome.Succeeded, outcome.Error);
        Assert.Equal(NineAm.AddMinutes(180), outcome.Value.EndsAt);
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_AlreadySubmitted_ReturnsFailure()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);

        var firstStart = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);
        var attempt = await _world.Database.Context.Attempts.FindAsync(firstStart.Value.AttemptId);
        attempt!.Submit("RECEIPT-001", NineAm.AddMinutes(60));
        await _world.Database.Context.SaveChangesAsync();

        var secondStart = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        Assert.False(secondStart.Succeeded);
        Assert.Contains("already submitted", secondStart.Error);
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_SecondDeviceStarts_ReplacesSessionTokenAndInvalidatesFirstDevice()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);

        var deviceOne = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);
        var deviceTwo = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.2", CancellationToken.None);

        Assert.NotEqual(deviceOne.Value.SessionToken, deviceTwo.Value.SessionToken);
        Assert.Equal(deviceOne.Value.AttemptId, deviceTwo.Value.AttemptId);

        var accessFromDeviceOne = await _world.Attempts().GetAttemptForStudentAsync(
            deviceOne.Value.AttemptId, deviceOne.Value.SessionToken, CancellationToken.None);
        Assert.True(accessFromDeviceOne.Succeeded);
        Assert.False(accessFromDeviceOne.Value.IsActiveSession);

        var accessFromDeviceTwo = await _world.Attempts().GetAttemptForStudentAsync(
            deviceTwo.Value.AttemptId, deviceTwo.Value.SessionToken, CancellationToken.None);
        Assert.True(accessFromDeviceTwo.Succeeded);
        Assert.True(accessFromDeviceTwo.Value.IsActiveSession);
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_StartingNewExam_EndsAnyOtherActiveAttemptForStudent()
    {
        var sessionOne = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        var sessionTwo = _world.AddSession(_world.Databases, NineAm, 120, _world.SmallRoom);
        _world.Clock.Now = NineAm.AddMinutes(5);

        var startOne = await _world.Attempts().StartOrResumeAttemptAsync(sessionOne.Id, "10.0.0.1", CancellationToken.None);
        Assert.True(startOne.Succeeded);

        var startTwo = await _world.Attempts().StartOrResumeAttemptAsync(sessionTwo.Id, "10.0.0.1", CancellationToken.None);
        Assert.True(startTwo.Succeeded);

        var attemptOne = await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == startOne.Value.AttemptId);
        var attemptTwo = await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == startTwo.Value.AttemptId);

        Assert.Equal(AttemptStatus.EndedByNewSession, attemptOne.Status);
        Assert.Equal(AttemptStatus.InProgress, attemptTwo.Status);
    }

    [Fact]
    public async Task GetAttemptForStudentAsync_AnotherStudentAccessesAttempt_ReturnsFailure()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var outcome = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        _world.SignInAs(_world.Bob);
        var unauthorizedAccess = await _world.Attempts().GetAttemptForStudentAsync(
            outcome.Value.AttemptId, outcome.Value.SessionToken, CancellationToken.None);

        Assert.False(unauthorizedAccess.Succeeded);
        Assert.Contains("only access your own exam attempts", unauthorizedAccess.Error);
    }

    [Fact]
    public async Task GetAttemptForStudentAsync_NonExistentAttempt_ReturnsFailure()
    {
        var result = await _world.Attempts().GetAttemptForStudentAsync(99999, "token-xyz", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains("was not found", result.Error);
    }

    public void Dispose() => _world.Dispose();
}
