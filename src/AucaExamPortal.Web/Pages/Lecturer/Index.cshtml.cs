using AucaExamPortal.Application.Academic;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Lecturer;

public sealed class IndexModel(CourseService courseService) : PageModel
{
    public IReadOnlyList<CourseListItemDto> Courses { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Courses = await courseService.ListTaughtByCurrentUserAsync(cancellationToken);
    }
}
