using AucaExamPortal.Application.Results;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Lecturer.Appeals;

public sealed class IndexModel(AppealService appealService) : PageModel
{
    public IReadOnlyList<LecturerAppealDto> Appeals { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Appeals = await appealService.ListForCurrentLecturerAsync(cancellationToken);
    }
}
