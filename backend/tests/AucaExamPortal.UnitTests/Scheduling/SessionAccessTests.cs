using AucaExamPortal.Domain.Scheduling;

namespace AucaExamPortal.UnitTests.Scheduling;

public sealed class SessionAccessTests : IDisposable
{
    private readonly TestWorld _world = new();

    [Fact]
    public async Task GetForCurrentStudentAsync_UnenrolledStudent_CannotReadSession()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(1), 60, _world.HallA);
        _world.SignInAs(_world.Carol);
        Assert.Null(await _world.Schedule().GetForCurrentStudentAsync(session.Id, CancellationToken.None));
        _world.SignInAs(_world.Lecturer);
        Assert.Null(await _world.Schedule().GetForCurrentStudentAsync(session.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetForCurrentStudentAsync_ExtraTime_ReturnsPersonalEndAfterBaseEnd()
    {
        var session = _world.AddSession(_world.Programming, TestWorld.Today.AddHours(1), 60, _world.HallA);
        _world.Database.Context.Accommodations.Add(new Accommodation(_world.Alice.Id, 50, "Extra time"));
        await _world.Database.Context.SaveChangesAsync();
        _world.Clock.Now = TestWorld.Today.AddMinutes(130);
        _world.SignInAs(_world.Alice);
        var accessible = await _world.Schedule().GetForCurrentStudentAsync(session.Id, CancellationToken.None);
        Assert.NotNull(accessible);
        Assert.Equal(TestWorld.Today.AddMinutes(150), accessible.EndsAt);
        _world.SignInAs(_world.Lecturer);
        Assert.Empty(await _world.Schedule().ListForCurrentLecturerAsync(CancellationToken.None));
        _world.Programming.AssignLecturer(_world.Lecturer.Id);
        await _world.Database.Context.SaveChangesAsync();
        Assert.Single(await _world.Schedule().ListForCurrentLecturerAsync(CancellationToken.None));
    }

    public void Dispose() => _world.Dispose();
}
