using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Admin.Users;

public sealed class CreateModel(UserService userService) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var created = await userService.CreateAsync(
            new CreateUserRequest(Input.FullName, Input.Email, Input.Role, Input.StudentNumber, Input.Password), cancellationToken);
        if (!created.Succeeded)
        {
            ModelState.AddModelError(string.Empty, created.Error!);
            return Page();
        }

        TempData["StatusMessage"] = $"Account for {Input.Email.Trim()} added.";
        return RedirectToPage("Index");
    }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Enter the person's full name.")]
        [StringLength(150, ErrorMessage = "Keep the name to 150 characters or fewer.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter an email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address, for example name@auca.ac.rw.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a role.")]
        public string Role { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "Keep the student number to 20 characters or fewer.")]
        public string? StudentNumber { get; set; }

        [Required(ErrorMessage = "Enter a starting password.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Use at least 8 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
