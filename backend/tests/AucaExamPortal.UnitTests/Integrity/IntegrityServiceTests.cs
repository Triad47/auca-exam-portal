using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.QuestionBank;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.Integrity;

public sealed class IntegrityServiceTests : IDisposable
{
    private static readonly DateTimeOffset NineAm = TestWorld.Today.AddDays(7).AddHours(3);

    private readonly TestWorld _world = new();

    public IntegrityServiceTests() => _world.SignInAs(_world.Officer);

    [Fact]
    public async Task GetPolicyForSessionAsync_NoExplicitPolicy_ReturnsLowPresetDefault()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);

        var policy = await _world.Integrity().GetPolicyForSessionAsync(session.Id, CancellationToken.None);

        Assert.NotNull(policy);
        Assert.Equal(IntegrityPresetLevel.Low, policy.PresetLevel);
        Assert.False(policy.IsLocked);
        Assert.False(policy.EnforceFullscreen);
    }

    [Fact]
    public async Task ConfigurePolicyAsync_BeforeSessionStarts_SetsPolicyAndRecordsAudit()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);
        _world.Clock.Now = NineAm.AddMinutes(-30);

        var outcome = await _world.Integrity().ConfigurePolicyAsync(
            new ConfigurePolicyRequest(session.Id, IntegrityPresetLevel.High, AllowedIpRange: "10.0.0.0/8"),
            CancellationToken.None);

        Assert.True(outcome.Succeeded, outcome.Error);

        var policy = await _world.Integrity().GetPolicyForSessionAsync(session.Id, CancellationToken.None);
        Assert.NotNull(policy);
        Assert.Equal(IntegrityPresetLevel.High, policy.PresetLevel);
        Assert.True(policy.EnforceFullscreen);
        Assert.Equal("10.0.0.0/8", policy.AllowedIpRange);

        var auditLog = await _world.Database.CreateContext().AuditEntries
            .AnyAsync(a => a.Action == "ExamIntegrityPolicyConfigured" && a.EntityId == session.Id.ToString());
        Assert.True(auditLog);
    }

    [Fact]
    public async Task ConfigurePolicyAsync_AfterSessionStarts_FailsPolicyLocked()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);
        _world.Clock.Now = NineAm.AddMinutes(5);

        var outcome = await _world.Integrity().ConfigurePolicyAsync(
            new ConfigurePolicyRequest(session.Id, IntegrityPresetLevel.Medium),
            CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Contains("cannot be modified after the exam session has started", outcome.Error);
    }

    [Fact]
    public async Task RecordEventAsync_DifferentExamSession_RejectsWithoutSavingFlag()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = NineAm.AddMinutes(10);
        _world.SignInAs(_world.Alice);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        var recorded = await _world.Integrity().RecordEventAsync(new RecordIntegrityEventRequest(
            session.Id + 100, started.Value.AttemptId, started.Value.SessionToken,
            IntegrityEventType.TabSwitched, "Forged session"), CancellationToken.None);

        Assert.False(recorded.Succeeded);
        Assert.Empty(await _world.Database.Context.IntegrityEvents.ToListAsync());
    }

    [Fact]
    public async Task RecordEventAsync_DeveloperToolsOpened_IsRecordedForTheInvigilatorWithItsId()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = NineAm.AddMinutes(10);
        _world.SignInAs(_world.Alice);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        var recorded = await _world.Integrity().RecordEventAsync(
            new RecordIntegrityEventRequest(session.Id, started.Value.AttemptId, started.Value.SessionToken,
                IntegrityEventType.DeveloperToolsOpened, "Pressed F12, the shortcut for developer tools."),
            CancellationToken.None);

        Assert.True(recorded.Succeeded, recorded.Error);
        _world.SignInAs(_world.InvigilatorOne);
        var flag = Assert.Single(await _world.Integrity().ListEventsForSessionAsync(session.Id, CancellationToken.None));
        Assert.Equal(IntegrityEventType.DeveloperToolsOpened, flag.EventType);
        Assert.Equal(recorded.Value, flag.Id);
    }

    [Fact]
    public async Task RecordEventAsync_ValidStudentAttempt_RecordsIntegrityFlag()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = NineAm.AddMinutes(10);
        _world.SignInAs(_world.Alice);

        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        var recordOutcome = await _world.Integrity().RecordEventAsync(
            new RecordIntegrityEventRequest(
                session.Id,
                started.Value.AttemptId,
                started.Value.SessionToken,
                IntegrityEventType.TabSwitched,
                "Switched away from exam window for 4 seconds"),
            CancellationToken.None);

        Assert.True(recordOutcome.Succeeded, recordOutcome.Error);

        _world.SignInAs(_world.InvigilatorOne);
        var events = await _world.Integrity().ListEventsForSessionAsync(session.Id, CancellationToken.None);
        var singleEvent = Assert.Single(events);
        Assert.Equal(_world.Alice.Id, singleEvent.StudentId);
        Assert.Equal(IntegrityEventType.TabSwitched, singleEvent.EventType);
        Assert.Equal("Switched away from exam window for 4 seconds", singleEvent.Details);
        Assert.False(singleEvent.Reviewed);
    }

    [Fact]
    public async Task RecordEventAsync_DifferentStudent_FailsUnauthorized()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = NineAm.AddMinutes(10);
        _world.SignInAs(_world.Alice);

        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        _world.SignInAs(_world.Bob);
        var unauthorizedRecord = await _world.Integrity().RecordEventAsync(
            new RecordIntegrityEventRequest(
                session.Id,
                started.Value.AttemptId,
                started.Value.SessionToken,
                IntegrityEventType.TabSwitched,
                "Tab switched"),
            CancellationToken.None);

        Assert.False(unauthorizedRecord.Succeeded);
        Assert.Contains("not open on this device", unauthorizedRecord.Error);
    }

    [Fact]
    public async Task RecordEventAsync_InvalidSessionToken_FailsSessionTokenInvalid()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = NineAm.AddMinutes(10);
        _world.SignInAs(_world.Alice);

        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);

        var outcome = await _world.Integrity().RecordEventAsync(
            new RecordIntegrityEventRequest(
                session.Id,
                started.Value.AttemptId,
                "stale-or-wrong-token",
                IntegrityEventType.TabSwitched,
                "Tab switched"),
            CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Contains("not open on this device", outcome.Error);
    }

    [Fact]
    public async Task ReviewEventAsync_InvigilatorReviews_MarksReviewed()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = NineAm.AddMinutes(10);
        _world.SignInAs(_world.Alice);

        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);
        await _world.Integrity().RecordEventAsync(
            new RecordIntegrityEventRequest(
                session.Id,
                started.Value.AttemptId,
                started.Value.SessionToken,
                IntegrityEventType.FullscreenExited,
                "Exited fullscreen mode"),
            CancellationToken.None);

        _world.SignInAs(_world.InvigilatorOne);
        var events = await _world.Integrity().ListEventsForSessionAsync(session.Id, CancellationToken.None);
        var eventId = events[0].Id;

        _world.SignInAs(_world.InvigilatorOne);
        var reviewOutcome = await _world.Integrity().ReviewEventAsync(
            eventId, "Verified student had OS notification pop-up. Permitted to continue.", CancellationToken.None);

        Assert.True(reviewOutcome.Succeeded, reviewOutcome.Error);

        var updatedEvents = await _world.Integrity().ListEventsForSessionAsync(session.Id, CancellationToken.None);
        Assert.True(updatedEvents[0].Reviewed);
        Assert.Equal(_world.InvigilatorOne.Id, updatedEvents[0].ReviewedById);
        Assert.Contains("OS notification pop-up", updatedEvents[0].ReviewNotes);
    }

    [Fact]
    public async Task ReviewEventAsync_UnassignedInvigilator_IsRejected()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = NineAm.AddMinutes(10);
        _world.SignInAs(_world.Alice);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);
        await _world.Integrity().RecordEventAsync(
            new RecordIntegrityEventRequest(session.Id, started.Value.AttemptId, started.Value.SessionToken,
                IntegrityEventType.FullscreenExited, "Exited fullscreen mode"),
            CancellationToken.None);
        _world.SignInAs(_world.InvigilatorOne);
        var eventId = (await _world.Integrity().ListEventsForSessionAsync(session.Id, CancellationToken.None))[0].Id;

        _world.SignInAs(_world.InvigilatorTwo);
        var outcome = await _world.Integrity().ReviewEventAsync(eventId, "Looks fine.", CancellationToken.None);

        Assert.False(outcome.Succeeded);
    }

    [Fact]
    public async Task ConfigurePolicyAsync_Student_IsRejected()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);
        _world.SignInAs(_world.Alice);

        var outcome = await _world.Integrity().ConfigurePolicyAsync(
            new ConfigurePolicyRequest(session.Id, IntegrityPresetLevel.High), CancellationToken.None);

        Assert.False(outcome.Succeeded);
    }

    [Fact]
    public async Task RecordEventAsync_ServerOnlyEventType_IsRejected()
    {
        var started = await StartAliceAsync();

        var forged = await _world.Integrity().RecordEventAsync(
            new RecordIntegrityEventRequest(started.ExamSessionId, started.AttemptId, started.SessionToken,
                IntegrityEventType.InvigilatorWarning, "Fake warning"),
            CancellationToken.None);

        Assert.False(forged.Succeeded);
        Assert.Empty(await _world.Database.CreateContext().IntegrityEvents.ToListAsync());
    }

    [Theory]
    [InlineData("10.20.0.0/16", "10.20.5.9", false)]
    [InlineData("10.20.0.0/16", "::ffff:10.20.5.9", false)]
    [InlineData("10.20.0.0/16", "41.186.3.7", true)]
    [InlineData("10.20.5.9", "10.20.5.9", false)]
    public async Task CheckNetworkAsync_RecordsOneFlagOnlyOutsideTheAllowedRange(string range, string client, bool flagged)
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.SignInAs(_world.Officer);
        Assert.True((await _world.Integrity().ConfigurePolicyAsync(
            new ConfigurePolicyRequest(session.Id, IntegrityPresetLevel.Medium, AllowedIpRange: range), CancellationToken.None)).Succeeded);
        _world.Clock.Now = NineAm.AddMinutes(10);
        _world.SignInAs(_world.Alice);
        var started = (await _world.Attempts().StartOrResumeAttemptAsync(session.Id, client, CancellationToken.None)).Value;

        var address = System.Net.IPAddress.Parse(client);
        Assert.Equal(flagged, await _world.Integrity().CheckNetworkAsync(started.AttemptId, started.SessionToken, address, CancellationToken.None));
        Assert.False(await _world.Integrity().CheckNetworkAsync(started.AttemptId, started.SessionToken, address, CancellationToken.None));
        Assert.Equal(flagged ? 1 : 0, await _world.Database.CreateContext().IntegrityEvents.CountAsync());
    }

    [Fact]
    public async Task ConfigurePolicyAsync_InvalidNetworkRange_IsRejected()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);

        var outcome = await _world.Integrity().ConfigurePolicyAsync(
            new ConfigurePolicyRequest(session.Id, IntegrityPresetLevel.High, AllowedIpRange: "campus wifi"), CancellationToken.None);

        Assert.False(outcome.Succeeded);
    }

    private async Task<Application.Attempts.StartAttemptOutcomeDto> StartAliceAsync()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = NineAm.AddMinutes(10);
        _world.SignInAs(_world.Alice);
        return (await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None)).Value;
    }

    [Fact]
    public async Task RecordEventAsync_AttemptAtTheFlagCap_IsRefusedWithoutSaving()
    {
        var session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = NineAm.AddMinutes(10);
        _world.SignInAs(_world.Alice);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);
        for (var i = 0; i < IntegrityService.MaxEventsPerAttempt; i++)
        {
            _world.Database.Context.IntegrityEvents.Add(new IntegrityEvent(
                session.Id, _world.Alice.Id, started.Value.AttemptId, IntegrityEventType.TabSwitched, _world.Clock.Now, "Switched tab"));
        }
        await _world.Database.Context.SaveChangesAsync();

        var recorded = await _world.Integrity().RecordEventAsync(
            new RecordIntegrityEventRequest(session.Id, started.Value.AttemptId, started.Value.SessionToken,
                IntegrityEventType.TabSwitched, "Switched tab again"),
            CancellationToken.None);

        Assert.False(recorded.Succeeded);
        Assert.Equal(IntegrityService.MaxEventsPerAttempt, await _world.Database.Context.IntegrityEvents.CountAsync());
    }

    public void Dispose() => _world.Dispose();
}
