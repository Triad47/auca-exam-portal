using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.QuestionBank;
using AucaExamPortal.Domain.Scheduling;
using AucaExamPortal.Domain.Users;

namespace AucaExamPortal.UnitTests.Users;

public sealed class AdministratorAccessTests : IDisposable
{
    private readonly TestWorld _world = new();
    private readonly ExamSession _session;

    public AdministratorAccessTests()
    {
        _session = _world.AddSession(_world.Programming, TestWorld.Today.AddMinutes(30), 120, _world.HallA, _world.InvigilatorOne);
        var admin = _world.Database.AddUser("admin@auca.ac.rw");
        _world.Users.SetRole(admin.Id, Roles.Administrator);
        _world.SignInAs(admin);
    }

    [Fact]
    public void Grants_Administrator_HoldsEveryStaffRoleButNotStudent()
    {
        Assert.All(Roles.GrantedToAdministrators, role => Assert.True(Roles.Grants(Roles.Administrator, role)));
        Assert.False(Roles.Grants(Roles.Administrator, Roles.Student));
        Assert.False(Roles.Grants(Roles.Lecturer, Roles.ExamOfficer));
    }

    [Fact]
    public async Task Courses_Administrator_TeachesEveryCourse()
    {
        var taught = await _world.Courses().ListTaughtByCurrentUserAsync(CancellationToken.None);

        Assert.Contains(taught, c => c.Id == _world.Programming.Id);
        Assert.Contains(taught, c => c.Id == _world.Databases.Id);
        Assert.True(await _world.Courses().CanTeachAsync(_world.Databases.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Invigilation_Administrator_CanRunASessionTheyAreNotAssignedTo()
    {
        var sessions = await _world.Schedule().ListAssignedToCurrentInvigilatorAsync(CancellationToken.None);
        var saved = await _world.Invigilation().SaveAttendanceAsync(_session.Id,
            [new AttendanceMark(_world.Alice.Id, AttendanceStatus.Present)], CancellationToken.None);

        Assert.Contains(sessions, s => s.Id == _session.Id);
        Assert.True(saved.Succeeded, saved.Error);
    }

    [Fact]
    public async Task Moderation_Administrator_StillCannotApproveTheirOwnQuestion()
    {
        var questionId = (await _world.Questions().CreateAsync(
            QuestionBank.QuestionBankServiceTests.Request(_world.Programming.Id, QuestionType.MultipleChoice), CancellationToken.None)).Value;
        await _world.Questions().SubmitAsync(questionId, CancellationToken.None);

        var decided = await _world.Moderation().DecideAsync(questionId, approve: true, null, CancellationToken.None);

        Assert.False(decided.Succeeded);
    }

    public void Dispose() => _world.Dispose();
}
