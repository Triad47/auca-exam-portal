using AucaExamPortal.Application.Home;
using AucaExamPortal.Domain.QuestionBank;
using AucaExamPortal.Domain.Results;

namespace AucaExamPortal.UnitTests.Home;

public sealed class HomeServiceTests : IDisposable
{
    private readonly TestWorld _world = new();

    [Fact]
    public async Task GetAsync_SignedOut_ReturnsNothing()
    {
        var home = await _world.Home().GetAsync(CancellationToken.None);

        Assert.Null(home);
    }

    [Fact]
    public async Task GetAsync_StudentDuringOpenExam_LeadsWithEnterExamRoom()
    {
        var (_, sessionId) = await _world.AddPublishedExamAsync(QuestionType.TrueFalse);
        _world.Clock.Now = TestWorld.Today.AddHours(1).AddMinutes(5);
        _world.SignInAs(_world.Alice);

        var home = await _world.Home().GetAsync(CancellationToken.None);

        Assert.Equal("Enter exam room", home!.NextStep.ActionText);
        Assert.Equal(new HomeLink(HomeDestination.ExamRoom, sessionId.ToString()), home.NextStep.Link);
        Assert.Equal("Exam open now", Assert.Single(home.Tasks).Title);
    }

    [Fact]
    public async Task GetAsync_StudentNotEnrolledInTheCourse_DoesNotSeeTheOpenExam()
    {
        await _world.AddPublishedExamAsync(QuestionType.TrueFalse);
        _world.Clock.Now = TestWorld.Today.AddHours(1).AddMinutes(5);
        _world.SignInAs(_world.Carol);

        var home = await _world.Home().GetAsync(CancellationToken.None);

        Assert.Null(home!.NextStep.ActionText);
        Assert.Empty(home.Tasks);
        Assert.Empty(home.Events);
    }

    [Fact]
    public async Task GetAsync_StudentBeforeExamOpens_NamesTheNextExamWithoutAnAction()
    {
        await _world.AddPublishedExamAsync(QuestionType.TrueFalse);
        _world.SignInAs(_world.Alice);

        var home = await _world.Home().GetAsync(CancellationToken.None);

        Assert.Null(home!.NextStep.ActionText);
        Assert.Equal("Your next exam is SENG 2111 Final exam on Wed 18 Nov at 09:00 in Hall A.", home.NextStep.Sentence);
    }

    [Fact]
    public async Task GetAsync_LecturerWithUpcomingSessionAndNoExam_AsksToCreateTheExam()
    {
        _world.Programming.AssignLecturer(_world.Lecturer.Id);
        _world.AddSession(_world.Programming, TestWorld.Today.AddDays(5), 120, _world.HallA);
        _world.SignInAs(_world.Lecturer);

        var home = await _world.Home().GetAsync(CancellationToken.None);

        Assert.Equal("Create exam", home!.NextStep.ActionText);
        Assert.Equal(HomeDestination.CreateExam, home.NextStep.Link!.Destination);
        Assert.Contains(home.Tasks, t => t.Title == "Exam to create" && t.Status == "5 days left");
    }

    [Fact]
    public async Task GetAsync_OtherLecturer_SeesNothingFromAnotherLecturersCourse()
    {
        _world.Programming.AssignLecturer(_world.Lecturer.Id);
        _world.AddSession(_world.Programming, TestWorld.Today.AddDays(5), 120, _world.HallA);
        _world.SignInAs(_world.OtherLecturer);

        var home = await _world.Home().GetAsync(CancellationToken.None);

        Assert.Null(home!.NextStep.ActionText);
        Assert.Empty(home.Tasks);
        Assert.Empty(home.Events);
        Assert.Empty(home.Table!.Rows);
    }

    [Fact]
    public async Task GetAsync_ExamOfficerWithOpenAppeal_LeadsWithDecideAppeals()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddDays(-3), 120, _world.HallA);
        _world.Database.Context.Appeals.Add(new Appeal(session.Id, _world.Alice.Id, "Question 4 was marked wrong.", TestWorld.Today.AddHours(-2)));
        await _world.Database.Context.SaveChangesAsync();
        _world.SignInAs(_world.Officer);

        var home = await _world.Home().GetAsync(CancellationToken.None);

        Assert.Equal("Decide appeals", home!.NextStep.ActionText);
        var task = Assert.Single(home.Tasks, t => t.Title == "Appeals waiting for a decision");
        Assert.Equal(1, task.Count);
        Assert.True(task.IsNew);
    }

    [Fact]
    public async Task GetAsync_InvigilatorAssignedToLiveSession_LeadsWithLiveMonitor()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddMinutes(-30), 120, _world.HallA, _world.InvigilatorOne);
        _world.SignInAs(_world.InvigilatorOne);

        var home = await _world.Home().GetAsync(CancellationToken.None);

        Assert.Equal("Open live monitor", home!.NextStep.ActionText);
        Assert.Equal(new HomeLink(HomeDestination.LiveMonitor, session.Id.ToString()), home.NextStep.Link);
    }

    [Fact]
    public async Task GetAsync_InvigilatorNotAssigned_DoesNotSeeTheLiveSession()
    {
        _world.AddSession(_world.Programming, TestWorld.Today.AddMinutes(-30), 120, _world.HallA, _world.InvigilatorOne);
        _world.SignInAs(_world.InvigilatorTwo);

        var home = await _world.Home().GetAsync(CancellationToken.None);

        Assert.Null(home!.NextStep.ActionText);
        Assert.Empty(home.Tasks);
        Assert.Empty(home.Events);
    }

    public void Dispose() => _world.Dispose();
}
