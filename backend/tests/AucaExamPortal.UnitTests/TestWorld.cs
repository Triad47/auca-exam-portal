using AucaExamPortal.Application.Attempts;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application.QuestionBank;
using AucaExamPortal.Application.Exams;
using AucaExamPortal.Application.Grading;
using AucaExamPortal.Application.Home;
using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Domain.QuestionBank;
using AucaExamPortal.Application.Notifications;
using AucaExamPortal.Application.Results;
using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Domain.Academic;
using AucaExamPortal.Domain.Scheduling;
using AucaExamPortal.Domain.Users;
using AucaExamPortal.Infrastructure.Identity;

namespace AucaExamPortal.UnitTests;

// A small university: one officer, one lecturer, two invigilators, three students,
// two courses that share student Alice, and two rooms. Services are built against it on demand.
public sealed class TestWorld : IDisposable
{
    public static readonly DateTimeOffset Today = new(2026, 11, 18, 6, 0, 0, TimeSpan.Zero);

    public TestWorld()
    {
        Users = new FakeUserDirectory(Database.Context);
        Officer = AddUser("officer@auca.ac.rw", Roles.ExamOfficer);
        Lecturer = AddUser("lecturer@auca.ac.rw", Roles.Lecturer);
        OtherLecturer = AddUser("other@auca.ac.rw", Roles.Lecturer);
        Moderator = AddUser("moderator@auca.ac.rw", Roles.Moderator);
        InvigilatorOne = AddUser("invigilator1@auca.ac.rw", Roles.Invigilator);
        InvigilatorTwo = AddUser("invigilator2@auca.ac.rw", Roles.Invigilator);
        Alice = AddUser("alice@auca.ac.rw", Roles.Student, "S001");
        Bob = AddUser("bob@auca.ac.rw", Roles.Student, "S002");
        Carol = AddUser("carol@auca.ac.rw", Roles.Student, "S003");

        var faculty = new Faculty("Faculty of Information Technology");
        Database.Context.Faculties.Add(faculty);
        Database.Context.SaveChanges();
        var department = new Department(faculty.Id, "Software Engineering");
        Database.Context.Departments.Add(department);
        Database.Context.SaveChanges();

        Programming = new Course(department.Id, "SENG 2111", "Programming", 4);
        Databases = new Course(department.Id, "INSY 2312", "Databases", 3);
        Database.Context.Courses.AddRange(Programming, Databases);
        Programming.Enroll(Alice.Id, Today);
        Programming.Enroll(Bob.Id, Today);
        Databases.Enroll(Alice.Id, Today);
        Databases.Enroll(Carol.Id, Today);

        HallA = new Room("Hall A", 100);
        SmallRoom = new Room("Room 12", 1);
        Database.Context.Rooms.AddRange(HallA, SmallRoom);
        Database.Context.ResultChainCheckpoints.Single().EnableExternalCheckpoint();
        Database.Context.SaveChanges();
    }

    public TestDatabase Database { get; } = new();

    public TestCheckpointStore Checkpoints { get; } = new();

    public FakeUserDirectory Users { get; }

    public FakeCurrentUser CurrentUser { get; } = new(null);

    public FixedTimeProvider Clock { get; } = new(Today);

    public ApplicationUser Officer { get; }

    public ApplicationUser Lecturer { get; }

    public ApplicationUser OtherLecturer { get; }

    public ApplicationUser Moderator { get; }

    public ApplicationUser InvigilatorOne { get; }

    public ApplicationUser InvigilatorTwo { get; }

    public ApplicationUser Alice { get; }

    public ApplicationUser Bob { get; }

    public ApplicationUser Carol { get; }

    public Course Programming { get; }

    public Course Databases { get; }

    public Room HallA { get; }

    public Room SmallRoom { get; }

    public void SignInAs(ApplicationUser user)
    {
        CurrentUser.UserId = user.Id;
        CurrentUser.UserName = user.Email;
        CurrentUser.Role = Users.RoleFor(user.Id);
    }

    public ScheduleService Schedule() =>
        new(Database.Context, CurrentUser, Users, AuditLog(), new Notifier(Database.Context, Clock), Clock);

    public CourseService Courses() => new(Database.Context, CurrentUser, AuditLog(), Users, Clock);

    public QuestionBankService Questions() => new(Database.Context, CurrentUser, Courses(), AuditLog(), Clock);

    public QuestionModerationService Moderation() => new(Database.Context, CurrentUser, AuditLog());

    public ExamService Exams() => new(Database.Context, Courses(), Schedule(), Questions(), AuditLog(), Clock);

    public ExamPaperService Papers() => new(Database.Context, CurrentUser, Courses(), Schedule(), Clock);

    public GradingService Grading() => new(Database.Context, Papers(), Courses(), Results(), Schedule(), AuditLog(), Clock, Users);

    public async Task<(int ExamId, int SessionId)> AddPublishedExamAsync(params QuestionType[] types)
    {
        var session = AddSession(Programming, Clock.GetUtcNow().AddHours(1), 60, HallA);
        return (await PublishExamAsync(session, types), session.Id);
    }

    // Builds and publishes an exam for a session that has not started yet. Leaves the lecturer signed in.
    public async Task<int> PublishExamAsync(ExamSession session, params QuestionType[] types)
    {
        var course = Database.Context.Courses.Single(c => c.Id == session.CourseId);
        course.AssignLecturer(Lecturer.Id);
        await Database.Context.SaveChangesAsync();
        SignInAs(Lecturer);
        var examId = (await Exams().CreateAsync(session.Id, "Final paper", CancellationToken.None)).Value;
        await Exams().AddSectionAsync(examId, "Section A", CancellationToken.None);
        var sectionId = (await Exams().GetAsync(examId, CancellationToken.None))!.Sections.Single().Id;
        foreach (var type in types)
        {
            var request = QuestionBank.QuestionBankServiceTests.Request(course.Id, type);
            var questionId = (await Questions().CreateAsync(request, CancellationToken.None)).Value;
            await Questions().SubmitAsync(questionId, CancellationToken.None);
            SignInAs(Moderator);
            await Moderation().DecideAsync(questionId, true, null, CancellationToken.None);
            SignInAs(Lecturer);
            await Exams().AddQuestionAsync(examId, sectionId, questionId, CancellationToken.None);
        }

        var published = await Exams().PublishAsync(examId, CancellationToken.None);
        if (!published.Succeeded) { throw new InvalidOperationException(published.Error); }
        return examId;
    }

    public ResultService Results() =>
        new(Database.Context, CurrentUser, Users, AuditLog(), new Notifier(Database.Context, Clock), Schedule(), Clock, Checkpoints);

    public AppealService Appeals() =>
        new(Database.Context, CurrentUser, Users, Results(), AuditLog(), new Notifier(Database.Context, Clock), Clock);

    public TranscriptService Transcripts() =>
        new(Database.Context, CurrentUser, Users, Results(), AuditLog(), Clock);

    public AttemptService Attempts() =>
        new(Database.Context, CurrentUser, AuditLog(), Papers(), Grading(), Clock);

    public IntegrityService Integrity() =>
        new(Database.Context, CurrentUser, AuditLog(), Attempts(), Schedule(), Clock);

    public HomeService Home() => new(Database.Context, CurrentUser, Users, Clock);

    public InvigilationService Invigilation() => new(Database.Context, CurrentUser, Users, Schedule(), AuditLog(), Clock);

    public IntegrityDefaultsService IntegrityDefaults() => new(Database.Context, CurrentUser, AuditLog());

    public Application.Settings.PortalSettingsService PortalSettings() => new(Database.Context, CurrentUser, AuditLog(), Clock);

    public ConductReportService ConductReports() => new(Database.Context, CurrentUser, Users, Schedule(), AuditLog(), Clock);

    public Application.Students.StudentRecordService StudentRecords() => new(Database.Context, CurrentUser, Users, Clock, AuditLog());

    public Application.Search.SearchService Search() => new(Database.Context, CurrentUser, Users, Clock);

    public ExamMonitoringService ExamMonitoring() =>
        new(Database.Context, Schedule(), Courses(), AuditLog(), Attempts(), Clock);

    // Adds a session directly, bypassing the clash checks, so tests can set up the situation they need.
    public ExamSession AddSession(Course course, DateTimeOffset startsAt, int minutes, Room room, params ApplicationUser[] invigilators)
    {
        var session = new ExamSession(course.Id, "Final exam", startsAt, minutes, room.Id);
        Database.Context.ExamSessions.Add(session);
        Database.Context.SaveChanges();
        foreach (var invigilator in invigilators)
        {
            session.AssignInvigilator(invigilator.Id);
        }

        Database.Context.SaveChanges();
        return session;
    }

    public void Dispose() => Database.Dispose();

    private AuditLog AuditLog() => new(Database.Context, CurrentUser, Clock);

    private ApplicationUser AddUser(string email, string role, string? studentNumber = null)
    {
        var user = Database.AddUser(email);
        user.StudentNumber = studentNumber;
        Database.Context.SaveChanges();
        Users.SetRole(user.Id, role);
        return user;
    }
}
