using System.Net;
using AucaExamPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace AucaExamPortal.Web.Identity;

public sealed record SignInOutcome(bool Succeeded, bool Limited, string? Error);

// The Razor sign in page and the API sign in endpoint share this, so both apply the same limits, messages and logging.
public sealed class PortalSignIn(
    SignInManager<ApplicationUser> signInManager, FailedSignInLimiter failedSignIns, ILogger<PortalSignIn> logger)
{
    public const string Incorrect = "The email address or password is incorrect. Check both and try again.";

    public async Task<SignInOutcome> SignInAsync(string email, string password, IPAddress? from)
    {
        var address = from?.ToString() ?? "unknown";
        if (failedSignIns.IsBlocked(address))
        {
            logger.LogWarning("Sign in refused for {Address} after too many failed attempts", address);
            return new(false, true,
                "Too many failed sign ins from this network. Wait 15 minutes, then try again, or ask the administrator to reset your password.");
        }

        if (failedSignIns.IsAccountBlocked(email, address))
        {
            logger.LogWarning("Sign in refused for {Email} from {Address} after too many wrong passwords", email, address);
            return new(false, true,
                "Too many wrong passwords for this account from this network. Wait 10 minutes, then try again, or ask the administrator to reset your password.");
        }

        // Sign in cookies end when the browser closes. Lab computers are shared, so there is no "keep me signed in".
        var result = await signInManager.PasswordSignInAsync(email, password, isPersistent: false, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            return new(true, false, null);
        }

        failedSignIns.RecordFailure(email, address);
        if (result.IsLockedOut)
        {
            logger.LogWarning("Sign in blocked for locked account {Email} from {Address}", email, address);
            // Only someone who knows the password learns that the account is locked or deactivated. Everyone else
            // gets the same answer as for an address that has no account.
            var account = await signInManager.UserManager.FindByEmailAsync(email);
            if (account is not null && await signInManager.UserManager.CheckPasswordAsync(account, password))
            {
                return new(false, false, account.LockoutEnd?.Year >= 9000
                    ? "This account has been deactivated. Contact the administrator if you still need access."
                    : "This account is locked after too many wrong passwords. Wait 10 minutes, then try again, or ask the administrator to reset your password.");
            }
        }

        return new(false, false, Incorrect);
    }
}
