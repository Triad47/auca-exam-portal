using AucaExamPortal.Application.Results;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Student;

public sealed class ResultsModel(
    ResultService resultService, AppealService appealService, Application.Settings.PortalSettingsService portalSettings, TimeProvider clock) : PageModel
{
    public IReadOnlyList<MyResultDto> Results { get; private set; } = [];

    public Application.Settings.PortalSettingsDto? Portal { get; private set; }

    public DateTimeOffset Now { get; private set; }

    public IReadOnlyList<MyAppealDto> Appeals { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Results = await resultService.ListPublishedForCurrentStudentAsync(cancellationToken);
        Portal = await portalSettings.GetAsync(cancellationToken);
        Now = clock.GetUtcNow();
        Appeals = await appealService.ListForCurrentStudentAsync(cancellationToken);
    }
}
