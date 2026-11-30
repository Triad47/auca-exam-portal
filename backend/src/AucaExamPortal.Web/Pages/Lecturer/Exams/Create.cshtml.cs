using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application;
using AucaExamPortal.Application.Exams;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AucaExamPortal.Web.Pages.Lecturer.Exams;

public sealed class CreateModel(ExamService exams) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();
    public IReadOnlyList<SelectListItem> Sessions { get; private set; } = [];

    public Task OnGetAsync(CancellationToken cancellationToken) => LoadSessionsAsync(cancellationToken);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var created = await exams.CreateAsync(Input.ExamSessionId!.Value, Input.Title, cancellationToken);
            if (created.Succeeded) { return RedirectToPage("Build", new { id = created.Value }); }
            ModelState.AddModelError(string.Empty, created.Error!);
        }

        await LoadSessionsAsync(cancellationToken);
        return Page();
    }

    private async Task LoadSessionsAsync(CancellationToken cancellationToken) =>
        Sessions = (await exams.ListSessionsAsync(cancellationToken)).Select(s =>
            new SelectListItem($"{s.CourseCode} {s.Title}, {KigaliTime.Format(s.StartsAt)}", s.Id.ToString())).ToList();

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Choose a scheduled session for your course.")]
        public int? ExamSessionId { get; set; }
        [Required(ErrorMessage = "Enter an exam title.")]
        [StringLength(150, ErrorMessage = "Keep the title to 150 characters or fewer.")]
        public string Title { get; set; } = string.Empty;
    }
}
