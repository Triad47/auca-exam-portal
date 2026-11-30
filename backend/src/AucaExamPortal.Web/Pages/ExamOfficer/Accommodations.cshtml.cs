using AucaExamPortal.Web.Pages.Shared;
using AucaExamPortal.Application;
using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Domain.Scheduling;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.ExamOfficer;

public sealed class AccommodationsModel(AccommodationService accommodationService) : PageModel
{
    public IReadOnlyList<AccommodationDto> Accommodations { get; private set; } = [];

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Accommodations = await accommodationService.ListAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostSetAsync(CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var saved = await accommodationService.SetAsync(Input.StudentNumber, Input.ExtraTimePercent!.Value, Input.Note ?? string.Empty, cancellationToken);
            if (saved.Succeeded)
            {
                TempData["StatusMessage"] = $"Extra time saved for {Input.StudentNumber.Trim()}.";
                return RedirectToPage();
            }

            ModelState.AddModelError(string.Empty, saved.Error!);
        }

        Accommodations = await accommodationService.ListAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostRemoveAsync(string studentId, CancellationToken cancellationToken)
    {
        await accommodationService.RemoveAsync(studentId, cancellationToken);
        TempData["StatusMessage"] = "Extra time removed.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostBulkRemoveAsync(string[] ids, CancellationToken cancellationToken)
    {
        var outcome = await Bulk.RunAsync(ids, async id =>
        {
            await accommodationService.RemoveAsync(id, cancellationToken);
            return Result.Success();
        });
        TempData.Report(outcome, "student", "students", "no longer given extra time");
        return RedirectToPage();
    }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Enter the student number.")]
        public string StudentNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the extra time as a percentage.")]
        [Range(1, Accommodation.MaxExtraTimePercent, ErrorMessage = "Extra time must be from 1 to 100 percent.")]
        public int? ExtraTimePercent { get; set; }

        [StringLength(Accommodation.MaxNoteLength, ErrorMessage = "Keep the note to 500 characters or fewer.")]
        public string? Note { get; set; }
    }
}
