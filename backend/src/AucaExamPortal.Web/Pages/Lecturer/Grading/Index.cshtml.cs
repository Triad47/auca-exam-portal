using AucaExamPortal.Web.Pages.Shared;
using AucaExamPortal.Application;
using AucaExamPortal.Application.Grading;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Lecturer.Grading;

public sealed class IndexModel(GradingService grading) : PageModel
{
    public IReadOnlyList<GradingExamDto> Exams { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Exams = await grading.ListByExamAsync(cancellationToken);

    public async Task<IActionResult> OnPostRecordFinishedAsync(int sessionId, CancellationToken cancellationToken)
    {
        var recorded = await grading.RecordFinishedAsync(sessionId, cancellationToken);
        if (!recorded.Succeeded)
        {
            ModelState.AddModelError(string.Empty, recorded.Error!);
            await OnGetAsync(cancellationToken);
            return Page();
        }

        TempData["StatusMessage"] = recorded.Value == 1
            ? "1 total recorded. Results stay hidden until the exam office publishes them."
            : $"{recorded.Value} totals recorded. Results stay hidden until the exam office publishes them.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostBulkRecordAsync(Guid[] ids, CancellationToken cancellationToken)
    {
        var outcome = await Bulk.RunAsync(ids, id => grading.FinalizeAsync(id, cancellationToken));
        TempData.Report(outcome, "total", "totals", "recorded. Results stay hidden until the exam office publishes them");
        return RedirectToPage();
    }
}
