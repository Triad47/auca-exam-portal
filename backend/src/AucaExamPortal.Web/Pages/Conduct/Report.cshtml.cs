using AucaExamPortal.Web.Pages.Shared;
using AucaExamPortal.Application;
using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Conduct;

// Shared by the exam office, which decides, and the session's invigilators, who can read it during and after the exam.
// Administrators hold both roles. The service checks the session assignment.
[Authorize(Roles = Roles.ExamOfficer + "," + Roles.Invigilator)]
public sealed class ReportModel(ConductReportService reports) : PageModel
{
    public ConductReportDto Report { get; private set; } = null!;

    [BindProperty]
    public DecisionInput Decision { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken) =>
        await LoadAsync(id, cancellationToken, opening: true) ? Page() : NotFound();

    public async Task<IActionResult> OnPostDecideAsync(int id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken)) { return NotFound(); }
        if (!ModelState.IsValid) { return Page(); }

        var decided = await reports.DecideAsync(
            new DecideConductRequest(id, Decision.StudentId, Decision.Outcome!.Value, Decision.Notes), cancellationToken);
        if (!decided.Succeeded)
        {
            ModelState.AddModelError(string.Empty, decided.Error!);
            return Page();
        }

        TempData["StatusMessage"] = "Decision recorded. It is in the audit log and does not change any mark.";
        return Redirect(Url.Page("Report", new { id })! + "#student-" + Decision.StudentId);
    }

    public async Task<IActionResult> OnPostBulkDecideAsync(
        int id, string[] studentIds, IntegrityOutcome? outcome, string? notes, CancellationToken cancellationToken)
    {
        if (outcome is null)
        {
            TempData["ProblemMessage"] = "Choose an outcome for the selected students, then try again.";
            return RedirectToPage(new { id });
        }

        var outcomeChosen = outcome.Value;
        var bulk = await Bulk.RunAsync(studentIds, studentId =>
            reports.DecideAsync(new DecideConductRequest(id, studentId, outcomeChosen, notes ?? string.Empty), cancellationToken));
        TempData.Report(bulk, "decision", "decisions", "recorded. They are in the audit log and do not change any mark");
        return RedirectToPage(new { id });
    }

    private async Task<bool> LoadAsync(int id, CancellationToken cancellationToken, bool opening = false)
    {
        var report = opening ? await reports.OpenReportAsync(id, cancellationToken) : await reports.GetReportAsync(id, cancellationToken);
        if (report is null) { return false; }
        Report = report;
        return true;
    }

    public sealed class DecisionInput
    {
        [Required]
        public string StudentId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose an outcome.")]
        public IntegrityOutcome? Outcome { get; set; }

        [Required(ErrorMessage = "Explain the decision. The student may ask to see it.")]
        [StringLength(IntegrityCase.MaxNotesLength, ErrorMessage = "Keep the explanation to 1000 characters.")]
        public string Notes { get; set; } = string.Empty;
    }
}
