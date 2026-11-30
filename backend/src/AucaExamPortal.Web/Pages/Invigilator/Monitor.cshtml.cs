using AucaExamPortal.Application.Integrity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Invigilator;

public sealed class MonitorModel(ExamMonitoringService monitoringService, IntegrityService integrityService) : PageModel
{
    public SessionMonitoringOverviewDto? Overview { get; private set; }

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var result = await monitoringService.GetMonitoringOverviewAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = result.Error;
            return Page();
        }

        Overview = result.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostReviewAsync(int id, long eventId, string? notes, CancellationToken cancellationToken)
    {
        var reviewed = await integrityService.ReviewEventAsync(eventId, notes, cancellationToken);
        if (!reviewed.Succeeded)
        {
            ModelState.AddModelError(string.Empty, reviewed.Error!);
            return await OnGetAsync(id, cancellationToken);
        }

        TempData["StatusMessage"] = "Flag marked as reviewed.";
        return RedirectToPage(new { id });
    }
}
