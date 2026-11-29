using AucaExamPortal.Application.Results;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Lecturer.Results;

public sealed class IndexModel(ResultService resultService) : PageModel
{
    public IReadOnlyList<LecturerResultSummaryDto> Sessions { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Sessions = await resultService.ListForCurrentLecturerAsync(cancellationToken);
    }
}
