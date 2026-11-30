using AucaExamPortal.Application.Results;
using AucaExamPortal.Application.Settings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QRCoder;

namespace AucaExamPortal.Web.Pages.Student;

public sealed class TranscriptsModel(
    TranscriptService transcriptService, ITranscriptPdfRenderer pdfRenderer, PortalSettingsService portalSettings,
    IWebHostEnvironment environment) : PageModel
{
    public IReadOnlyList<MyTranscriptDto> Transcripts { get; private set; } = [];

    // The transcript shown on the page, so a student sees exactly what the PDF says without opening a file.
    public TranscriptDocumentDto? Preview { get; private set; }

    public string? PreviewQrCode { get; private set; }

    public string? PreviewVerifyUrl { get; private set; }

    public string InstitutionName { get; private set; } = string.Empty;

    public string LogoUrl { get; private set; } = string.Empty;

    public async Task OnGetAsync(int? preview, CancellationToken cancellationToken)
    {
        Transcripts = await transcriptService.ListForCurrentStudentAsync(cancellationToken);
        var previewId = preview ?? Transcripts.FirstOrDefault()?.Id;
        if (previewId is null) { return; }

        Preview = await transcriptService.GetForCurrentStudentAsync(previewId.Value, cancellationToken);
        if (Preview is null) { return; }

        var portal = await portalSettings.GetAsync(cancellationToken);
        InstitutionName = portal.InstitutionName;
        LogoUrl = portal.HasCustomLogo ? $"/branding/logo?v={portal.LogoVersion}" : "/images/auca-logo-256.png";
        PreviewVerifyUrl = VerifyUrl(Preview.VerificationCode);
        var png = new PngByteQRCode(QRCodeGenerator.GenerateQrCode(PreviewVerifyUrl, QRCodeGenerator.ECCLevel.M)).GetGraphic(6);
        PreviewQrCode = $"data:image/png;base64,{Convert.ToBase64String(png)}";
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

        TempData["StatusMessage"] = "Transcript created. Check the preview below, then open or download the PDF.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnGetDownloadAsync(int id, CancellationToken cancellationToken) =>
        await PdfAsync(id, inline: false, cancellationToken);

    // Use the browser viewer when a host browser does not handle attachment downloads.
    public async Task<IActionResult> OnGetViewAsync(int id, CancellationToken cancellationToken) =>
        await PdfAsync(id, inline: true, cancellationToken);

    private async Task<IActionResult> PdfAsync(int id, bool inline, CancellationToken cancellationToken)
    {
        var transcript = await transcriptService.GetForCurrentStudentAsync(id, cancellationToken);
        if (transcript is null)
        {
            return NotFound();
        }

        var portal = await portalSettings.GetAsync(cancellationToken);
        var logo = await portalSettings.GetLogoAsync(cancellationToken);
        var logoBytes = logo?.Bytes;
        if (logoBytes is null)
        {
            await using var stream = environment.WebRootFileProvider.GetFileInfo("images/auca-logo-256.png").CreateReadStream();
            using var image = new MemoryStream();
            await stream.CopyToAsync(image, cancellationToken);
            logoBytes = image.ToArray();
        }
        var pdf = pdfRenderer.Render(transcript, VerifyUrl(transcript.VerificationCode), portal.InstitutionName, logoBytes);
        Response.Headers.CacheControl = "no-store";
        var fileName = $"{portal.ShortName} transcript {transcript.VerificationCode}.pdf";
        if (!inline)
        {
            return File(pdf, "application/pdf", fileName);
        }

        // The browser wraps a PDF in a page of its own with an embedded viewer, which the site wide policy
        // (object-src 'none') would block, leaving a blank tab. This response may only show the PDF itself.
        Response.Headers.ContentSecurityPolicy = "default-src 'none'; object-src 'self'; style-src 'unsafe-inline'; frame-ancestors 'none'";
        var disposition = new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName(fileName);
        Response.GetTypedHeaders().ContentDisposition = disposition;
        return File(pdf, "application/pdf");
    }

    private string VerifyUrl(string code) =>
        Url.Page("/Verify/Index", pageHandler: null, values: new { code }, protocol: Request.Scheme)!;
}
