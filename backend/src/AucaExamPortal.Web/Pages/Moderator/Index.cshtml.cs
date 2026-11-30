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
}
