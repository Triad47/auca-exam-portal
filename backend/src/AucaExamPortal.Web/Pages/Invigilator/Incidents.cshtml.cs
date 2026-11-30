using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Invigilator;

public sealed class IncidentsModel(InvigilationService invigilationService) : PageModel
{
    public IncidentLogDto? Log { get; private set; }

    public string? ErrorMessage { get; private set; }

    // The exam office reads the same log from the session page; only the assigned invigilator can add to it.
    public bool CanReport => User.IsInRole(Roles.Invigilator);

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var log = await invigilationService.GetIncidentsAsync(id, cancellationToken);
        if (!log.Succeeded)
        {
            ErrorMessage = log.Error;
            return Page();
        }

        Log = log.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return await OnGetAsync(id, cancellationToken);
        }

        var reported = await invigilationService.ReportIncidentAsync(
            new ReportIncidentRequest(id, Input.StudentId, Input.Category!.Value, Input.Description), cancellationToken);
        if (!reported.Succeeded)
        {
            ModelState.AddModelError(string.Empty, reported.Error!);
            return await OnGetAsync(id, cancellationToken);
        }

        TempData["StatusMessage"] = "Incident report saved. The exam office can read it on the session page.";
        return RedirectToPage(new { id });
    }

    public static string CategoryName(IncidentCategory category) => category switch
    {
        IncidentCategory.SuspectedMisconduct => "Suspected misconduct",
        IncidentCategory.TechnicalProblem => "Technical problem",
        IncidentCategory.Health => "Health",
        IncidentCategory.Disruption => "Disruption",
        _ => "Other",
    };

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Choose what kind of incident this was.")]
        public IncidentCategory? Category { get; set; }

        public string? StudentId { get; set; }

        [Required(ErrorMessage = "Describe what happened, when, and what you did.")]
        [StringLength(IncidentReport.MaxDescriptionLength, ErrorMessage = "Keep the description to 2000 characters or fewer.")]
        public string Description { get; set; } = string.Empty;
    }
}
