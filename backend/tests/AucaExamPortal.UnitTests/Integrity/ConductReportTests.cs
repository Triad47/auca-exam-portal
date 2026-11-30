using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Application.Search;
using AucaExamPortal.Application.Students;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.QuestionBank;
using AucaExamPortal.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.Integrity;

public sealed class ConductReportTests : IDisposable
{
    private static readonly DateTimeOffset NineAm = TestWorld.Today.AddDays(7).AddHours(3);
    private readonly TestWorld _world = new();
    private ExamSession _session = null!;

    // Alice sits the exam and leaves the page twice; the invigilator writes an incident report about her.
    private async Task FlaggedExamAsync()
    {
        _session = _world.AddSession(_world.Programming, NineAm, 120, _world.HallA, _world.InvigilatorOne);
        await _world.PublishExamAsync(_session, QuestionType.MultipleChoice);
        _world.Clock.Now = NineAm.AddMinutes(10);
        _world.SignInAs(_world.Alice);
        var started = (await _world.Attempts().StartOrResumeAttemptAsync(_session.Id, "10.0.0.1", CancellationToken.None)).Value;
        foreach (var seconds in new[] { 6, 14 })
        {
            await _world.Integrity().RecordEventAsync(new RecordIntegrityEventRequest(_session.Id, started.AttemptId, started.SessionToken,
                IntegrityEventType.TabSwitched, $"Left the exam for {seconds} seconds."), CancellationToken.None);
        }

        _world.SignInAs(_world.InvigilatorOne);
        await _world.Invigilation().ReportIncidentAsync(
            new ReportIncidentRequest(_session.Id, _world.Alice.Id, IncidentCategory.SuspectedMisconduct, "Phone on the desk."), CancellationToken.None);
    }

    [Fact]
    public async Task GetReportAsync_ExamOfficer_SeesEveryFlagAndIncidentPerStudent()
    {
        await FlaggedExamAsync();
        _world.SignInAs(_world.Officer);

        var report = await _world.ConductReports().GetReportAsync(_session.Id, CancellationToken.None);

        var alice = Assert.Single(report!.Students);
        Assert.Equal(_world.Alice.Id, alice.StudentId);
        Assert.Equal(2, alice.Flags.Count);
        Assert.Single(alice.Incidents);
        Assert.True(alice.NeedsDecision);
        // The exam is still running here, so the officer reads the report but cannot decide yet.
        Assert.False(report.IsOver);
        Assert.False(report.CanDecide);
        Assert.Equal(1, report.AwaitingDecision);
    }

    [Fact]
    public async Task GetReportAsync_AssignedInvigilator_CanReadButNotDecide()
    {
        await FlaggedExamAsync();
        _world.SignInAs(_world.InvigilatorOne);

        var report = await _world.ConductReports().GetReportAsync(_session.Id, CancellationToken.None);
        var decided = await _world.ConductReports().DecideAsync(
            new DecideConductRequest(_session.Id, _world.Alice.Id, IntegrityOutcome.Warning, "Spoke to her."), CancellationToken.None);

        Assert.NotNull(report);
        Assert.False(report.CanDecide);
        Assert.False(decided.Succeeded);
    }

    [Fact]
    public async Task GetReportAsync_OtherInvigilatorOrLecturer_GetsNothing()
    {
        await FlaggedExamAsync();

        _world.SignInAs(_world.InvigilatorTwo);
        var asOtherInvigilator = await _world.ConductReports().GetReportAsync(_session.Id, CancellationToken.None);
        _world.SignInAs(_world.Lecturer);
        var asLecturer = await _world.ConductReports().GetReportAsync(_session.Id, CancellationToken.None);

        Assert.Null(asOtherInvigilator);
        Assert.Null(asLecturer);
    }

    [Fact]
    public async Task DecideAsync_ExamOfficer_RecordsThenChangesTheDecisionWithoutTouchingMarks()
    {
        await FlaggedExamAsync();
        _world.SignInAs(_world.Officer);
        var tooEarly = await _world.ConductReports().DecideAsync(
            new DecideConductRequest(_session.Id, _world.Alice.Id, IntegrityOutcome.Warning, "Phone visible; warned."), CancellationToken.None);
        Assert.False(tooEarly.Succeeded);
        _world.Clock.Now = NineAm.AddMinutes(121);
        // The background job submits exams whose time ran out within seconds; this is that job's run.
        await _world.Attempts().SubmitExpiredAttemptsAsync(CancellationToken.None);
        _world.SignInAs(_world.Officer);

        await _world.ConductReports().DecideAsync(
            new DecideConductRequest(_session.Id, _world.Alice.Id, IntegrityOutcome.Warning, "Phone visible; warned."), CancellationToken.None);
        var changed = await _world.ConductReports().DecideAsync(
            new DecideConductRequest(_session.Id, _world.Alice.Id, IntegrityOutcome.Referred, "Second phone found."), CancellationToken.None);
        var report = await _world.ConductReports().GetReportAsync(_session.Id, CancellationToken.None);

        Assert.True(changed.Succeeded, changed.Error);
        var decision = Assert.Single(report!.Students).Case!;
        Assert.Equal(IntegrityOutcome.Referred, decision.Outcome);
        Assert.Equal("Second phone found.", decision.Notes);
        Assert.Equal(0, report.AwaitingDecision);
        using var context = _world.Database.CreateContext();
        Assert.Equal(1, await context.IntegrityCases.CountAsync());
        Assert.Equal(2, await context.AuditEntries.CountAsync(e => e.EntityType == nameof(IntegrityCase)));
        Assert.Empty(context.ResultEntries);
    }

    [Fact]
    public async Task DecideAsync_WithoutReason_IsRefused()
    {
        await FlaggedExamAsync();
        _world.SignInAs(_world.Officer);

        var decided = await _world.ConductReports().DecideAsync(
            new DecideConductRequest(_session.Id, _world.Alice.Id, IntegrityOutcome.NoAction, "  "), CancellationToken.None);

        Assert.False(decided.Succeeded);
    }

    [Fact]
    public async Task ListAsync_ExamOfficer_CountsStudentsWaitingForADecision()
    {
        await FlaggedExamAsync();
        _world.SignInAs(_world.Officer);

        var summary = Assert.Single(await _world.ConductReports().ListAsync(CancellationToken.None));
        var marks = await _world.ConductReports().MarksForSessionAsync(_session.Id, CancellationToken.None);

        Assert.Equal(1, summary.StudentsConcerned);
        Assert.Equal(2, summary.Flags);
        Assert.Equal(1, summary.Incidents);
        Assert.Equal(1, summary.AwaitingDecision);
        Assert.Equal(2, marks[_world.Alice.Id].Flags);
    }

    [Fact]
    public async Task StudentRecord_ExamOfficer_ShowsTheExamWithFlagsAndIncidents()
    {
        await FlaggedExamAsync();
        _world.SignInAs(_world.Officer);

        var record = await _world.StudentRecords().GetAsync(_world.Alice.Id, CancellationToken.None);
        _world.SignInAs(_world.Lecturer);
        var asLecturer = await _world.StudentRecords().GetAsync(_world.Alice.Id, CancellationToken.None);

        var exam = Assert.Single(record!.Exams, e => e.SessionId == _session.Id);
        Assert.Equal(StudentExamStatus.Writing, exam.Status);
        Assert.Equal(2, exam.Flags);
        Assert.Equal(1, exam.Incidents);
        Assert.Null(asLecturer);
    }

    [Fact]
    public async Task Search_FindsOnlyWhatEachRoleMayOpen()
    {
        await FlaggedExamAsync();

        _world.SignInAs(_world.Officer);
        var officer = await _world.Search().SearchAsync("alice", CancellationToken.None);
        _world.SignInAs(_world.Alice);
        var studentForPeople = await _world.Search().SearchAsync("bob", CancellationToken.None);
        var studentForExams = await _world.Search().SearchAsync(_world.Programming.Code, CancellationToken.None);
        _world.SignInAs(_world.Carol);
        var otherStudent = await _world.Search().SearchAsync(_world.Programming.Code, CancellationToken.None);

        Assert.Contains(officer, h => h.Target == SearchTarget.StudentRecord && h.Id == _world.Alice.Id);
        Assert.Empty(studentForPeople);
        Assert.Contains(studentForExams, h => h.Group == "Exams" && h.Id == _session.Id.ToString());
        Assert.Empty(otherStudent);
    }

    public void Dispose() => _world.Dispose();
}
