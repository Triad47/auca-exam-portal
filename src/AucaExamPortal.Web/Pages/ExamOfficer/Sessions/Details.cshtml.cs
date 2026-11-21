using AucaExamPortal.Application.Scheduling;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.ExamOfficer.Sessions;

public sealed class DetailsModel(ScheduleService scheduleService) : PageModel
{
    public SessionDetailsDto Session { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var session = await scheduleService.GetSessionAsync(id, cancellationToken);
        if (session is null)
        {
            return NotFound();
        }

        Session = session;
        return Page();
    }
}
