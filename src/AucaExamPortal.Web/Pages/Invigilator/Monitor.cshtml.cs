using AucaExamPortal.Application.Integrity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Invigilator;

public sealed class MonitorModel(ExamMonitoringService monitoringService) : PageModel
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
}
