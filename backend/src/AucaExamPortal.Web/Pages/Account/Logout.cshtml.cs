using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Account;

public sealed class LogoutModel(SignInManager<ApplicationUser> signInManager, AuditLog auditLog) : PageModel
{
    // Sign out is POST only so a link or image on another site cannot sign a student out in the middle of an exam.
    public IActionResult OnGet() => RedirectToPage("/Index");

    public async Task<IActionResult> OnPostAsync()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            await auditLog.RecordAccountEventAsync("SignedOut", signInManager.UserManager.GetUserId(User), User.Identity.Name ?? "unknown", null, HttpContext.RequestAborted);
        }

        await signInManager.SignOutAsync();
        return RedirectToPage("/Account/Login");
    }
}
