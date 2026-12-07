using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application.Attempts;
using AucaExamPortal.Application.Scheduling;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Student;

public sealed class IndexModel(
    CourseService courseService,
    ScheduleService scheduleService,
    AttemptService attemptService,
    TimeProvider clock) : PageModel
{
    public IReadOnlyList<CourseListItemDto> Courses { get; private set; } = [];

    public IReadOnlyList<MySessionDto> Upcoming { get; private set; } = [];

    public DateTimeOffset CurrentTime { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        CurrentTime = clock.GetUtcNow();
        Upcoming = await scheduleService.ListUpcomingForCurrentStudentAsync(cancellationToken);
        Courses = await courseService.ListEnrolledForCurrentUserAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostStartExamAsync(int sessionId, CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await attemptService.StartOrResumeAttemptAsync(sessionId, ipAddress, cancellationToken);

        if (!result.Succeeded)
        {
            TempData["StatusMessage"] = result.Error;
            return RedirectToPage();
        }

        Response.Cookies.Append(
            AttemptSessionCookie.Name(result.Value.AttemptId),
            result.Value.SessionToken,
            new CookieOptions
            {
                Path = "/",
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Secure = true,
            });

        return RedirectToPage("Attempt", new { id = result.Value.AttemptId });
    }
}
