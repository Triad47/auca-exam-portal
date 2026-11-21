using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.Scheduling;

public sealed class ScheduleServiceTests : IDisposable
{
    private static readonly DateTimeOffset NineAm = TestWorld.Today.AddDays(7).AddHours(1);

    private readonly TestWorld _world = new();

    public ScheduleServiceTests() => _world.SignInAs(_world.Officer);

    [Fact]
    public async Task CreateSessionAsync_NoClashes_SchedulesAndEmailsEveryEnrolledStudent()
    {
        var created = await _world.Schedule().CreateSessionAsync(Request(_world.Programming.Id, NineAm, 120), CancellationToken.None);

        Assert.True(created.Succeeded, created.Error);
        var emails = await _world.Database.CreateContext().EmailMessages.Select(m => m.To).ToListAsync();
        Assert.Equal(["alice@auca.ac.rw", "bob@auca.ac.rw"], emails.Order());
    }

    [Fact]
    public async Task CreateSessionAsync_RoomAlreadyBooked_IsRejected()
    {
        _world.AddSession(_world.Databases, NineAm.AddHours(1), 120, _world.HallA);

        var created = await _world.Schedule().CreateSessionAsync(Request(_world.Programming.Id, NineAm, 120), CancellationToken.None);

        Assert.False(created.Succeeded);
        Assert.Contains("Hall A is already booked", created.Error);
    }

    [Fact]
    public async Task CreateSessionAsync_InvigilatorAlreadyAssigned_IsRejected()
    {
        var otherRoom = new Room("Hall B", 100);
        _world.Database.Context.Rooms.Add(otherRoom);
        _world.Database.Context.SaveChanges();
        _world.AddSession(_world.Databases, NineAm, 60, otherRoom, _world.InvigilatorOne);

        var created = await _world.Schedule().CreateSessionAsync(
            Request(_world.Programming.Id, NineAm.AddMinutes(30), 60, _world.InvigilatorOne.Id), CancellationToken.None);

        Assert.False(created.Succeeded);
        Assert.Contains("invigilator is already assigned", created.Error);
    }

    [Fact]
    public async Task CreateSessionAsync_SharedStudentSitsAnotherExamAtTheSameTime_IsRejected()
    {
        var otherRoom = new Room("Hall B", 100);
        _world.Database.Context.Rooms.Add(otherRoom);
        _world.Database.Context.SaveChanges();
        _world.AddSession(_world.Databases, NineAm, 120, otherRoom);

        var created = await _world.Schedule().CreateSessionAsync(Request(_world.Programming.Id, NineAm.AddHours(1), 120), CancellationToken.None);

        Assert.False(created.Succeeded);
        Assert.Contains("1 student in SENG 2111 also sits INSY 2312", created.Error);
    }

    [Fact]
    public async Task CreateSessionAsync_BackToBackExams_AreAllowedWithoutExtraTime()
    {
        var otherRoom = new Room("Hall B", 100);
        _world.Database.Context.Rooms.Add(otherRoom);
        _world.Database.Context.SaveChanges();
        _world.AddSession(_world.Databases, NineAm, 120, otherRoom);

        var created = await _world.Schedule().CreateSessionAsync(Request(_world.Programming.Id, NineAm.AddHours(2.5), 120), CancellationToken.None);

        Assert.True(created.Succeeded, created.Error);
    }

    [Fact]
    public async Task CreateSessionAsync_ClashOnlyBecauseOfExtraTime_IsRejected()
    {
        var otherRoom = new Room("Hall B", 100);
        _world.Database.Context.Rooms.Add(otherRoom);
        _world.Database.Context.Accommodations.Add(new Accommodation(_world.Alice.Id, 50, "Extended time"));
        _world.Database.Context.SaveChanges();
        _world.AddSession(_world.Databases, NineAm, 120, otherRoom);

        // Alice's 2 hour exam ends at 12:00 with 50% extra time, so a 11:30 start clashes for her.
        var created = await _world.Schedule().CreateSessionAsync(Request(_world.Programming.Id, NineAm.AddHours(2.5), 120), CancellationToken.None);

        Assert.False(created.Succeeded);
        Assert.Contains("counting any extra time", created.Error);
    }

    [Fact]
    public async Task CreateSessionAsync_RoomSmallerThanClass_IsRejected()
    {
        var created = await _world.Schedule().CreateSessionAsync(
            new CreateSessionRequest(_world.Programming.Id, "Final exam", NineAm, 120, _world.SmallRoom.Id, []), CancellationToken.None);

        Assert.False(created.Succeeded);
        Assert.Contains("Room 12 seats 1, but SENG 2111 has 2 students", created.Error);
    }

    [Fact]
    public async Task CreateSessionAsync_StartInThePast_IsRejected()
    {
        var created = await _world.Schedule().CreateSessionAsync(
            Request(_world.Programming.Id, TestWorld.Today.AddHours(-1), 60), CancellationToken.None);

        Assert.False(created.Succeeded);
        Assert.Contains("in the past", created.Error);
    }

    [Fact]
    public async Task ListUpcomingForCurrentStudentAsync_StudentWithExtraTime_SeesTheirOwnLaterEndTime()
    {
        _world.Database.Context.Accommodations.Add(new Accommodation(_world.Alice.Id, 25, "Extended time"));
        _world.Database.Context.SaveChanges();
        _world.AddSession(_world.Programming, NineAm, 120, _world.HallA);
        _world.SignInAs(_world.Alice);

        var sessions = await _world.Schedule().ListUpcomingForCurrentStudentAsync(CancellationToken.None);

        var session = Assert.Single(sessions, s => s.CourseCode == "SENG 2111");
        Assert.Equal(NineAm.AddMinutes(150), session.EndsAt);
    }

    [Fact]
    public async Task ListUpcomingForCurrentStudentAsync_ExamForAnotherCourse_IsNotShown()
    {
        _world.AddSession(_world.Databases, NineAm, 120, _world.HallA);
        _world.SignInAs(_world.Bob);

        var sessions = await _world.Schedule().ListUpcomingForCurrentStudentAsync(CancellationToken.None);

        Assert.Empty(sessions);
    }

    [Fact]
    public void KigaliTimeFromLocal_NineInTheMorningInKigali_IsSevenUtc()
    {
        var moment = Application.KigaliTime.FromLocal(new DateTime(2026, 11, 25, 9, 0, 0));

        Assert.Equal(new DateTimeOffset(2026, 11, 25, 7, 0, 0, TimeSpan.Zero), moment);
        Assert.Equal(TimeSpan.Zero, moment.Offset);
    }

    public void Dispose() => _world.Dispose();

    private CreateSessionRequest Request(int courseId, DateTimeOffset startsAt, int minutes, params string[] invigilatorIds) =>
        new(courseId, "Final exam", startsAt, minutes, _world.HallA.Id, invigilatorIds);
}
