using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Web.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Account;

public sealed class LoginWithCodeModel(PortalSignIn portalSignIn) : PageModel
{
    [BindProperty]
    [Required(ErrorMessage = "Enter the code from your authenticator app.")]
    [StringLength(20, ErrorMessage = "Enter the 6 digit code, or a recovery code.")]
    public string Code { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var signIn = await portalSignIn.SignInWithCodeAsync(Code, HttpContext.Connection.RemoteIpAddress, HttpContext.RequestAborted);
        if (signIn.Succeeded)
        {
            return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : "/");
        }

        ModelState.AddModelError(string.Empty, signIn.Error!);
        return Page();
    }
}
