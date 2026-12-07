using AucaExamPortal.Application;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Attempts;
using AucaExamPortal.Application.Results;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Academic;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.QuestionBank;
using AucaExamPortal.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace AucaExamPortal.UnitTests.Attempts;

public sealed class AttemptServiceTests : IDisposable
{
    private static readonly DateTimeOffset NineAm = TestWorld.Today.AddDays(7).AddHours(3);

    private readonly TestWorld _world = new();

    public AttemptServiceTests() => _world.SignInAs(_world.Alice);

    [Fact]
    public async Task StartOrResumeAttemptAsync_EnrolledStudentDuringSession_CreatesInProgressAttempt()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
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
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(15);
        _world.SignInAs(_world.Carol); // Carol is only enrolled in Databases, not Programming.

        var outcome = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.2", CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Contains("not enrolled in the course", outcome.Error);
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_BeforeSessionStart_ReturnsFailure()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(-10);

        var outcome = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Contains("has not started yet", outcome.Error);
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_AfterSessionEndWithoutAccommodation_ReturnsFailure()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(121);

        var outcome = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Contains("session has ended", outcome.Error);
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_FirstStartAfterStandardEnd_IsRefusedEvenWithExtraTime()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Database.Context.Accommodations.Add(new Accommodation(_world.Alice.Id, 50, "Extra time"));
        _world.Database.Context.SaveChanges();

        // Classmates finished at 11:00 and may already have shared the questions, so nobody can begin at 11:30.
        _world.Clock.Now = NineAm.AddMinutes(150);

        var outcome = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Contains("can no longer be started", outcome.Error);
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_ResumeAfterStandardEndWithinAccommodation_Succeeds()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Database.Context.Accommodations.Add(new Accommodation(_world.Alice.Id, 50, "Extra time"));
        _world.Database.Context.SaveChanges();
        _world.Clock.Now = NineAm.AddMinutes(10);
        Assert.True((await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None)).Succeeded);

        // 120 mins + 50% = 180 mins, so a student who started on time can come back at 11:30 after losing connection.
        _world.Clock.Now = NineAm.AddMinutes(150);
        var outcome = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        Assert.True(outcome.Succeeded, outcome.Error);
        Assert.Equal(NineAm.AddMinutes(180), outcome.Value.EndsAt);
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_AlreadySubmitted_ReturnsFailure()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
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
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);

        var deviceOne = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);
        var deviceTwo = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.2", CancellationToken.None);

        Assert.NotEqual(deviceOne.Value.SessionToken, deviceTwo.Value.SessionToken);
        Assert.Equal(deviceOne.Value.AttemptId, deviceTwo.Value.AttemptId);

        var accessFromDeviceOne = await _world.Attempts().GetAttemptForStudentAsync(
            deviceOne.Value.AttemptId, deviceOne.Value.SessionToken, CancellationToken.None);
        Assert.True(accessFromDeviceOne.Succeeded);
        Assert.False(accessFromDeviceOne.Value.IsActiveSession);
        Assert.Null(accessFromDeviceOne.Value.Paper);
        Assert.Empty(accessFromDeviceOne.Value.Answers);

        var accessFromDeviceTwo = await _world.Attempts().GetAttemptForStudentAsync(
            deviceTwo.Value.AttemptId, deviceTwo.Value.SessionToken, CancellationToken.None);
        Assert.True(accessFromDeviceTwo.Succeeded);
        Assert.True(accessFromDeviceTwo.Value.IsActiveSession);
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_StartingNewExam_EndsAnyOtherActiveAttemptForStudent()
    {
        var sessionOne = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        var sessionTwo = await SessionWithPaperAsync(_world.Databases, 120, _world.SmallRoom);
        _world.Clock.Now = NineAm.AddMinutes(5);

        var startOne = await _world.Attempts().StartOrResumeAttemptAsync(sessionOne.Id, "10.0.0.1", CancellationToken.None);
        Assert.True(startOne.Succeeded);

        var startTwo = await _world.Attempts().StartOrResumeAttemptAsync(sessionTwo.Id, "10.0.0.1", CancellationToken.None);
        Assert.True(startTwo.Succeeded);

        var attemptOne = await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == startOne.Value.AttemptId);
        var attemptTwo = await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == startTwo.Value.AttemptId);

        Assert.Equal(AttemptStatus.EndedByNewSession, attemptOne.Status);
        Assert.Equal(AttemptStatus.InProgress, attemptTwo.Status);

        _world.Clock.Now = NineAm.AddMinutes(121);
        Assert.False(await _world.Schedule().IsOverAsync(sessionOne.Id, CancellationToken.None));
        await _world.Attempts().SubmitExpiredAttemptsAsync(CancellationToken.None);
        Assert.True(await _world.Schedule().IsOverAsync(sessionOne.Id, CancellationToken.None));
    }

    [Fact]
    public async Task StartOrResumeAttemptAsync_UnpublishedExam_LeavesCurrentAttemptOpen()
    {
        var published = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        var unpublished = _world.AddSession(_world.Databases, NineAm, 120, _world.SmallRoom);
        _world.Clock.Now = NineAm.AddMinutes(5);
        var active = await _world.Attempts().StartOrResumeAttemptAsync(published.Id, null, CancellationToken.None);

        var refused = await _world.Attempts().StartOrResumeAttemptAsync(unpublished.Id, null, CancellationToken.None);
        Assert.False(refused.Succeeded);
        await _world.Database.Context.SaveChangesAsync();

        await using var check = _world.Database.CreateContext();
        Assert.Equal(AttemptStatus.InProgress, (await check.Attempts.SingleAsync(a => a.Id == active.Value.AttemptId)).Status);
    }

    [Fact]
    public async Task GetAttemptForStudentAsync_AnotherStudentAccessesAttempt_ReturnsFailure()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var outcome = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        _world.SignInAs(_world.Bob);
        var unauthorizedAccess = await _world.Attempts().GetAttemptForStudentAsync(
            outcome.Value.AttemptId, outcome.Value.SessionToken, CancellationToken.None);

        Assert.False(unauthorizedAccess.Succeeded);
        Assert.Contains("not available", unauthorizedAccess.Error);
    }

    [Fact]
    public async Task GetAttemptForStudentAsync_NonExistentAttempt_ReturnsFailure()
    {
        var result = await _world.Attempts().GetAttemptForStudentAsync(99999, "token-xyz", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains("not available", result.Error);
    }

    [Fact]
    public async Task SaveAnswerAsync_ValidActiveSession_SavesAnswerIdempotently()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        var (questionId, optionId) = await FirstQuestionAsync(started.Value);
        var request = new SaveAnswerRequest(started.Value.AttemptId, started.Value.SessionToken, questionId, [optionId], null);
        var saved1 = await _world.Attempts().SaveAnswerAsync(request, CancellationToken.None);
        _world.Clock.Now = NineAm.AddMinutes(11);
        var saved2 = await _world.Attempts().SaveAnswerAsync(request, CancellationToken.None);

        Assert.True(saved1.Succeeded, saved1.Error);
        Assert.True(saved2.Succeeded, saved2.Error);
        Assert.Equal(saved1.Value.SavedAt, saved2.Value.SavedAt);

        var answerInDb = await _world.Database.CreateContext().AttemptAnswers
            .SingleAsync(a => a.AttemptId == started.Value.AttemptId && a.QuestionId == questionId);
        Assert.Equal([optionId], answerInDb.OptionIds);
        Assert.Equal(saved1.Value.SavedAt, answerInDb.LastSavedAt);
    }

    [Fact]
    public async Task SaveAnswerAsync_QuestionNotOnPaper_ReturnsFailureWithoutSaving()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        var result = await _world.Attempts().SaveAnswerAsync(
            new SaveAnswerRequest(started.Value.AttemptId, started.Value.SessionToken, Guid.NewGuid(), [], "Unexpected answer"),
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains("not part of your exam paper", result.Error);
        Assert.Empty(await _world.Database.CreateContext().AttemptAnswers
            .Where(answer => answer.AttemptId == started.Value.AttemptId)
            .ToListAsync());
    }

    [Fact]
    public async Task SaveAnswerAsync_DifferentSessionToken_FailsWithSessionEndedMessage()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var deviceOne = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);
        var deviceTwo = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.2", CancellationToken.None);

        var (questionId, optionId) = await FirstQuestionAsync(deviceTwo.Value);
        var oldDeviceSave = await _world.Attempts().SaveAnswerAsync(
            new SaveAnswerRequest(deviceOne.Value.AttemptId, deviceOne.Value.SessionToken, questionId, [optionId], null),
            CancellationToken.None);

        Assert.False(oldDeviceSave.Succeeded);
        Assert.Contains("opened on another device", oldDeviceSave.Error);

        var newDeviceSave = await _world.Attempts().SaveAnswerAsync(
            new SaveAnswerRequest(deviceTwo.Value.AttemptId, deviceTwo.Value.SessionToken, questionId, [optionId], null),
            CancellationToken.None);

        Assert.True(newDeviceSave.Succeeded, newDeviceSave.Error);
    }

    [Fact]
    public async Task SaveAnswerAsync_AfterDeadline_RejectsSaveUntilBackgroundSubmission()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        var (questionId, optionId) = await FirstQuestionAsync(started.Value);

        // Move clock beyond 120 minutes.
        _world.Clock.Now = NineAm.AddMinutes(125);

        var expiredSave = await _world.Attempts().SaveAnswerAsync(
            new SaveAnswerRequest(started.Value.AttemptId, started.Value.SessionToken, questionId, [optionId], null),
            CancellationToken.None);

        Assert.False(expiredSave.Succeeded);
        Assert.Contains("time has expired", expiredSave.Error);

        var attemptInDb = await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == started.Value.AttemptId);
        Assert.Equal(AttemptStatus.InProgress, attemptInDb.Status);
        Assert.Single((await _world.Attempts().SubmitExpiredAttemptsAsync(CancellationToken.None)).Submitted);

        attemptInDb = await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == started.Value.AttemptId);
        Assert.Equal(AttemptStatus.Submitted, attemptInDb.Status);
        Assert.NotNull(attemptInDb.SubmissionReference);
    }

    [Fact]
    public async Task SaveAnswerAsync_DifferentStudent_FailsOwnership()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        var (questionId, optionId) = await FirstQuestionAsync(started.Value);
        _world.SignInAs(_world.Bob);
        var unauthorizedSave = await _world.Attempts().SaveAnswerAsync(
            new SaveAnswerRequest(started.Value.AttemptId, started.Value.SessionToken, questionId, [optionId], null),
            CancellationToken.None);

        Assert.False(unauthorizedSave.Succeeded);
        Assert.Contains("not available", unauthorizedSave.Error);
    }

    [Fact]
    public async Task SubmitAttemptAsync_ValidActiveSession_SubmitsAndReturnsReference()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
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
        var session = await SessionWithPaperAsync(_world.Programming, 60, _world.HallA);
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
        var session = await SessionWithPaperAsync(_world.Programming, 60, _world.HallA);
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
        Assert.Single((await _world.Attempts().SubmitExpiredAttemptsAsync(CancellationToken.None)).Submitted);

        var bobAttempt = await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == bobStart.Value.AttemptId);
        Assert.Equal(AttemptStatus.Submitted, bobAttempt.Status);
        Assert.Equal(NineAm.AddMinutes(60), bobAttempt.SubmittedAt);
        Assert.Equal(AttemptStatus.InProgress,
            (await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == aliceStart.Value.AttemptId)).Status);

        _world.Clock.Now = NineAm.AddMinutes(99);
        Assert.Empty((await _world.Attempts().SubmitExpiredAttemptsAsync(CancellationToken.None)).Submitted);
        _world.Clock.Now = NineAm.AddMinutes(100);
        Assert.Single((await _world.Attempts().SubmitExpiredAttemptsAsync(CancellationToken.None)).Submitted);

        var expiredAlice = await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == aliceStart.Value.AttemptId);
        Assert.Equal(AttemptStatus.Submitted, expiredAlice.Status);
        Assert.Equal(NineAm.AddMinutes(100), expiredAlice.SubmittedAt);
        Assert.NotNull(expiredAlice.SubmissionReference);
    }

    [Fact]
    public async Task SubmitAttemptAsync_AlreadySubmitted_ReturnsExistingReceipt()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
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
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        _world.SignInAs(_world.Bob);
        var unauthorizedSubmit = await _world.Attempts().SubmitAttemptAsync(
            new SubmitAttemptRequest(started.Value.AttemptId, started.Value.SessionToken),
            CancellationToken.None);

        Assert.False(unauthorizedSubmit.Succeeded);
        Assert.Contains("not available", unauthorizedSubmit.Error);
    }

    [Fact]
    public async Task SaveAnswerAsync_TwoOptionsOnSingleChoiceQuestion_ReturnsFailure()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);
        var attempt = await _world.Attempts().GetAttemptForStudentAsync(
            started.Value.AttemptId, started.Value.SessionToken, CancellationToken.None);
        var question = attempt.Value.Paper!.Sections.Single().Questions.Single();

        var result = await _world.Attempts().SaveAnswerAsync(
            new SaveAnswerRequest(started.Value.AttemptId, started.Value.SessionToken, question.Id,
                question.Options.Select(option => option.Id).ToList(), null),
            CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task SubmitAttemptAsync_AnsweredPaper_HandsSubmissionToGrading()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);
        var (questionId, optionId) = await FirstQuestionAsync(started.Value);
        await _world.Attempts().SaveAnswerAsync(
            new SaveAnswerRequest(started.Value.AttemptId, started.Value.SessionToken, questionId, [optionId], null),
            CancellationToken.None);

        var submitted = await _world.Attempts().SubmitAttemptAsync(
            new SubmitAttemptRequest(started.Value.AttemptId, started.Value.SessionToken),
            CancellationToken.None);

        Assert.True(submitted.Succeeded, submitted.Error);
        using var verification = _world.Database.CreateContext();
        Assert.True(await verification.GradingSubmissions.AnyAsync());
    }

    [Fact]
    public async Task SubmitAttemptAsync_AnswerSaveAlreadyInProgress_GradesThatAnswer()
    {
        var session = await SessionWithPaperAsync(_world.Programming, 120, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(10);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var token = timeout.Token;
        var started = (await _world.Attempts().StartOrResumeAttemptAsync(session.Id, null, token)).Value;
        var (questionId, optionId) = await FirstQuestionAsync(started);
        var pause = new PauseAnswerSave();
        await using var services = new ServiceCollection().AddApplication()
            .AddSingleton<ICurrentUser>(_world.CurrentUser)
            .AddSingleton<IUserDirectory>(_world.Users)
            .AddSingleton<IResultCheckpointStore>(_world.Checkpoints)
            .AddSingleton<TimeProvider>(_world.Clock)
            .AddScoped<IAppDbContext>(_ => _world.Database.CreateContext(pause))
            .BuildServiceProvider();
        await using var saveScope = services.CreateAsyncScope();
        await using var submitScope = services.CreateAsyncScope();

        var save = saveScope.ServiceProvider.GetRequiredService<AttemptService>()
            .SaveAnswerAsync(new SaveAnswerRequest(started.AttemptId, started.SessionToken, questionId, [optionId], null), token);
        await pause.Waiting.Task.WaitAsync(token);
        var submit = submitScope.ServiceProvider.GetRequiredService<AttemptService>()
            .SubmitAttemptAsync(new SubmitAttemptRequest(started.AttemptId, started.SessionToken), token);
        pause.Resume.TrySetResult();

        Assert.True((await save).Succeeded);
        Assert.True((await submit).Succeeded);
        await using var verification = _world.Database.CreateContext();
        var grade = await verification.GradingSubmissions.SelectMany(submission => submission.Grades).SingleAsync(token);
        Assert.Equal(grade.MaxScore, grade.Score);
    }

    private sealed class PauseAnswerSave : SaveChangesInterceptor
    {
        public TaskCompletionSource Waiting { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Resume { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> interception, CancellationToken cancellationToken = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<AttemptAnswer>().Any(entry => entry.State == EntityState.Added))
            {
                Waiting.TrySetResult();
                await Resume.Task.WaitAsync(cancellationToken);
            }

            return interception;
        }
    }

    private async Task<ExamSession> SessionWithPaperAsync(Course course, int minutes, Room room)
    {
        var session = _world.AddSession(course, NineAm, minutes, room);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.SignInAs(_world.Alice);
        return session;
    }

    // Reads the paper the student was given, as the exam room page would, and picks the correct option.
    private async Task<(Guid QuestionId, Guid OptionId)> FirstQuestionAsync(StartAttemptOutcomeDto started)
    {
        var attempt = await _world.Attempts().GetAttemptForStudentAsync(
            started.AttemptId, started.SessionToken, CancellationToken.None);
        var question = attempt.Value.Paper!.Sections.Single().Questions.Single();
        return (question.Id, question.Options.Single(option => option.Text == "Atomicity").Id);
    }

    [Fact]
    public async Task SubmitExpiredAttemptsAsync_AttemptEndedByOpeningAnotherExam_IsStillSubmitted()
    {
        var first = await SessionWithPaperAsync(_world.Programming, 60, _world.HallA);
        _world.Clock.Now = NineAm.AddMinutes(5);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(first.Id, "10.0.0.1", CancellationToken.None);
        var attempt = await _world.Database.Context.Attempts.SingleAsync(a => a.Id == started.Value.AttemptId);
        attempt.EndForNewSession();
        await _world.Database.Context.SaveChangesAsync();

        _world.Clock.Now = NineAm.AddMinutes(61);
        var outcome = await _world.Attempts().SubmitExpiredAttemptsAsync(CancellationToken.None);

        Assert.Equal(started.Value.AttemptId, Assert.Single(outcome.Submitted).AttemptId);
        Assert.Equal(AttemptStatus.Submitted, (await _world.Database.CreateContext().Attempts.SingleAsync(a => a.Id == attempt.Id)).Status);
    }

    public void Dispose() => _world.Dispose();
}
