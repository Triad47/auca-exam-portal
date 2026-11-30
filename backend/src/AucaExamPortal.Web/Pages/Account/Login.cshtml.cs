using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Infrastructure.Identity;
using AucaExamPortal.Web.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Account;

public sealed class LoginModel(
    SignInManager<ApplicationUser> signInManager,
    FailedSignInLimiter failedSignIns,
    ILogger<LoginModel> logger) : PageModel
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

        var address = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (failedSignIns.IsBlocked(address))
        {
            logger.LogWarning("Sign in refused for {Address} after too many failed attempts", address);
            ModelState.AddModelError(string.Empty,
                "Too many failed sign ins from this network. Wait 15 minutes, then try again, or ask the administrator to reset your password.");
            return Page();
        }

        var signIn = await signInManager.PasswordSignInAsync(
            Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);

        if (signIn.Succeeded)
        {
            return LocalRedirect(SafeReturnUrl);
        }

        failedSignIns.RecordFailure(address);

        if (signIn.IsLockedOut)
        {
            logger.LogWarning("Sign in blocked for locked account {Email}", Input.Email);
            // Administrators deactivate an account with a lockout that never ends; failed attempts lock it for minutes.
            var account = await signInManager.UserManager.FindByEmailAsync(Input.Email);
            ModelState.AddModelError(string.Empty, account?.LockoutEnd?.Year >= 9000
                ? "This account has been deactivated. Contact the administrator if you still need access."
                : "This account is locked after too many failed attempts. Wait 10 minutes, then try again.");
            return Page();
        }

        ModelState.AddModelError(string.Empty, "The email address or password is incorrect. Check both and try again.");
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

        public bool RememberMe { get; set; }
    }
}
