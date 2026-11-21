using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Student.Appeals;

public sealed class CreateModel(ResultService resultService, AppealService appealService) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int SessionId { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Explain why you think the mark is wrong.")]
    [StringLength(Domain.Results.Appeal.MaxReasonLength, MinimumLength = 20, ErrorMessage = "Write between 20 and 2000 characters.")]
    public string Reason { get; set; } = string.Empty;

    public MyResultDto? Result { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var submitted = await appealService.SubmitAsync(SessionId, Reason, cancellationToken);
            if (submitted.Succeeded)
            {
                TempData["StatusMessage"] = "Appeal submitted. You will be emailed when the exam office decides.";
                return RedirectToPage("../Results");
            }

            ModelState.AddModelError(string.Empty, submitted.Error!);
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    // Looked up among the current student's own published results, so a student cannot view or appeal someone else's.
    private async Task LoadAsync(CancellationToken cancellationToken) =>
        Result = (await resultService.ListPublishedForCurrentStudentAsync(cancellationToken)).SingleOrDefault(r => r.SessionId == SessionId);
}
