using AucaExamPortal.Application.Results;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Student;

public sealed class ResultsModel(ResultService resultService, AppealService appealService) : PageModel
{
    public IReadOnlyList<MyResultDto> Results { get; private set; } = [];

    public IReadOnlyList<MyAppealDto> Appeals { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Results = await resultService.ListPublishedForCurrentStudentAsync(cancellationToken);
        Appeals = await appealService.ListForCurrentStudentAsync(cancellationToken);
    }
}
