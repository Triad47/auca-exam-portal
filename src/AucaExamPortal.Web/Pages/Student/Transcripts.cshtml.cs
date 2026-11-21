using AucaExamPortal.Application.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Student;

public sealed class TranscriptsModel(TranscriptService transcriptService, ITranscriptPdfRenderer pdfRenderer) : PageModel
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
        var pdf = pdfRenderer.Render(transcript, verifyUrl);
        return File(pdf, "application/pdf", $"AUCA transcript {transcript.VerificationCode}.pdf");
    }
}
