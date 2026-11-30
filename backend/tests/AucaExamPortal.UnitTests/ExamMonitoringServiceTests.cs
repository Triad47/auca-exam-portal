using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.QuestionBank;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests;

public sealed class ExamMonitoringServiceTests : IDisposable
{
    private readonly TestWorld _world = new();

    [Fact]
    public async Task ExtendStudentTime_PastTheTotalCap_IsRefused()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(2), 60, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = session.StartsAt.AddMinutes(15);
        _world.SignInAs(_world.Alice);
        var start = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, null, CancellationToken.None);
        _world.SignInAs(_world.InvigilatorOne);
        var service = _world.ExamMonitoring();

        Assert.True((await service.ExtendStudentTimeAsync(new ExtendStudentTimeRequest(session.Id, start.Value.AttemptId, 120, "Fire alarm"), CancellationToken.None)).Succeeded);
        Assert.True((await service.ExtendStudentTimeAsync(new ExtendStudentTimeRequest(session.Id, start.Value.AttemptId, 120, "Power cut"), CancellationToken.None)).Succeeded);
        var third = await service.ExtendStudentTimeAsync(new ExtendStudentTimeRequest(session.Id, start.Value.AttemptId, 1, "One more"), CancellationToken.None);

        Assert.False(third.Succeeded);
        Assert.Contains("cannot pass 240", third.Error);
    }

    [Fact]
    public async Task GetMonitoringOverview_BeforeTheStart_SaysSoAndRefusesAnnouncements()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(2), 60, _world.HallA, _world.InvigilatorOne);
        _world.SignInAs(_world.InvigilatorOne);
        var service = _world.ExamMonitoring();

        var overview = await service.GetMonitoringOverviewAsync(session.Id, CancellationToken.None);
        var announcement = await service.BroadcastAnnouncementAsync(new BroadcastAnnouncementRequest(session.Id, "Good luck"), CancellationToken.None);

        Assert.False(overview.Value.HasStarted);
        Assert.False(announcement.Succeeded);
        Assert.Contains("not started yet", announcement.Error);
    }

    [Fact]
    public async Task GetMonitoringOverview_AfterTheSessionEnded_SaysItIsOverAndRefusesAnnouncements()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(2), 60, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.SignInAs(_world.InvigilatorOne);
        var service = _world.ExamMonitoring();

        _world.Clock.Now = session.StartsAt.AddMinutes(30);
        Assert.False((await service.GetMonitoringOverviewAsync(session.Id, CancellationToken.None)).Value.HasEnded);

        _world.Clock.Now = session.StartsAt.AddMinutes(61);
        var overview = await service.GetMonitoringOverviewAsync(session.Id, CancellationToken.None);
        Assert.True(overview.Value.HasEnded);
        var announcement = await service.BroadcastAnnouncementAsync(
            new BroadcastAnnouncementRequest(session.Id, "Anyone still here?"), CancellationToken.None);
        Assert.False(announcement.Succeeded);
        Assert.Contains("has ended", announcement.Error);
    }

    [Fact]
    public async Task GetMonitoringOverview_AfterTheEndWithAStudentOnExtraTime_IsStillLive()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(2), 60, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = session.StartsAt.AddMinutes(5);
        _world.SignInAs(_world.Alice);
        var start = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, null, CancellationToken.None);
        _world.SignInAs(_world.InvigilatorOne);
        var service = _world.ExamMonitoring();
        await service.ExtendStudentTimeAsync(new ExtendStudentTimeRequest(session.Id, start.Value.AttemptId, 30, "Power cut"), CancellationToken.None);

        _world.Clock.Now = session.StartsAt.AddMinutes(70);
        var overview = await service.GetMonitoringOverviewAsync(session.Id, CancellationToken.None);

        Assert.False(overview.Value.HasEnded);
    }

    public void Dispose() => _world.Dispose();

    [Fact]
    public async Task GetMonitoringOverview_WhenNotSignedIn_Fails()
    {
        _world.CurrentUser.UserId = null;
        var service = _world.ExamMonitoring();

        var result = await service.GetMonitoringOverviewAsync(1, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.StartsWith("You are not assigned to invigilate this exam session.", result.Error);
    }

    [Fact]
    public async Task GetMonitoringOverview_WhenSessionNotFound_Fails()
    {
        _world.SignInAs(_world.InvigilatorOne);
        var service = _world.ExamMonitoring();

        var result = await service.GetMonitoringOverviewAsync(999, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.StartsWith("You are not assigned to invigilate this exam session.", result.Error);
    }

    [Fact]
    public async Task GetMonitoringOverview_WhenNotAssigned_Fails()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(2), 60, _world.HallA, _world.InvigilatorOne);
        _world.SignInAs(_world.InvigilatorTwo);
        var service = _world.ExamMonitoring();

        var result = await service.GetMonitoringOverviewAsync(session.Id, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.StartsWith("You are not assigned to invigilate this exam session.", result.Error);
    }

    [Fact]
    public async Task GetMonitoringOverview_WhenAssigned_ReturnsOverviewWithStudentsAndFlags()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(2), 60, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = session.StartsAt.AddMinutes(10);

        // Alice starts attempt
        _world.SignInAs(_world.Alice);
        var attemptService = _world.Attempts();
        var startResult = await attemptService.StartOrResumeAttemptAsync(session.Id, "127.0.0.1", CancellationToken.None);
        Assert.True(startResult.Succeeded);

        // Record a flag for Alice
        var integrityService = _world.Integrity();
        await integrityService.RecordEventAsync(new RecordIntegrityEventRequest(
            session.Id, startResult.Value.AttemptId, startResult.Value.SessionToken,
            IntegrityEventType.TabSwitched, "Left exam tab for 15s"), CancellationToken.None);

        // InvigilatorOne views overview
        _world.SignInAs(_world.InvigilatorOne);
        var service = _world.ExamMonitoring();

        var overviewResult = await service.GetMonitoringOverviewAsync(session.Id, CancellationToken.None);

        Assert.True(overviewResult.Succeeded);
        var overview = overviewResult.Value;
        Assert.Equal(session.Id, overview.ExamSessionId);
        Assert.Equal("SENG 2111", overview.CourseCode);
        Assert.Equal(2, overview.Students.Count); // Alice and Bob enrolled

        var aliceDto = overview.Students.Single(s => s.StudentId == _world.Alice.Id);
        Assert.Equal(AttemptStatus.InProgress, aliceDto.Status);
        Assert.Equal(1, aliceDto.FlagCount);
        Assert.True(aliceDto.IsActive);
        Assert.True(aliceDto.RemainingSeconds > 0);

        var bobDto = overview.Students.Single(s => s.StudentId == _world.Bob.Id);
        Assert.Null(bobDto.Status);
        Assert.Equal(0, bobDto.FlagCount);
        Assert.False(bobDto.IsActive);

        Assert.Single(overview.RecentFlags);
        Assert.Equal("Left exam tab for 15s", overview.RecentFlags[0].Details);
    }

    [Fact]
    public async Task WarnStudent_WhenAssigned_RecordsWarningAndAudit()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(2), 60, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = session.StartsAt.AddMinutes(5);

        _world.SignInAs(_world.Alice);
        var attemptService = _world.Attempts();
        var start = await attemptService.StartOrResumeAttemptAsync(session.Id, null, CancellationToken.None);

        _world.SignInAs(_world.InvigilatorOne);
        var service = _world.ExamMonitoring();

        var warnResult = await service.WarnStudentAsync(
            new WarnStudentRequest(session.Id, start.Value.AttemptId, "Please close unauthorized windows."),
            CancellationToken.None);

        Assert.True(warnResult.Succeeded);

        var flag = await _world.Database.Context.IntegrityEvents
            .SingleOrDefaultAsync(f => f.AttemptId == start.Value.AttemptId);
        Assert.NotNull(flag);
        Assert.Equal(IntegrityEventType.InvigilatorWarning, flag.EventType);
        Assert.Contains("Please close unauthorized windows", flag.Details);
    }

    [Fact]
    public async Task ExtendStudentTime_WhenAssigned_ExtendsAttemptAndCalculatesNewDeadline()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(2), 60, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = session.StartsAt.AddMinutes(15);

        _world.SignInAs(_world.Alice);
        var attemptService = _world.Attempts();
        var start = await attemptService.StartOrResumeAttemptAsync(session.Id, null, CancellationToken.None);

        _world.SignInAs(_world.InvigilatorOne);
        var service = _world.ExamMonitoring();

        var extendResult = await service.ExtendStudentTimeAsync(
            new ExtendStudentTimeRequest(session.Id, start.Value.AttemptId, 15, "Power flicker interruption"),
            CancellationToken.None);

        Assert.True(extendResult.Succeeded);
        Assert.Equal(15, extendResult.Value.TotalExtraMinutes);
        // Base ends at session.StartsAt + 60m + 15m extra = 75m
        var expectedEndsAt = session.StartsAt.AddMinutes(75);
        Assert.Equal(expectedEndsAt, extendResult.Value.NewEndsAt);

        var attemptInDb = await _world.Database.Context.Attempts.FindAsync(start.Value.AttemptId);
        Assert.NotNull(attemptInDb);
        Assert.Equal(15, attemptInDb.ExtraMinutes);
    }

    [Fact]
    public async Task ForceSubmitStudent_WhenAssigned_SubmitsAttempt()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(2), 60, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = session.StartsAt.AddMinutes(20);

        _world.SignInAs(_world.Alice);
        var attemptService = _world.Attempts();
        var start = await attemptService.StartOrResumeAttemptAsync(session.Id, null, CancellationToken.None);

        _world.SignInAs(_world.InvigilatorOne);
        var service = _world.ExamMonitoring();

        var forceResult = await service.ForceSubmitStudentAsync(
            new ForceSubmitRequest(session.Id, start.Value.AttemptId, "Invigilator requested immediate submission"),
            CancellationToken.None);

        Assert.True(forceResult.Succeeded);
        Assert.StartsWith($"AUCA-{start.Value.AttemptId:D4}-", forceResult.Value.SubmissionReference);

        var attemptInDb = await _world.Database.Context.Attempts.FindAsync(start.Value.AttemptId);
        Assert.NotNull(attemptInDb);
        Assert.Equal(AttemptStatus.Submitted, attemptInDb.Status);
        Assert.Equal(forceResult.Value.SubmissionReference, attemptInDb.SubmissionReference);
    }

    [Fact]
    public async Task BroadcastAnnouncement_WhenAssigned_SucceedsAndAudits()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(2), 60, _world.HallA, _world.InvigilatorOne);
        _world.Clock.Now = session.StartsAt.AddMinutes(5);

        _world.SignInAs(_world.InvigilatorOne);
        var service = _world.ExamMonitoring();

        var result = await service.BroadcastAnnouncementAsync(
            new BroadcastAnnouncementRequest(session.Id, "15 minutes remaining. Save all your work."),
            CancellationToken.None);

        Assert.True(result.Succeeded);

        var audit = await _world.Database.Context.AuditEntries
            .SingleOrDefaultAsync(a => a.Action == "SessionAnnouncement" && a.EntityId == session.Id.ToString());
        Assert.NotNull(audit);
        Assert.Equal("15 minutes remaining. Save all your work.", audit.Details);
    }

    [Fact]
    public async Task StudentActions_WhenInvigilatorNotAssigned_AreRejectedWithoutChangingAttempt()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(2), 60, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = session.StartsAt.AddMinutes(1);

        _world.SignInAs(_world.Alice);
        var start = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, null, CancellationToken.None);
        Assert.True(start.Succeeded);

        _world.SignInAs(_world.InvigilatorTwo);
        var service = _world.ExamMonitoring();
        var auditCount = await _world.Database.Context.AuditEntries.CountAsync();

        var warning = await service.WarnStudentAsync(
            new WarnStudentRequest(session.Id, start.Value.AttemptId, "Please wait."),
            CancellationToken.None);
        var extension = await service.ExtendStudentTimeAsync(
            new ExtendStudentTimeRequest(session.Id, start.Value.AttemptId, 10, "Unassigned invigilator"),
            CancellationToken.None);
        var submission = await service.ForceSubmitStudentAsync(
            new ForceSubmitRequest(session.Id, start.Value.AttemptId, "Unassigned invigilator"),
            CancellationToken.None);
        var announcement = await service.BroadcastAnnouncementAsync(
            new BroadcastAnnouncementRequest(session.Id, "Please wait."),
            CancellationToken.None);

        Assert.False(warning.Succeeded);
        Assert.False(extension.Succeeded);
        Assert.False(submission.Succeeded);
        Assert.False(announcement.Succeeded);
        Assert.Empty(await _world.Database.Context.IntegrityEvents.ToListAsync());
        var attempt = await _world.Database.Context.Attempts.SingleAsync();
        Assert.Equal(AttemptStatus.InProgress, attempt.Status);
        Assert.Equal(0, attempt.ExtraMinutes);
        Assert.Equal(auditCount, await _world.Database.Context.AuditEntries.CountAsync());
    }

    [Fact]
    public async Task ExtendStudentTime_TooManyMinutes_IsRejected()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(2), 60, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(session, QuestionType.MultipleChoice);
        _world.Clock.Now = session.StartsAt.AddMinutes(5);
        _world.SignInAs(_world.Alice);
        var started = await _world.Attempts().StartOrResumeAttemptAsync(session.Id, "10.0.0.1", CancellationToken.None);
        _world.SignInAs(_world.InvigilatorOne);

        var result = await _world.ExamMonitoring().ExtendStudentTimeAsync(
            new ExtendStudentTimeRequest(session.Id, started.Value.AttemptId, 100000, "Power cut"), CancellationToken.None);

        Assert.False(result.Succeeded);
    }
}
