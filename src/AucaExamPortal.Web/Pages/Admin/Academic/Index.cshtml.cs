using AucaExamPortal.Application;
using AucaExamPortal.Application.Academic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Admin.Academic;

public sealed class IndexModel(AcademicStructureService academicStructure) : PageModel
{
    public IReadOnlyList<FacultyDto> Faculties { get; private set; } = [];

    [BindProperty]
    public string? FacultyName { get; set; }

    [BindProperty]
    public int DepartmentFacultyId { get; set; }

    [BindProperty]
    public string? DepartmentName { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Faculties = await academicStructure.ListAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostFacultyAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(FacultyName))
        {
            ModelState.AddModelError(nameof(FacultyName), "Enter the faculty name.");
            return await RedisplayAsync(cancellationToken);
        }

        var created = await academicStructure.CreateFacultyAsync(FacultyName, cancellationToken);
        return await AfterSaveAsync(created, $"{FacultyName.Trim()} added.", cancellationToken);
    }

    public async Task<IActionResult> OnPostDepartmentAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(DepartmentName))
        {
            ModelState.AddModelError(nameof(DepartmentName), "Enter the department name.");
            return await RedisplayAsync(cancellationToken);
        }

        var created = await academicStructure.CreateDepartmentAsync(DepartmentFacultyId, DepartmentName, cancellationToken);
        return await AfterSaveAsync(created, $"{DepartmentName.Trim()} added.", cancellationToken);
    }

    private async Task<IActionResult> AfterSaveAsync(Result saved, string message, CancellationToken cancellationToken)
    {
        if (!saved.Succeeded)
        {
            ModelState.AddModelError(string.Empty, saved.Error!);
            return await RedisplayAsync(cancellationToken);
        }

        TempData["StatusMessage"] = message;
        return RedirectToPage();
    }

    private async Task<IActionResult> RedisplayAsync(CancellationToken cancellationToken)
    {
        Faculties = await academicStructure.ListAsync(cancellationToken);
        return Page();
    }
}
