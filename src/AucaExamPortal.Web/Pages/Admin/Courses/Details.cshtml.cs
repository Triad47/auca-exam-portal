using AucaExamPortal.Application;
using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Admin.Courses;

public sealed class DetailsModel(CourseService courseService, UserService userService) : PageModel
{
    private static readonly char[] NumberSeparators = [' ', ',', ';', '\n', '\r', '\t'];

    public CourseDetailsDto Course { get; private set; } = null!;

    public IReadOnlyList<UserSummaryDto> LecturerOptions { get; private set; } = [];

    [BindProperty]
    public string? LecturerId { get; set; }

    [BindProperty]
    public string? StudentNumbers { get; set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken) =>
        await LoadAsync(id, cancellationToken) ? Page() : NotFound();

    public async Task<IActionResult> OnPostAssignLecturerAsync(int id, CancellationToken cancellationToken)
    {
        if (LecturerId is null)
        {
            ModelState.AddModelError(string.Empty, "Choose a lecturer to assign.");
            return await LoadAsync(id, cancellationToken) ? Page() : NotFound();
        }

        var assigned = await courseService.AssignLecturerAsync(id, LecturerId, cancellationToken);
        if (!assigned.Succeeded)
        {
            ModelState.AddModelError(string.Empty, assigned.Error!);
            return await LoadAsync(id, cancellationToken) ? Page() : NotFound();
        }

        TempData["StatusMessage"] = "Lecturer assigned.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostEnrollAsync(int id, CancellationToken cancellationToken)
    {
        var numbers = (StudentNumbers ?? string.Empty).Split(NumberSeparators, StringSplitOptions.RemoveEmptyEntries);
        var enrolled = await courseService.EnrollStudentsAsync(id, numbers, cancellationToken);
        if (!enrolled.Succeeded)
        {
            ModelState.AddModelError(string.Empty, enrolled.Error!);
            return await LoadAsync(id, cancellationToken) ? Page() : NotFound();
        }

        var outcome = enrolled.Value;
        var message = $"{Wording.Count(outcome.Added, "student", "students")} enrolled.";
        if (outcome.AlreadyEnrolled > 0)
        {
            message += $" {Wording.Count(outcome.AlreadyEnrolled, "was", "were")} already enrolled.";
        }

        if (outcome.UnknownStudentNumbers.Count > 0)
        {
            message += $" No student found for {string.Join(", ", outcome.UnknownStudentNumbers)}. Check these numbers.";
        }

        TempData["StatusMessage"] = message;
        return RedirectToPage(new { id });
    }

    private async Task<bool> LoadAsync(int id, CancellationToken cancellationToken)
    {
        var course = await courseService.GetDetailsAsync(id, cancellationToken);
        if (course is null)
        {
            return false;
        }

        Course = course;
        var assignedIds = course.Lecturers.Select(l => l.Id).ToHashSet();
        LecturerOptions = (await userService.ListInRoleAsync(Roles.Lecturer, cancellationToken))
            .Where(l => !assignedIds.Contains(l.Id))
            .ToList();
        return true;
    }
}
