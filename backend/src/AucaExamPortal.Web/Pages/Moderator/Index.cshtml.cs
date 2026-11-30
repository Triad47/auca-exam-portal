using Microsoft.AspNetCore.Mvc;
using AucaExamPortal.Application;
using AucaExamPortal.Application.QuestionBank;
using AucaExamPortal.Web.Pages.Shared;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Moderator;

public sealed class IndexModel(QuestionModerationService moderation) : PageModel
{
    public PagedList<QuestionRowDto> Questions { get; private set; } = new([], 1, 25, 0);
    public PagerModel Pager => new(Questions.Page, Questions.TotalPages, Questions.TotalCount, "questions");

    public async Task OnGetAsync([FromQuery(Name = "pageNumber")] int page, CancellationToken cancellationToken) =>
        Questions = await moderation.ListAsync(page, cancellationToken);

    // Returning needs one written reason, which goes to the lecturer on every question returned together.
    public async Task<IActionResult> OnPostBulkDecideAsync(bool approve, string? comment, int[] ids, CancellationToken cancellationToken)
    {
        var outcome = await Bulk.RunAsync(ids, id => moderation.DecideAsync(id, approve, comment, cancellationToken));
        TempData.Report(outcome, "question", "questions", approve ? "approved" : "returned to the lecturer");
        return RedirectToPage();
    }
}
