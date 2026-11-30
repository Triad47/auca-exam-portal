using AucaExamPortal.Application.Grading;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Lecturer.Grading;

public sealed class ReviewModel(GradingService grading) : PageModel
{
    public GradingDetailsDto Submission { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var submission = await grading.OpenAsync(id, cancellationToken);
        if (submission is null) { return NotFound(); }
        Submission = submission;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken cancellationToken)
    {
        var recorded = await grading.FinalizeAsync(id, cancellationToken);
        if (!recorded.Succeeded)
        {
            ModelState.AddModelError(string.Empty, recorded.Error!);
            return await OnGetAsync(id, cancellationToken);
        }

        TempData["StatusMessage"] = "Total recorded. Results remain hidden until the exam officer publishes them.";
        return RedirectToPage(new { id });
    }
}
