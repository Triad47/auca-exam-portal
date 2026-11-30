using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Scheduling;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.Integrity;

public sealed class InvigilationServiceTests : IDisposable
{
    private readonly TestWorld _world = new();
    private readonly ExamSession _session;

    public InvigilationServiceTests()
    {
        _session = _world.AddSession(_world.Programming, TestWorld.Today.AddMinutes(30), 120, _world.HallA, _world.InvigilatorOne);
    }

    [Fact]
    public async Task SaveAttendanceAsync_AssignedInvigilator_SavesAndLaterMarkReplacesEarlier()
    {
        _world.SignInAs(_world.InvigilatorOne);

        await _world.Invigilation().SaveAttendanceAsync(_session.Id,
            [new AttendanceMark(_world.Alice.Id, AttendanceStatus.Present), new AttendanceMark(_world.Bob.Id, AttendanceStatus.Absent)], CancellationToken.None);
        var saved = await _world.Invigilation().SaveAttendanceAsync(_session.Id,
            [new AttendanceMark(_world.Bob.Id, AttendanceStatus.Late)], CancellationToken.None);

        Assert.True(saved.Succeeded, saved.Error);
        var records = await _world.Database.CreateContext().AttendanceRecords.OrderBy(a => a.StudentId == _world.Alice.Id ? 0 : 1).ToListAsync();
        Assert.Equal(2, records.Count);
        Assert.Equal(AttendanceStatus.Present, records[0].Status);
        Assert.Equal(AttendanceStatus.Late, records[1].Status);
    }

    [Fact]
    public async Task SaveAttendanceAsync_InvigilatorNotAssigned_IsRefused()
    {
        _world.SignInAs(_world.InvigilatorTwo);

        var saved = await _world.Invigilation().SaveAttendanceAsync(_session.Id,
            [new AttendanceMark(_world.Alice.Id, AttendanceStatus.Present)], CancellationToken.None);

        Assert.False(saved.Succeeded);
        Assert.Empty(_world.Database.CreateContext().AttendanceRecords);
    }

    [Fact]
    public async Task SaveAttendanceAsync_StudentNotEnrolledInTheCourse_IsRefused()
    {
        _world.SignInAs(_world.InvigilatorOne);

        var saved = await _world.Invigilation().SaveAttendanceAsync(_session.Id,
            [new AttendanceMark(_world.Carol.Id, AttendanceStatus.Present)], CancellationToken.None);

        Assert.False(saved.Succeeded);
    }

    [Fact]
    public async Task SaveAttendanceAsync_MoreThanAnHourBeforeStart_IsRefused()
    {
        var later = _world.AddSession(_world.Databases, TestWorld.Today.AddHours(3), 60, _world.SmallRoom, _world.InvigilatorOne);
        _world.SignInAs(_world.InvigilatorOne);

        var saved = await _world.Invigilation().SaveAttendanceAsync(later.Id,
            [new AttendanceMark(_world.Alice.Id, AttendanceStatus.Present)], CancellationToken.None);

        Assert.False(saved.Succeeded);
        Assert.StartsWith("Attendance opens one hour before the exam", saved.Error);
    }

    [Fact]
    public async Task GetAttendanceAsync_StudentOpenedTheExam_ShowsTheActivityButNoMark()
    {
        _world.SignInAs(_world.InvigilatorOne);

        var sheet = await _world.Invigilation().GetAttendanceAsync(_session.Id, CancellationToken.None);

        Assert.True(sheet.Succeeded, sheet.Error);
        Assert.Equal(2, sheet.Value.Rows.Count);
        Assert.All(sheet.Value.Rows, r => Assert.Null(r.Status));
        Assert.Equal(2, sheet.Value.NotMarked);
    }

    [Fact]
    public async Task ReportIncidentAsync_AssignedInvigilator_SavesAReportTheExamOfficeCanRead()
    {
        _world.SignInAs(_world.InvigilatorOne);

        var reported = await _world.Invigilation().ReportIncidentAsync(
            new ReportIncidentRequest(_session.Id, _world.Bob.Id, IncidentCategory.SuspectedMisconduct, "  Phone on the desk during the exam. Removed it.  "),
            CancellationToken.None);
        _world.SignInAs(_world.Officer);
        var log = await _world.Invigilation().GetIncidentsAsync(_session.Id, CancellationToken.None);

        Assert.True(reported.Succeeded, reported.Error);
        var incident = Assert.Single(log.Value.Incidents);
        Assert.Equal("Phone on the desk during the exam. Removed it.", incident.Description);
        Assert.Equal("bob@auca.ac.rw", incident.StudentName);
        Assert.Equal(IncidentCategory.SuspectedMisconduct, incident.Category);
    }

    [Fact]
    public async Task ReportIncidentAsync_InvigilatorNotAssigned_IsRefused()
    {
        _world.SignInAs(_world.InvigilatorTwo);

        var reported = await _world.Invigilation().ReportIncidentAsync(
            new ReportIncidentRequest(_session.Id, null, IncidentCategory.Disruption, "Noise outside."), CancellationToken.None);

        Assert.False(reported.Succeeded);
        Assert.Empty(_world.Database.CreateContext().IncidentReports);
    }

    [Fact]
    public async Task GetIncidentsAsync_Student_IsRefused()
    {
        _world.SignInAs(_world.Alice);

        var log = await _world.Invigilation().GetIncidentsAsync(_session.Id, CancellationToken.None);

        Assert.False(log.Succeeded);
    }

    [Fact]
    public async Task IntegrityDefaults_SaveAsync_NotAdministrator_IsRefused()
    {
        _world.SignInAs(_world.Officer);

        var saved = await _world.IntegrityDefaults().SaveAsync(new IntegrityDefaultsDto(IntegrityPresetLevel.High, null), CancellationToken.None);

        Assert.False(saved.Succeeded);
    }

    [Fact]
    public async Task IntegrityDefaults_SaveAsync_InvalidNetwork_IsRefused()
    {
        SignInAsAdministrator();

        var saved = await _world.IntegrityDefaults().SaveAsync(new IntegrityDefaultsDto(IntegrityPresetLevel.Medium, "campus wifi"), CancellationToken.None);

        Assert.False(saved.Succeeded);
        Assert.Contains("10.20.0.0/16", saved.Error);
    }

    [Fact]
    public async Task GetPolicyForSessionAsync_SessionWithoutOwnSettings_UsesTheAdministratorDefault()
    {
        SignInAsAdministrator();
        await _world.IntegrityDefaults().SaveAsync(new IntegrityDefaultsDto(IntegrityPresetLevel.High, "10.20.0.0/16"), CancellationToken.None);

        var policy = await _world.Integrity().GetPolicyForSessionAsync(_session.Id, CancellationToken.None);

        Assert.Equal(IntegrityPresetLevel.High, policy!.PresetLevel);
        Assert.Equal(3, policy.MaxTabSwitchesAllowed);
        Assert.True(policy.RequireIpMatch);
        Assert.Equal("10.20.0.0/16", policy.AllowedIpRange);
    }

    private void SignInAsAdministrator()
    {
        var admin = _world.Database.AddUser("admin@auca.ac.rw");
        _world.Users.SetRole(admin.Id, Roles.Administrator);
        _world.SignInAs(admin);
    }

    [Fact]
    public async Task SaveAttendanceAsync_ThreeDaysAfterTheEnd_IsClosed()
    {
        _world.SignInAs(_world.InvigilatorOne);
        _world.Clock.Now = _session.StartsAt.AddMinutes(120).AddDays(3).AddMinutes(1);

        var saved = await _world.Invigilation().SaveAttendanceAsync(_session.Id,
            [new AttendanceMark(_world.Alice.Id, AttendanceStatus.Present)], CancellationToken.None);

        Assert.False(saved.Succeeded);
        Assert.Contains("closed three days after", saved.Error);
    }

    public void Dispose() => _world.Dispose();
}
