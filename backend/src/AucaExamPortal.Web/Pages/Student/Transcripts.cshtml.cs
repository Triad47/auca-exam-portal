using AucaExamPortal.Application.Results;
using AucaExamPortal.Application.Settings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Student;

public sealed class TranscriptsModel(
    TranscriptService transcriptService, ITranscriptPdfRenderer pdfRenderer, PortalSettingsService portalSettings) : PageModel
{
    public IReadOnlyList<MyTranscriptDto> Transcripts { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Transcripts = await transcriptService.ListForCurrentStudentAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostIssueAsync(CancellationToken cancellationToken)
    {
        var issued = await transcriptService.IssueForCurrentStudentAsync(cancellationToken);
        if (!issued.Succeeded)
        {
            ModelState.AddModelError(string.Empty, issued.Error!);
            Transcripts = await transcriptService.ListForCurrentStudentAsync(cancellationToken);
            return Page();
        }

        TempData["StatusMessage"] = "Transcript created. Download it below.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnGetDownloadAsync(int id, CancellationToken cancellationToken)
    {
        var transcript = await transcriptService.GetForCurrentStudentAsync(id, cancellationToken);
        if (transcript is null)
        {
            return NotFound();
        }

        var verifyUrl = Url.Page("/Verify/Index", pageHandler: null, values: new { code = transcript.VerificationCode }, protocol: Request.Scheme)!;
        var portal = await portalSettings.GetAsync(cancellationToken);
        var pdf = pdfRenderer.Render(transcript, verifyUrl, portal.InstitutionName);
        return File(pdf, "application/pdf", $"{portal.ShortName} transcript {transcript.VerificationCode}.pdf");
    }
}
