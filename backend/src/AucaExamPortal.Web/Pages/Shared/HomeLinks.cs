using AucaExamPortal.Application.Home;

namespace AucaExamPortal.Web.Pages.Shared;

public static class HomeLinks
{
    // Page and route values for each place a home item can lead. Destinations without an id ignore it.
    public static (string Page, object? Route) Resolve(HomeLink link) => link.Destination switch
    {
        HomeDestination.GradingQueue => ("/Lecturer/Grading/Index", null),
        HomeDestination.QuestionBank => ("/Lecturer/Questions/Index", new { courseId = link.Id }),
        HomeDestination.BuildExam => ("/Lecturer/Exams/Build", new { id = link.Id }),
        HomeDestination.CreateExam => ("/Lecturer/Exams/Create", null),
        HomeDestination.ExamBuilder => ("/Lecturer/Exams/Index", null),
        HomeDestination.ModerationQueue => ("/Moderator/Index", null),
        HomeDestination.ReviewQuestion => ("/Moderator/Review", new { id = link.Id }),
        HomeDestination.Appeals => ("/ExamOfficer/Appeals/Index", null),
        HomeDestination.SessionResults => ("/ExamOfficer/Results/Session", new { id = link.Id }),
        HomeDestination.SessionDetails => ("/ExamOfficer/Sessions/Details", new { id = link.Id }),
        HomeDestination.ExamSessions => ("/ExamOfficer/Index", null),
        HomeDestination.ScheduleExam => ("/ExamOfficer/Sessions/Create", null),
        HomeDestination.LiveMonitor => ("/Invigilator/Monitor", new { id = link.Id }),
        HomeDestination.InvigilatorSessions => ("/Invigilator/Index", null),
        HomeDestination.ExamRoom => ("/Student/Briefing", new { sessionId = link.Id }),
        HomeDestination.MyExams => ("/Student/Index", null),
        HomeDestination.MyResults => ("/Student/Results", null),
        HomeDestination.CourseDetails => ("/Admin/Courses/Details", new { id = link.Id }),
        HomeDestination.Courses => ("/Admin/Courses/Index", null),
        HomeDestination.Users => ("/Admin/Users/Index", new { role = link.Id }),
        HomeDestination.AuditLog => ("/ExamOfficer/AuditLog", null),
        HomeDestination.ConductReports => ("/ExamOfficer/Reports/Index", null),
        _ => ("/Index", null),
    };

    public static string ToneClass(HomeTone tone) => tone switch
    {
        HomeTone.Info => "status-pill--info",
        HomeTone.Success => "status-pill--ok",
        HomeTone.Warning => "status-pill--warn",
        HomeTone.Danger => "status-pill--danger",
        _ => "status-pill--neutral",
    };
}
