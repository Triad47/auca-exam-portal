using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Web.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Account;

public sealed class LoginModel(PortalSignIn portalSignIn) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public IActionResult OnGet() =>
        User.Identity?.IsAuthenticated == true ? LocalRedirect(SafeReturnUrl) : Page();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var signIn = await portalSignIn.SignInAsync(Input.Email, Input.Password, HttpContext.Connection.RemoteIpAddress, HttpContext.RequestAborted);
        if (signIn.Succeeded)
        {
            return LocalRedirect(SafeReturnUrl);
        }

        if (signIn.RequiresCode)
        {
            return RedirectToPage("/Account/LoginWithCode", new { ReturnUrl = SafeReturnUrl });
        }

        ModelState.AddModelError(string.Empty, signIn.Error!);
        return Page();
    }

    private string SafeReturnUrl => Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : "/";

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Enter your email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address, for example name@auca.ac.rw.")]
        [StringLength(256, ErrorMessage = "Keep your email address to 256 characters or fewer.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your password.")]
        [DataType(DataType.Password)]
        [StringLength(4096, ErrorMessage = "Keep your password to 4096 characters or fewer.")]
        public string Password { get; set; } = string.Empty;
    }
}
