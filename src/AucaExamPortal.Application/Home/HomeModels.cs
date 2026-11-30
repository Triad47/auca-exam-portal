namespace AucaExamPortal.Application.Home;

// Where each home item leads. The web layer turns these into page links, so this feature never knows page paths.
public enum HomeDestination
{
    GradingQueue,
    QuestionBank,
    BuildExam,
    CreateExam,
    ExamBuilder,
    ModerationQueue,
    ReviewQuestion,
    Appeals,
    SessionResults,
    SessionDetails,
    ExamSessions,
    ScheduleExam,
    LiveMonitor,
    InvigilatorSessions,
    ExamRoom,
    MyExams,
    MyResults,
    CourseDetails,
    Courses,
    Users,
    AuditLog,
    ConductReports,
}

public enum HomeTone
{
    Neutral,
    Info,
    Success,
    Warning,
    Danger,
}

public sealed record HomeLink(HomeDestination Destination, string? Id = null);

public sealed record HomeNextStep(string Sentence, string? ActionText, HomeLink? Link);

public sealed record HomeTask(int Count, string Title, string Detail, string? Status, HomeTone Tone, HomeLink Link, bool IsNew = false);

public sealed record HomeEvent(DateTimeOffset At, string Title, string Detail, bool IsLive, HomeLink? Link, bool IsPast = false);

public sealed record HomeColumn(string Header, bool Numeric = false);

public sealed record HomeRow(IReadOnlyList<string> Cells, HomeLink? Link, string? Status = null, HomeTone Tone = HomeTone.Neutral);

public sealed record HomeTable(
    string Title, IReadOnlyList<HomeColumn> Columns, IReadOnlyList<HomeRow> Rows, string EmptyText, HomeLink? MoreLink = null, string? MoreText = null);

public sealed record HomeDto(
    string FirstName,
    HomeNextStep NextStep,
    IReadOnlyList<HomeTask> Tasks,
    string TasksEmptyText,
    string EventsTitle,
    IReadOnlyList<HomeEvent> Events,
    string EventsEmptyText,
    HomeTable? Table,
    string? WaitingNote = null);
