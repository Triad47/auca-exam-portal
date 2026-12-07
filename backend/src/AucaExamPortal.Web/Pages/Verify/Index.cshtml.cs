using AucaExamPortal.Application.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace AucaExamPortal.Web.Pages.Verify;

// Public and unauthenticated, so attempts are limited per visitor to stop anyone guessing codes.
[EnableRateLimiting(RateLimits.Verification)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class IndexModel(TranscriptService transcriptService) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Code { get; set; }

    public VerificationDto? Verification { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(Code))
        {
            Verification = await transcriptService.VerifyAsync(Code, cancellationToken);
        }
    }
}
