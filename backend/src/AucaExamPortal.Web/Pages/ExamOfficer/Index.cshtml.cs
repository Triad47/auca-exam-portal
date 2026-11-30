using AucaExamPortal.Application;
using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Web.Pages.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.ExamOfficer;

public sealed class IndexModel(ScheduleService scheduleService) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public bool Past { get; set; }

    public PagedList<SessionListItemDto> Sessions { get; private set; } = new([], 1, 1, 0);

    public PagerModel Pager => new(Sessions.Page, Sessions.TotalPages, Sessions.TotalCount, "sessions");

    public async Task OnGetAsync([FromQuery(Name = "pageNumber")] int page, CancellationToken cancellationToken)
    {
        Sessions = await scheduleService.ListSessionsAsync(upcomingOnly: !Past, page, cancellationToken);
    }
}
