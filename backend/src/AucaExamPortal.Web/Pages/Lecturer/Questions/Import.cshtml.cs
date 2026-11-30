using System.Text;
using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application.QuestionBank;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Lecturer.Questions;

public sealed class ImportModel(QuestionBankService questions) : PageModel
{
    public CourseListItemDto? Course { get; private set; }

    public IReadOnlyList<string> Problems { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int courseId, CancellationToken cancellationToken) =>
        await LoadAsync(courseId, cancellationToken) ? Page() : NotFound();

    // UTF-8 with a byte order mark, so Excel shows accented names correctly when it opens the file.
    public IActionResult OnGetTemplate() =>
        File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(QuestionImport.Template())).ToArray(),
            "text/csv", "question-import-template.csv");

    public async Task<IActionResult> OnPostAsync(int courseId, IFormFile? file, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(courseId, cancellationToken)) { return NotFound(); }
        if (file is null || file.Length == 0)
        {
            Problems = ["Choose the CSV file with your questions, then select Import questions."];
            return Page();
        }

        if (file.Length > QuestionImport.MaxFileBytes || !file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            Problems = ["Upload a CSV file of 1 MB or less. In Excel, choose File, Save As, then CSV UTF-8."];
            return Page();
        }

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, cancellationToken);
        var outcome = await questions.ImportAsync(courseId, Decode(stream.ToArray()), cancellationToken);
        if (outcome.Problems.Count > 0)
        {
            Problems = outcome.Problems;
            return Page();
        }

        TempData["StatusMessage"] = outcome.Imported == 1
            ? "1 question imported as a draft. Select it and submit it for review."
            : $"{outcome.Imported} questions imported as drafts. Select them and submit them for review.";
        return RedirectToPage("Index", new { courseId });
    }

    private async Task<bool> LoadAsync(int courseId, CancellationToken cancellationToken)
    {
        Course = (await questions.ListCoursesAsync(cancellationToken)).FirstOrDefault(c => c.Id == courseId);
        return Course is not null;
    }

    // Excel's plain "CSV" saves in the Windows character set rather than UTF-8. Reading that as UTF-8 would turn
    // accented letters into question marks, so a file that is not valid UTF-8 is read the older way.
    private static string Decode(byte[] bytes)
    {
        try
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(bytes);
        }
    }
}
