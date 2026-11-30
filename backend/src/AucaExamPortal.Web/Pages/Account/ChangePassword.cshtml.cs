using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Users;
using AucaExamPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Account;

public sealed class ChangePasswordModel(
    UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IUserDirectory userDirectory,
    Application.Settings.PortalSettingsService portalSettings, Application.Auditing.AuditLog auditLog) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public UserSummaryDto? Profile { get; private set; }

    public int MinimumPasswordLength { get; private set; } = 8;

    public string Initials => string.Concat((Profile?.FullName ?? User.Identity?.Name ?? string.Empty)
        .Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpperInvariant(p[0])));

    public string RoleName => Roles.All.FirstOrDefault(User.IsInRole) switch
    {
        Roles.Administrator => "Administrator",
        Roles.ExamOfficer => "Exam officer",
        Roles.Lecturer => "Lecturer",
        Roles.Moderator => "Moderator",
        Roles.Invigilator => "Invigilator",
        Roles.Student => "Student",
        _ => string.Empty,
    };

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadProfileAsync(cancellationToken);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadProfileAsync(cancellationToken);
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return RedirectToPage("/Account/Login");
        }

        if (Input.NewPassword == Input.CurrentPassword)
        {
            ModelState.AddModelError(string.Empty, "Choose a new password that is different from the current one.");
            return Page();
        }

        var changed = await userManager.ChangePasswordAsync(user, Input.CurrentPassword, Input.NewPassword);
        if (!changed.Succeeded)
        {
            foreach (var error in changed.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        var temporary = (await userManager.GetClaimsAsync(user)).Where(c => c.Type == AccountClaims.MustChangePassword).ToList();
        if (temporary.Count > 0)
        {
            await userManager.RemoveClaimsAsync(user, temporary);
        }

        await auditLog.RecordAccountEventAsync("PasswordChanged", user.Id, user.Email!,
            temporary.Count > 0 ? "Replaced a password set by an administrator" : null, cancellationToken);

        await signInManager.RefreshSignInAsync(user);
        TempData["StatusMessage"] = "Your password has been changed.";
        return RedirectToPage();
    }

    private async Task LoadProfileAsync(CancellationToken cancellationToken)
    {
        MinimumPasswordLength = (await portalSettings.GetAsync(cancellationToken)).MinimumPasswordLength;
        if (userManager.GetUserId(User) is { } id)
        {
            Profile = (await userDirectory.GetByIdsAsync([id], cancellationToken)).GetValueOrDefault(id);
        }
    }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Enter your current password.")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter a new password.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Use at least 8 characters.")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Type the new password again.")]
        [Compare(nameof(NewPassword), ErrorMessage = "The two new passwords do not match.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
