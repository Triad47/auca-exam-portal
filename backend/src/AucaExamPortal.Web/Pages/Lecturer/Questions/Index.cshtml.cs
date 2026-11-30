using AucaExamPortal.Application;
using AucaExamPortal.Application.QuestionBank;
using AucaExamPortal.Web.Pages.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Lecturer.Questions;

public sealed class IndexModel(QuestionBankService questions) : PageModel
{
    public PagedList<QuestionRowDto> Questions { get; private set; } = new([], 1, 25, 0);
    public PagerModel Pager => new(Questions.Page, Questions.TotalPages, Questions.TotalCount, "questions");

    public async Task<IActionResult> OnGetAsync(int courseId, [FromQuery(Name = "pageNumber")] int page, CancellationToken cancellationToken)
    {
        var loaded = await questions.ListAsync(courseId, page, cancellationToken);
        if (!loaded.Succeeded) { return NotFound(); }
        Questions = loaded.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostSubmitAsync(int courseId, int questionId, CancellationToken cancellationToken)
    {
        var submitted = await questions.SubmitAsync(questionId, cancellationToken);
        if (!submitted.Succeeded)
        {
            ModelState.AddModelError(string.Empty, submitted.Error!);
            return await OnGetAsync(courseId, 1, cancellationToken);
        }

        TempData["StatusMessage"] = "Question submitted for moderation.";
        return RedirectToPage(new { courseId });
    }

    public async Task<IActionResult> OnPostBulkSubmitAsync(int courseId, int[] ids, CancellationToken cancellationToken)
    {
        var outcome = await Bulk.RunAsync(ids, id => questions.SubmitAsync(id, cancellationToken));
        TempData.Report(outcome, "question", "questions", "submitted for moderation");
        return RedirectToPage(new { courseId });
    }
}
