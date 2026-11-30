using AucaExamPortal.Application;
using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Domain.Integrity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Invigilator;

public sealed class AttendanceModel(InvigilationService invigilationService) : PageModel
{
    public AttendanceSheetDto? Sheet { get; private set; }

    public string? ErrorMessage { get; private set; }

    [BindProperty]
    public List<MarkInput> Marks { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var sheet = await invigilationService.GetAttendanceAsync(id, cancellationToken);
        if (!sheet.Succeeded)
        {
            ErrorMessage = sheet.Error;
            return Page();
        }

        Sheet = sheet.Value;
        // Students who opened the exam were in the room, so they start as present. Everyone else waits for a decision.
        Marks = Sheet.Rows.Select(r => new MarkInput
        {
            StudentId = r.StudentId,
            Status = r.Status ?? (r.ExamActivity is null ? null : AttendanceStatus.Present),
        }).ToList();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        var marks = Marks.Where(m => m.Status is not null).Select(m => new AttendanceMark(m.StudentId, m.Status!.Value)).ToList();
        if (marks.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Mark at least one student as present, late or absent before saving.");
            return await OnGetAsync(id, cancellationToken);
        }

        var saved = await invigilationService.SaveAttendanceAsync(id, marks, cancellationToken);
        if (!saved.Succeeded)
        {
            ModelState.AddModelError(string.Empty, saved.Error!);
            return await OnGetAsync(id, cancellationToken);
        }

        TempData["StatusMessage"] = $"Attendance saved for {Wording.Count(marks.Count, "student", "students")}.";
        return RedirectToPage(new { id });
    }

    public sealed class MarkInput
    {
        public string StudentId { get; set; } = string.Empty;

        public AttendanceStatus? Status { get; set; }
    }
}
