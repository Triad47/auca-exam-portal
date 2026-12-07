using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Infrastructure.Identity;
using AucaExamPortal.Web.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QRCoder;

namespace AucaExamPortal.Web.Pages.Account;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TwoFactorModel(
    UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, AuditLog auditLog) : PageModel
{
    private const string Issuer = "AUCA Exam Portal";

    [BindProperty]
    [Required(ErrorMessage = "Enter the 6 digit code your authenticator app shows.")]
    [StringLength(7, MinimumLength = 6, ErrorMessage = "Enter the 6 digit code your authenticator app shows.")]
    public string Code { get; set; } = string.Empty;

    public bool Enabled { get; private set; }

    public bool Required { get; private set; }

    public string? SharedKey { get; private set; }

    public string? QrCodeDataUri { get; private set; }

    public IReadOnlyList<string> RecoveryCodes { get; private set; } = [];

    public bool CanReplaceRecoveryCodes => Enabled && User.HasClaim("amr", "mfa");

    public async Task<IActionResult> OnGetAsync() => await LoadAsync() is null ? Challenge() : Page();

    public async Task<IActionResult> OnPostEnableAsync()
    {
        var user = await LoadAsync();
        if (user is null) { return Challenge(); }
        if (Enabled) { return Page(); }
        if (!ModelState.IsValid) { return Page(); }

        var valid = await userManager.VerifyTwoFactorTokenAsync(
            user, userManager.Options.Tokens.AuthenticatorTokenProvider, Code.Replace(" ", string.Empty, StringComparison.Ordinal));
        if (!valid)
        {
            ModelState.AddModelError(nameof(Code), "That code is not right. Check the time on your phone is correct, then type the code the app shows now.");
            return Page();
        }

        if (!(await userManager.SetTwoFactorEnabledAsync(user, true)).Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Two step sign in could not be enabled. Reload this page and try again.");
            return Page();
        }

        await auditLog.RecordAccountEventAsync("TwoFactorEnabled", user.Id, user.Email!, null, HttpContext.RequestAborted);
        await ReplaceRecoveryCodesAsync(user);
        // This sign in has now proved the second step, so the rest of the portal opens without signing in again.
        await signInManager.SignInWithClaimsAsync(user, isPersistent: false, [new Claim("amr", "mfa")]);
        Enabled = true;
        return Page();
    }

    public async Task<IActionResult> OnPostNewRecoveryCodesAsync()
    {
        var user = await LoadAsync();
        if (user is null) { return Challenge(); }
        ModelState.Clear();
        if (!CanReplaceRecoveryCodes) { return Forbid(); }
        await ReplaceRecoveryCodesAsync(user);
        if (RecoveryCodes.Count > 0)
        {
            await auditLog.RecordAccountEventAsync("RecoveryCodesReplaced", user.Id, user.Email!, null, HttpContext.RequestAborted);
        }

        return Page();
    }

    private async Task ReplaceRecoveryCodesAsync(ApplicationUser user)
    {
        var codes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
        if (codes is null)
        {
            ModelState.AddModelError(string.Empty, "Recovery codes could not be saved. Reload this page and try again.");
            return;
        }

        RecoveryCodes = [.. codes];
    }

    private async Task<ApplicationUser?> LoadAsync()
    {
        var user = await signInManager.ValidateSecurityStampAsync(User);
        if (user is null || user.LockoutEnd?.Year >= 9000) { return null; }
        Enabled = user.TwoFactorEnabled;
        Required = AccountGate.MustSetUpTwoFactor(HttpContext) || (Enabled && !User.HasClaim("amr", "mfa"));
        if (Enabled) { return user; }

        var key = await userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(key))
        {
            if (!(await userManager.ResetAuthenticatorKeyAsync(user)).Succeeded)
            {
                return null;
            }

            await signInManager.RefreshSignInAsync(user);
            key = await userManager.GetAuthenticatorKeyAsync(user);
        }

        SharedKey = string.Join(' ', key!.Chunk(4).Select(part => new string(part))).ToLowerInvariant();
        var uri = $"otpauth://totp/{Uri.EscapeDataString(Issuer)}:{Uri.EscapeDataString(user.Email!)}?secret={key}&issuer={Uri.EscapeDataString(Issuer)}&digits=6";
        var png = new PngByteQRCode(QRCodeGenerator.GenerateQrCode(uri, QRCodeGenerator.ECCLevel.M)).GetGraphic(6);
        QrCodeDataUri = $"data:image/png;base64,{Convert.ToBase64String(png)}";
        return user;
    }
}
