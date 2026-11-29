using AucaExamPortal.Application.Attempts;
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

    [Fact]
    public async Task SaveAnswerAsync_ValidActiveSession_SavesAnswerIdempotently()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        var request = new SaveAnswerRequest(started.Value.AttemptId, started.Value.SessionToken, 1, "Option B");
        var saved1 = await _world.Attempts().SaveAnswerAsync(request, CancellationToken.None);
        _world.Clock.Now = NineAm.AddMinutes(11);
        var saved2 = await _world.Attempts().SaveAnswerAsync(request, CancellationToken.None);

        Assert.True(saved1.Succeeded, saved1.Error);
        Assert.True(saved2.Succeeded, saved2.Error);
        Assert.Equal(saved1.Value.SavedAt, saved2.Value.SavedAt);

        var answerInDb = await _world.Database.CreateContext().AttemptAnswers
            .SingleAsync(a => a.AttemptId == started.Value.AttemptId && a.QuestionId == 1);
        Assert.Equal("Option B", answerInDb.AnswerText);
        Assert.Equal(saved1.Value.SavedAt, answerInDb.LastSavedAt);
    }

    [Fact]
    public async Task SaveAnswerAsync_QuestionNotOnPaper_ReturnsFailureWithoutSaving()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        var result = await _world.Attempts().SaveAnswerAsync(
            new SaveAnswerRequest(started.Value.AttemptId, started.Value.SessionToken, 999, "Unexpected answer"),
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains("not part of the exam paper", result.Error);
        Assert.Empty(await _world.Database.CreateContext().AttemptAnswers
            .Where(answer => answer.AttemptId == started.Value.AttemptId)
            .ToListAsync());
    }

    [Fact]
    public async Task SaveAnswerAsync_DifferentSessionToken_FailsWithSessionEndedMessage()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var deviceOne = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);
        var deviceTwo = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.2", CancellationToken.None);

        var oldDeviceSave = await _world.Attempts().SaveAnswerAsync(
            new SaveAnswerRequest(deviceOne.Value.AttemptId, deviceOne.Value.SessionToken, 1, "Option A"),
            CancellationToken.None);

        Assert.False(oldDeviceSave.Succeeded);
        Assert.Contains("opened on another device", oldDeviceSave.Error);

        var newDeviceSave = await _world.Attempts().SaveAnswerAsync(
            new SaveAnswerRequest(deviceTwo.Value.AttemptId, deviceTwo.Value.SessionToken, 1, "Option A"),
            CancellationToken.None);

        Assert.True(newDeviceSave.Succeeded, newDeviceSave.Error);
    }

    [Fact]
    public async Task SaveAnswerAsync_AfterDeadline_RejectsSaveUntilBackgroundSubmission()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        // Move clock beyond 120 minutes.
        _world.Clock.Now = NineAm.AddMinutes(125);

        var expiredSave = await _world.Attempts().SaveAnswerAsync(
            new SaveAnswerRequest(started.Value.AttemptId, started.Value.SessionToken, 1, "Late answer"),
            CancellationToken.None);

        Assert.False(expiredSave.Succeeded);
        Assert.Contains("time has expired", expiredSave.Error);

        var attemptInDb = await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == started.Value.AttemptId);
        Assert.Equal(AttemptStatus.InProgress, attemptInDb.Status);
        Assert.Equal(1, await _world.Attempts().SubmitExpiredAttemptsAsync(CancellationToken.None));

        attemptInDb = await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == started.Value.AttemptId);
        Assert.Equal(AttemptStatus.Submitted, attemptInDb.Status);
        Assert.NotNull(attemptInDb.SubmissionReference);
    }

    [Fact]
    public async Task SaveAnswerAsync_DifferentStudent_FailsOwnership()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        _world.SignInAs(_world.Bob);
        var unauthorizedSave = await _world.Attempts().SaveAnswerAsync(
            new SaveAnswerRequest(started.Value.AttemptId, started.Value.SessionToken, 1, "Option A"),
            CancellationToken.None);

        Assert.False(unauthorizedSave.Succeeded);
        Assert.Contains("only save answers to your own exam attempt", unauthorizedSave.Error);
    }

    [Fact]
    public async Task SubmitAttemptAsync_ValidActiveSession_SubmitsAndReturnsReference()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        _world.Clock.Now = NineAm.AddMinutes(90);
        var submitted = await _world.Attempts().SubmitAttemptAsync(
            new SubmitAttemptRequest(started.Value.AttemptId, started.Value.SessionToken),
            CancellationToken.None);

        Assert.True(submitted.Succeeded, submitted.Error);
        Assert.StartsWith("AUCA-", submitted.Value.SubmissionReference);
        Assert.Equal(NineAm.AddMinutes(90), submitted.Value.SubmittedAt);

        var attemptInDb = await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == started.Value.AttemptId);
        Assert.Equal(AttemptStatus.Submitted, attemptInDb.Status);
        Assert.Equal(submitted.Value.SubmissionReference, attemptInDb.SubmissionReference);
    }

    [Fact]
    public async Task SubmitAttemptAsync_AfterDeadline_RejectsSubmissionForBackgroundProcessing()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 60, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(1);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);
        _world.Clock.Now = NineAm.AddMinutes(60);

        var lateSubmit = await _world.Attempts().SubmitAttemptAsync(
            new SubmitAttemptRequest(started.Value.AttemptId, started.Value.SessionToken),
            CancellationToken.None);

        Assert.False(lateSubmit.Succeeded);
        Assert.Contains("time has expired", lateSubmit.Error);
        Assert.Equal(AttemptStatus.InProgress,
            (await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == started.Value.AttemptId)).Status);
    }

    [Fact]
    public async Task SubmitExpiredAttemptsAsync_UsesAccommodationAndInvigilatorExtensions()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 60, _world.HallA);
        _world.Database.Context.Accommodations.Add(new Accommodation(_world.Alice.Id, 50, "Extra time"));
        _world.Database.Context.SaveChanges();

        _world.Clock.Now = NineAm.AddMinutes(1);
        var aliceStart = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);
        _world.SignInAs(_world.Bob);
        var bobStart = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.2", CancellationToken.None);

        var aliceAttempt = await _world.Database.Context.Attempts.SingleAsync(a => a.Id == aliceStart.Value.AttemptId);
        aliceAttempt.ExtendDuration(10);
        await _world.Database.Context.SaveChangesAsync();

        _world.Clock.Now = NineAm.AddMinutes(60);
        Assert.Equal(1, await _world.Attempts().SubmitExpiredAttemptsAsync(CancellationToken.None));

        var bobAttempt = await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == bobStart.Value.AttemptId);
        Assert.Equal(AttemptStatus.Submitted, bobAttempt.Status);
        Assert.Equal(NineAm.AddMinutes(60), bobAttempt.SubmittedAt);
        Assert.Equal(AttemptStatus.InProgress,
            (await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == aliceStart.Value.AttemptId)).Status);

        _world.Clock.Now = NineAm.AddMinutes(99);
        Assert.Equal(0, await _world.Attempts().SubmitExpiredAttemptsAsync(CancellationToken.None));
        _world.Clock.Now = NineAm.AddMinutes(100);
        Assert.Equal(1, await _world.Attempts().SubmitExpiredAttemptsAsync(CancellationToken.None));

        var expiredAlice = await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == aliceStart.Value.AttemptId);
        Assert.Equal(AttemptStatus.Submitted, expiredAlice.Status);
        Assert.Equal(NineAm.AddMinutes(100), expiredAlice.SubmittedAt);
        Assert.NotNull(expiredAlice.SubmissionReference);
    }

    [Fact]
    public async Task SubmitAttemptAsync_AlreadySubmitted_ReturnsExistingReceipt()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        var firstSubmit = await _world.Attempts().SubmitAttemptAsync(
            new SubmitAttemptRequest(started.Value.AttemptId, started.Value.SessionToken),
            CancellationToken.None);
        var secondSubmit = await _world.Attempts().SubmitAttemptAsync(
            new SubmitAttemptRequest(started.Value.AttemptId, started.Value.SessionToken),
            CancellationToken.None);

        Assert.True(firstSubmit.Succeeded);
        Assert.True(secondSubmit.Succeeded);
        Assert.Equal(firstSubmit.Value.SubmissionReference, secondSubmit.Value.SubmissionReference);
    }

    [Fact]
    public async Task SubmitAttemptAsync_DifferentStudent_FailsOwnership()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        _world.SignInAs(_world.Bob);
        var unauthorizedSubmit = await _world.Attempts().SubmitAttemptAsync(
            new SubmitAttemptRequest(started.Value.AttemptId, started.Value.SessionToken),
            CancellationToken.None);

        Assert.False(unauthorizedSubmit.Succeeded);
        Assert.Contains("only submit your own exam attempt", unauthorizedSubmit.Error);
    }

    public void Dispose() => _world.Dispose();
}
