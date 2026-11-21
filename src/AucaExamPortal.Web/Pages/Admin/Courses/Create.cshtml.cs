using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Academic;
using AucaExamPortal.Domain.Academic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AucaExamPortal.Web.Pages.Admin.Courses;

public sealed class CreateModel(CourseService courseService) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IReadOnlyList<SelectListItem> DepartmentOptions { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadDepartmentsAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync(cancellationToken);
            return Page();
        }

        var created = await courseService.CreateAsync(
            new CreateCourseRequest(Input.DepartmentId!.Value, Input.Code, Input.Title, Input.Credits!.Value),
            cancellationToken);

        if (!created.Succeeded)
        {
            ModelState.AddModelError(string.Empty, created.Error!);
            await LoadDepartmentsAsync(cancellationToken);
            return Page();
        }

        TempData["StatusMessage"] = $"Course {Course.NormalizeCode(Input.Code)} added.";
        return RedirectToPage("Index");
    }

    private async Task LoadDepartmentsAsync(CancellationToken cancellationToken)
    {
        var departments = await courseService.ListDepartmentsAsync(cancellationToken);
        DepartmentOptions = departments
            .Select(d => new SelectListItem($"{d.Name} ({d.FacultyName})", d.Id.ToString()))
            .ToList();
    }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Choose the department that offers this course.")]
        public int? DepartmentId { get; set; }

        [Required(ErrorMessage = "Enter the course code.")]
        [StringLength(Course.MaxCodeLength, ErrorMessage = "Keep the course code to 16 characters or fewer.")]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the course title.")]
        [StringLength(Course.MaxTitleLength, ErrorMessage = "Keep the course title to 200 characters or fewer.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the number of credits.")]
        [Range(1, 30, ErrorMessage = "Credits must be a whole number from 1 to 30.")]
        public int? Credits { get; set; }
    }
}
