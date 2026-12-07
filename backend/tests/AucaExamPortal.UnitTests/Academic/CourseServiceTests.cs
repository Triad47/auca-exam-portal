using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Domain.Academic;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.Academic;

public sealed class CourseServiceTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 11, 18, 9, 30, 0, TimeSpan.Zero);

    private readonly TestDatabase _database = new();
    private readonly FakeCurrentUser _currentUser = new("admin-id", "admin@auca.ac.rw");
    private readonly int _departmentId;

    public CourseServiceTests()
    {
        var faculty = new Faculty("Faculty of Information Technology");
        _database.Context.Faculties.Add(faculty);
        _database.Context.SaveChanges();

        var department = new Department(faculty.Id, "Software Engineering");
        _database.Context.Departments.Add(department);
        _database.Context.SaveChanges();
        _departmentId = department.Id;
    }

    [Fact]
    public async Task CreateAsync_NewCourse_SavesItWithTheNormalizedCode()
    {
        var created = await CreateService().CreateAsync(
            new CreateCourseRequest(_departmentId, " seng  3111", "Software Testing", 3), CancellationToken.None);

        Assert.True(created.Succeeded);
        var saved = await _database.CreateContext().Courses.SingleAsync(c => c.Id == created.Value);
        Assert.Equal("SENG 3111", saved.Code);
        Assert.Equal("Software Testing", saved.Title);
        Assert.Equal(3, saved.Credits);
    }

    [Fact]
    public async Task ListAllAsync_SearchAcrossPages_FindsOnlyMatchingCourses()
    {
        for (var number = 1; number <= 30; number++)
        {
            AddCourse($"SENG {number:000}");
        }

        var courses = await CreateService().ListAllAsync(1, CancellationToken.None, "seng 030");

        Assert.Equal(1, courses.TotalCount);
        Assert.Equal("SENG 030", Assert.Single(courses.Items).Code);
    }

    [Fact]
    public async Task CreateAsync_NewCourse_RecordsWhoCreatedItAndWhen()
    {
        var created = await CreateService().CreateAsync(
            new CreateCourseRequest(_departmentId, "SENG 3111", "Software Testing", 3), CancellationToken.None);

        var entry = await _database.CreateContext().AuditEntries.SingleAsync();
        Assert.Equal("CourseCreated", entry.Action);
        Assert.Equal(created.Value.ToString(), entry.EntityId);
        Assert.Equal("admin-id", entry.UserId);
        Assert.Equal("admin@auca.ac.rw", entry.UserName);
        Assert.Equal(Now, entry.OccurredAt);
    }

    [Fact]
    public async Task CreateAsync_CodeAlreadyUsedWithDifferentSpacingAndCase_FailsWithoutSaving()
    {
        var service = CreateService();
        await service.CreateAsync(new CreateCourseRequest(_departmentId, "SENG 3111", "Software Testing", 3), CancellationToken.None);

        var duplicate = await service.CreateAsync(
            new CreateCourseRequest(_departmentId, "seng 3111 ", "Another Course", 4), CancellationToken.None);

        Assert.False(duplicate.Succeeded);
        Assert.Equal("A course with the code SENG 3111 already exists. Use a different code.", duplicate.Error);
        Assert.Equal(1, await _database.CreateContext().Courses.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_DepartmentDoesNotExist_FailsWithoutSaving()
    {
        var created = await CreateService().CreateAsync(
            new CreateCourseRequest(_departmentId + 100, "SENG 3111", "Software Testing", 3), CancellationToken.None);

        Assert.False(created.Succeeded);
        Assert.Equal(0, await _database.CreateContext().Courses.CountAsync());
        Assert.Equal(0, await _database.CreateContext().AuditEntries.CountAsync());
    }

    [Fact]
    public async Task ListTaughtByCurrentUserAsync_TwoLecturers_ReturnsOnlyTheCurrentLecturersCourses()
    {
        var mine = _database.AddUser("mine@auca.ac.rw");
        var other = _database.AddUser("other@auca.ac.rw");
        AddCourse("SENG 2111", lecturerId: mine.Id);
        AddCourse("SENG 3215", lecturerId: other.Id);
        _currentUser.UserId = mine.Id;
        _currentUser.Role = "Lecturer";

        var courses = await CreateService().ListTaughtByCurrentUserAsync(CancellationToken.None);

        var course = Assert.Single(courses);
        Assert.Equal("SENG 2111", course.Code);
    }

    [Fact]
    public async Task ListEnrolledForCurrentUserAsync_TwoStudents_ReturnsOnlyTheCurrentStudentsCourses()
    {
        var mine = _database.AddUser("me@auca.ac.rw");
        var other = _database.AddUser("classmate@auca.ac.rw");
        AddCourse("SENG 2111", studentId: mine.Id);
        AddCourse("INSY 2312", studentId: other.Id);
        _currentUser.UserId = mine.Id;

        var courses = await CreateService().ListEnrolledForCurrentUserAsync(CancellationToken.None);

        var course = Assert.Single(courses);
        Assert.Equal("SENG 2111", course.Code);
    }

    [Fact]
    public async Task ListTaughtByCurrentUserAsync_SignedOut_ReturnsNothing()
    {
        var lecturer = _database.AddUser("lecturer@auca.ac.rw");
        AddCourse("SENG 2111", lecturerId: lecturer.Id);
        _currentUser.UserId = null;

        var courses = await CreateService().ListTaughtByCurrentUserAsync(CancellationToken.None);

        Assert.Empty(courses);
    }

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task CanTeachAsync_AssignedLecturerOnly_ReturnsTrueForOwnCourse()
    {
        var lecturer = _database.AddUser("assigned@auca.ac.rw");
        AddCourse("SENG 4111", lecturerId: lecturer.Id);
        var courseId = await _database.Context.Courses.Select(c => c.Id).SingleAsync();
        _currentUser.UserId = lecturer.Id;
        _currentUser.Role = "Lecturer";
        Assert.True(await CreateService().CanTeachAsync(courseId, CancellationToken.None));
        Assert.False(await CreateService().CanTeachAsync(courseId + 100, CancellationToken.None));
        _currentUser.Role = "Student";
        Assert.False(await CreateService().CanTeachAsync(courseId, CancellationToken.None));
        Assert.Empty(await CreateService().ListTaughtByCurrentUserAsync(CancellationToken.None));
        _currentUser.Role = "Lecturer";
        _currentUser.UserId = "unassigned-user";
        Assert.False(await CreateService().CanTeachAsync(courseId, CancellationToken.None));
    }

    private CourseService CreateService()
    {
        var clock = new FixedTimeProvider(Now);
        var auditLog = new AuditLog(_database.Context, _currentUser, clock);
        return new CourseService(_database.Context, _currentUser, auditLog, new FakeUserDirectory(_database.Context), clock);
    }

    private void AddCourse(string code, string? lecturerId = null, string? studentId = null)
    {
        var course = new Course(_departmentId, code, $"Course {code}", 3);
        if (lecturerId is not null)
        {
            course.AssignLecturer(lecturerId);
        }

        if (studentId is not null)
        {
            course.Enroll(studentId, Now);
        }

        _database.Context.Courses.Add(course);
        _database.Context.SaveChanges();
    }
}
