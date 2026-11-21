using AucaExamPortal.Domain.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages;

public sealed class IndexModel : PageModel
{
    private static readonly (string Role, string Page)[] HomePages =
    [
        (Roles.Administrator, "/Admin/Courses/Index"),
        (Roles.ExamOfficer, "/ExamOfficer/Index"),
        (Roles.Lecturer, "/Lecturer/Index"),
        (Roles.Moderator, "/Moderator/Index"),
        (Roles.Invigilator, "/Invigilator/Index"),
        (Roles.Student, "/Student/Index"),
    ];

    public IActionResult OnGet()
    {
        foreach (var (role, page) in HomePages)
        {
            if (User.IsInRole(role))
            {
                return RedirectToPage(page);
            }
        }

        return RedirectToPage("/Account/AccessDenied");
    }
}
