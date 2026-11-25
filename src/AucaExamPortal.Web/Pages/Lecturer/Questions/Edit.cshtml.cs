using AucaExamPortal.Application.QuestionBank;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Lecturer.Questions;

public sealed class EditModel(QuestionBankService questions) : PageModel
{
    [BindProperty]
    public CreateModel.InputModel Input { get; set; } = new();
    public QuestionDetailsDto Question { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var question = await questions.GetAsync(id, cancellationToken);
        if (question is null) { return NotFound(); }
        Question = question;
        Input = CreateModel.InputModel.From(question.Question);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        var question = await questions.GetAsync(id, cancellationToken);
        if (question is null) { return NotFound(); }
        Question = question;
        if (!ModelState.IsValid) { return Page(); }
        var saved = await questions.UpdateAsync(id, Input.ToRequest(), cancellationToken);
        if (!saved.Succeeded)
        {
            ModelState.AddModelError(string.Empty, saved.Error!);
            return Page();
        }

        TempData["StatusMessage"] = "Question saved as draft. Submit it for moderation when ready.";
        return RedirectToPage(new { id });
    }
}
