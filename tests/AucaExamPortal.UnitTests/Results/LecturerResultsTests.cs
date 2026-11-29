using AucaExamPortal.Domain.Results;
using AucaExamPortal.Domain.Scheduling;

namespace AucaExamPortal.UnitTests.Results;

public sealed class LecturerResultsTests : IDisposable
{
    private readonly TestWorld _world = new();
    private readonly ExamSession _session;

    public LecturerResultsTests()
    {
        _world.Programming.AssignLecturer(_world.Lecturer.Id);
        _world.Databases.AssignLecturer(_world.OtherLecturer.Id);
        _session = _world.AddSession(_world.Programming, TestWorld.Today.AddDays(-3), 120, _world.HallA);
        var first = new ResultEntry(ResultChain.GenesisHash, _session.Id, _world.Alice.Id, 85, 100, TestWorld.Today.AddDays(-2), _world.Lecturer.Id, "Graded");
        _world.Database.Context.ResultEntries.Add(first);
        _world.Database.Context.SaveChanges();
        _world.Database.Context.Appeals.Add(new Appeal(_session.Id, _world.Alice.Id, "Question 2 deserves more marks.", TestWorld.Today.AddDays(-1)));
        _world.Database.Context.SaveChanges();
    }

    [Fact]
    public async Task ListForCurrentLecturerAsync_OwnCourse_CountsMarksAverageAndGrades()
    {
        _world.SignInAs(_world.Lecturer);

        var sessions = await _world.Results().ListForCurrentLecturerAsync(CancellationToken.None);

        var summary = Assert.Single(sessions);
        Assert.Equal(1, summary.MarksIn);
        Assert.Equal(2, summary.Students);
        Assert.Equal(85.0m, summary.AveragePercentage);
        Assert.Equal(1, summary.Grades.Single(g => g.Grade == "A").Count);
        Assert.Null(summary.PublishedAt);
    }

    [Fact]
    public async Task GetSessionResultsForCurrentLecturerAsync_AnotherLecturersCourse_ReturnsNothing()
    {
        _world.SignInAs(_world.OtherLecturer);

        var results = await _world.Results().GetSessionResultsForCurrentLecturerAsync(_session.Id, CancellationToken.None);

        Assert.Null(results);
        Assert.Empty(await _world.Results().ListForCurrentLecturerAsync(CancellationToken.None));
    }

    [Fact]
    public async Task ListAppealsForCurrentLecturerAsync_OnlyShowsAppealsOnOwnCourses()
    {
        _world.SignInAs(_world.Lecturer);
        var own = await _world.Appeals().ListForCurrentLecturerAsync(CancellationToken.None);
        _world.SignInAs(_world.OtherLecturer);
        var other = await _world.Appeals().ListForCurrentLecturerAsync(CancellationToken.None);

        Assert.Equal("Question 2 deserves more marks.", Assert.Single(own).Reason);
        Assert.Empty(other);
    }

    public void Dispose() => _world.Dispose();
}
