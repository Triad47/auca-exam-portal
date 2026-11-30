using AucaExamPortal.Application.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.ExamOfficer.Results;

public sealed class SessionModel(ResultService resultService, Application.Integrity.ConductReportService conduct) : PageModel
{
    public SessionResultsDto Results { get; private set; } = null!;

    public IReadOnlyDictionary<string, Application.Integrity.ConductMarkDto> Conduct { get; private set; } =
        new Dictionary<string, Application.Integrity.ConductMarkDto>();

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken) =>
        await LoadAsync(id, cancellationToken) ? Page() : NotFound();

    public async Task<IActionResult> OnPostPublishAsync(int id, CancellationToken cancellationToken)
    {
        var published = await resultService.PublishAsync(id, cancellationToken);
        if (!published.Succeeded)
        {
            ModelState.AddModelError(string.Empty, published.Error!);
            return await LoadAsync(id, cancellationToken) ? Page() : NotFound();
        }

        TempData["StatusMessage"] = "Results published. Students with a mark have been emailed.";
        return RedirectToPage(new { id });
    }

    private async Task<bool> LoadAsync(int id, CancellationToken cancellationToken)
    {
        var results = await resultService.GetSessionResultsAsync(id, cancellationToken);
        if (results is null)
        {
            return false;
        }

        Results = results;
        Conduct = await conduct.MarksForSessionAsync(id, cancellationToken);
        return true;
    }
}
