using AucaExamPortal.Application;
using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Web.Pages.Shared;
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

    public async Task<IActionResult> OnPostBulkReviewAsync(int id, long[] eventIds, string? notes, CancellationToken cancellationToken)
    {
        var outcome = await Bulk.RunAsync(eventIds, eventId => integrityService.ReviewEventAsync(eventId, notes, cancellationToken));
        TempData.Report(outcome, "flag", "flags", "marked as reviewed");
        return RedirectToPage(new { id });
    }
}
