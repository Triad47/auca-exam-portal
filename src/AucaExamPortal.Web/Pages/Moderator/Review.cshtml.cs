using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.QuestionBank;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Moderator;

public sealed class ReviewModel(QuestionModerationService moderation) : PageModel
{
    public QuestionDetailsDto Question { get; private set; } = null!;
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var question = await moderation.GetAsync(id, cancellationToken);
        if (question is null) { return NotFound(); }
        Question = question;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var decided = await moderation.DecideAsync(id, Input.Approve, Input.Comment, cancellationToken);
            if (decided.Succeeded)
            {
                TempData["StatusMessage"] = Input.Approve ? "Question approved." : "Question returned for revision.";
                return RedirectToPage("Index");
            }

            ModelState.AddModelError(string.Empty, decided.Error!);
        }

        return await OnGetAsync(id, cancellationToken);
    }

    public sealed class InputModel
    {
        public bool Approve { get; set; } = true;
        [StringLength(2000, ErrorMessage = "Keep the review comment to 2000 characters or fewer.")]
        public string? Comment { get; set; }
    }
}
