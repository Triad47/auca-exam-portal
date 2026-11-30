using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Users;
using AucaExamPortal.Web.Pages.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Admin.Users;

public sealed class DetailsModel(UserService userService) : PageModel
{
    public static readonly string[] StaffRoles = [Roles.Administrator, Roles.ExamOfficer, Roles.Lecturer, Roles.Moderator, Roles.Invigilator];

    public UserDetailsDto Account { get; private set; } = null!;

    public bool IsSelf { get; private set; }

    // Shown once, straight after a reset, so the administrator can hand it over.
    [TempData]
    public string? TemporaryPassword { get; set; }

    [BindProperty]
    public ProfileInput Profile { get; set; } = new();

    [BindProperty]
    public string? NewRole { get; set; }

    public async Task<IActionResult> OnGetAsync(string id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken)) { return NotFound(); }
        Profile = new ProfileInput { FullName = Account.FullName, Email = Account.Email, StudentNumber = Account.StudentNumber };
        NewRole = Account.Role;
        return Page();
    }

    public async Task<IActionResult> OnPostProfileAsync(string id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken)) { return NotFound(); }
        if (!ModelState.IsValid) { return Page(); }
        var saved = await userService.UpdateAsync(new UpdateUserRequest(id, Profile.FullName, Profile.Email, Profile.StudentNumber), cancellationToken);
        return Done(saved, id, "Details saved.");
    }

    public async Task<IActionResult> OnPostRoleAsync(string id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken)) { return NotFound(); }
        var changed = await userService.ChangeRoleAsync(id, NewRole ?? string.Empty, cancellationToken);
        return Done(changed, id, $"Role changed to {RoleNames.Display(NewRole ?? string.Empty)}. It applies from their next page.");
    }

    public async Task<IActionResult> OnPostResetPasswordAsync(string id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken)) { return NotFound(); }
        var reset = await userService.ResetPasswordAsync(id, cancellationToken);
        if (!reset.Succeeded) { return Done(reset, id, string.Empty); }
        TemporaryPassword = reset.Value;
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostActiveAsync(string id, bool active, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken)) { return NotFound(); }
        var changed = await userService.SetActiveAsync(id, active, cancellationToken);
        return Done(changed, id, active ? "Account reactivated. They can sign in again." : "Account deactivated. They are signed out and cannot sign in.");
    }

    private IActionResult Done(Application.Result result, string id, string message)
    {
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return Page();
        }

        TempData["StatusMessage"] = message;
        return RedirectToPage(new { id });
    }

    private async Task<bool> LoadAsync(string id, CancellationToken cancellationToken)
    {
        var account = await userService.GetAsync(id, cancellationToken);
        if (account is null) { return false; }
        Account = account;
        IsSelf = userService.IsCurrentUser(id);
        return true;
    }

    public sealed class ProfileInput
    {
        [Required(ErrorMessage = "Enter the full name.")]
        [StringLength(150, ErrorMessage = "Keep the name to 150 characters.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the email address.")]
        [EmailAddress(ErrorMessage = "Enter an email address such as name@auca.ac.rw.")]
        public string Email { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "Keep the student number to 20 characters.")]
        public string? StudentNumber { get; set; }
    }
}
