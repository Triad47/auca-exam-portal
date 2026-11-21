using AucaExamPortal.Application.Scheduling;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Invigilator;

public sealed class IndexModel(ScheduleService scheduleService) : PageModel
{
    public IReadOnlyList<MySessionDto> Sessions { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Sessions = await scheduleService.ListAssignedToCurrentInvigilatorAsync(cancellationToken);
    }
}
