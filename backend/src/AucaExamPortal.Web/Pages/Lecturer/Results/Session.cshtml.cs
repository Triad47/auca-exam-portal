using AucaExamPortal.Application.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Lecturer.Results;

public sealed class SessionModel(ResultService resultService) : PageModel
{
    public SessionResultsDto Results { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var results = await resultService.GetSessionResultsForCurrentLecturerAsync(id, cancellationToken);
        if (results is null)
        {
            return NotFound();
        }

        Results = results;
        return Page();
    }
}
