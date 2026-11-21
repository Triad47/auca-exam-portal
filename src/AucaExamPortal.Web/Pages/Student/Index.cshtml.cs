using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application.Scheduling;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Student;

public sealed class IndexModel(CourseService courseService, ScheduleService scheduleService) : PageModel
{
    public IReadOnlyList<CourseListItemDto> Courses { get; private set; } = [];

    public IReadOnlyList<MySessionDto> Upcoming { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Upcoming = await scheduleService.ListUpcomingForCurrentStudentAsync(cancellationToken);
        Courses = await courseService.ListEnrolledForCurrentUserAsync(cancellationToken);
    }
}
