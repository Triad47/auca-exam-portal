using Microsoft.AspNetCore.Mvc;
using AucaExamPortal.Application;
using AucaExamPortal.Application.Grading;
using AucaExamPortal.Web.Pages.Shared;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Lecturer.Grading;

public sealed class IndexModel(GradingService grading) : PageModel
{
    public PagedList<GradingQueueRowDto> Submissions { get; private set; } = new([], 1, 25, 0);
    public PagerModel Pager => new(Submissions.Page, Submissions.TotalPages, Submissions.TotalCount, "submissions");

    public async Task OnGetAsync([FromQuery(Name = "pageNumber")] int page, CancellationToken cancellationToken) =>
        Submissions = await grading.ListAsync(page, cancellationToken);
}
