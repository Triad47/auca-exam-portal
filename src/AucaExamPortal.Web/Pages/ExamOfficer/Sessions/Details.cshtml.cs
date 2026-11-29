using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Application.Scheduling;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.ExamOfficer.Sessions;

public sealed class DetailsModel(ScheduleService scheduleService, InvigilationService invigilationService) : PageModel
{
    public SessionDetailsDto Session { get; private set; } = null!;

    public AttendanceSheetDto? Attendance { get; private set; }

    public IncidentLogDto? Incidents { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var session = await scheduleService.GetSessionAsync(id, cancellationToken);
        if (session is null)
        {
            return NotFound();
        }

        Session = session;
        Attendance = (await invigilationService.GetAttendanceAsync(id, cancellationToken)).Value;
        Incidents = (await invigilationService.GetIncidentsAsync(id, cancellationToken)).Value;
        return Page();
    }
}
