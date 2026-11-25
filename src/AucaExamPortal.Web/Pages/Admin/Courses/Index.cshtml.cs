using Microsoft.AspNetCore.Mvc;
using AucaExamPortal.Application;
using AucaExamPortal.Application.Academic;
using AucaExamPortal.Web.Pages.Shared;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Admin.Courses;

public sealed class IndexModel(CourseService courseService) : PageModel
{
    public PagedList<CourseListItemDto> Courses { get; private set; } = new([], 1, 1, 0);

    public PagerModel Pager => new(Courses.Page, Courses.TotalPages, Courses.TotalCount, "courses");

    public async Task OnGetAsync([FromQuery(Name = "pageNumber")] int page, CancellationToken cancellationToken)
    {
        Courses = await courseService.ListAllAsync(page, cancellationToken);
    }
}
