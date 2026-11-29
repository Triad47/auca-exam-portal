using AucaExamPortal.Application.Grading;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Lecturer.Grading;

// Sends the lecturer to the next ungraded essay for an exam, or back to the queue when there is none.
public sealed class NextModel(GradingService grading) : PageModel
{
    public async Task<IActionResult> OnGetAsync(int sessionId, CancellationToken cancellationToken)
    {
        var next = await grading.FindNextEssayAsync(sessionId, cancellationToken);
        if (next is not null)
        {
            return RedirectToPage("Essay", new { id = next.PaperId, questionId = next.QuestionId });
        }

        TempData["StatusMessage"] = "Every essay for this exam is graded. Record the finished totals below.";
        return RedirectToPage("Index");
    }
}
