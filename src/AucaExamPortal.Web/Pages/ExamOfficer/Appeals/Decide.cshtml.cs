using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Grading;
using AucaExamPortal.Application.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.ExamOfficer.Appeals;

public sealed class DecideModel(AppealService appealService, GradingService grading) : PageModel
{
    public AppealDetailsDto Appeal { get; private set; } = null!;

    public GradingDetailsDto? Paper { get; private set; }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken) =>
        await LoadAsync(id, cancellationToken) ? Page() : NotFound();

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var decided = await appealService.DecideAsync(
                new DecideAppealRequest(id, Input.Upheld!.Value, Input.Response, Input.Upheld.Value ? Input.NewScore : null), cancellationToken);
            if (decided.Succeeded)
            {
                TempData["StatusMessage"] = "Decision saved. The student has been emailed.";
                return RedirectToPage("Index");
            }

            ModelState.AddModelError(string.Empty, decided.Error!);
        }

        return await LoadAsync(id, cancellationToken) ? Page() : NotFound();
    }

    private async Task<bool> LoadAsync(int id, CancellationToken cancellationToken)
    {
        var appeal = await appealService.GetAsync(id, cancellationToken);
        if (appeal is null)
        {
            return false;
        }

        Appeal = appeal;
        Paper = await grading.GetForAppealAsync(appeal.ExamSessionId, appeal.StudentId, cancellationToken);
        return true;
    }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Choose whether to uphold or reject the appeal.")]
        public bool? Upheld { get; set; }

        [Range(0, 10000, ErrorMessage = "Enter a mark of 0 or more.")]
        public decimal? NewScore { get; set; }

        [Required(ErrorMessage = "Write a response that explains the decision to the student.")]
        [StringLength(Domain.Results.Appeal.MaxResponseLength, ErrorMessage = "Keep the response to 2000 characters or fewer.")]
        public string Response { get; set; } = string.Empty;
    }
}
