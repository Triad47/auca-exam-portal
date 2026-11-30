using AucaExamPortal.Application.Results;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.ExamOfficer;

public sealed class IntegrityModel(ResultService resultService) : PageModel
{
    public ChainStatusDto Status { get; private set; } = null!;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Status = await resultService.VerifyChainAsync(cancellationToken);
    }
}
