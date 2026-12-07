using System.Net;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace AucaExamPortal.Web.Identity;

public sealed record SignInOutcome(bool Succeeded, bool Limited, string? Error, bool RequiresCode = false);

// The Razor sign in pages and the API sign in endpoints share this, so both apply the same limits, messages,
// audit entries and log lines.
public sealed class PortalSignIn(
    SignInManager<ApplicationUser> signInManager,
    IPasswordHasher<ApplicationUser> passwordHasher,
    FailedSignInLimiter failedSignIns,
    IntegrityDefaultsService integrityDefaults,
    AuditLog auditLog,
    TimeProvider clock,
    ILogger<PortalSignIn> logger)
{
    public const string Incorrect = "The email address or password is incorrect. Check both and try again.";
    public const string WrongCode = "That code is not right. Type the 6 digit code your authenticator app shows now, or one of your recovery codes.";

    // Checked against a password when the email has no account, so an unknown email takes as long as a known one
    // and response times do not reveal which accounts exist.
    private static readonly string DummyHash = new PasswordHasher<ApplicationUser>().HashPassword(new ApplicationUser(), "not a real password");

    public async Task<SignInOutcome> SignInAsync(string email, string password, IPAddress? from, CancellationToken cancellationToken)
    {
        var address = from?.ToString() ?? "unknown";
        var onCampus = await integrityDefaults.IsCampusAddressAsync(from, cancellationToken);
        if (RefuseIfLimited(email, address, onCampus) is { } limited) { return limited; }

        var account = await signInManager.UserManager.FindByEmailAsync(email);
        if (account is null)
        {
            passwordHasher.VerifyHashedPassword(new ApplicationUser(), DummyHash, password);
            await FailAsync(email, null, address, onCampus, "Unknown email address", cancellationToken);
            return new(false, false, Incorrect);
        }

        // Sign in cookies end when the browser closes. Lab computers are shared, so there is no "keep me signed in".
        var result = await signInManager.PasswordSignInAsync(account, password, isPersistent: false, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            await auditLog.RecordAccountEventAsync("SignedIn", account.Id, account.Email!, "Password", cancellationToken);
            return new(true, false, null);
        }

        if (result.RequiresTwoFactor)
        {
            return new(false, false, null, RequiresCode: true);
        }

        await FailAsync(email, account.Id, address, onCampus, result.IsLockedOut ? "Account locked" : "Wrong password", cancellationToken);
        // Only someone who knows the password learns that the account is locked or deactivated. Everyone else
        // gets the same answer as for an address that has no account.
        if (result.IsLockedOut && await signInManager.UserManager.CheckPasswordAsync(account, password))
        {
            return new(false, false, account.LockoutEnd?.Year >= 9000
                ? "This account has been deactivated. Contact the administrator if you still need access."
                : "This account is locked after too many wrong passwords. Wait 10 minutes, then try again, or ask the administrator to reset your password.");
        }

        return new(false, false, Incorrect);
    }

    // Second step for accounts with two step sign in: a code from the authenticator app, or a one time recovery code.
    public async Task<SignInOutcome> SignInWithCodeAsync(string code, IPAddress? from, CancellationToken cancellationToken)
    {
        var account = await signInManager.GetTwoFactorAuthenticationUserAsync();
        if (account is null)
        {
            return new(false, false, "Your sign in took too long. Enter your email address and password again.");
        }

        if (await signInManager.UserManager.IsLockedOutAsync(account))
        {
            return new(false, false, "This account cannot sign in right now. Wait 10 minutes or contact the administrator.");
        }

        var address = from?.ToString() ?? "unknown";
        var onCampus = await integrityDefaults.IsCampusAddressAsync(from, cancellationToken);
        if (RefuseIfLimited(account.Email!, address, onCampus) is { } limited) { return limited; }

        var cleaned = code.Trim().Replace(" ", string.Empty, StringComparison.Ordinal);
        var isAuthenticatorCode = cleaned.Length == 6 && cleaned.All(char.IsAsciiDigit);
        var result = isAuthenticatorCode
            ? await signInManager.TwoFactorAuthenticatorSignInAsync(cleaned, isPersistent: false, rememberClient: false)
            : await signInManager.TwoFactorRecoveryCodeSignInAsync(cleaned);
        if (result.Succeeded)
        {
            await auditLog.RecordAccountEventAsync("SignedIn", account.Id, account.Email!,
                isAuthenticatorCode ? "Password and authenticator code" : "Password and recovery code", cancellationToken);
            return new(true, false, null);
        }

        await FailAsync(account.Email!, account.Id, address, onCampus, result.IsLockedOut ? "Account locked" : "Wrong code", cancellationToken);
        return new(false, false, result.IsLockedOut
            ? "This account is locked after too many wrong codes. Wait 10 minutes, then try again, or ask the administrator."
            : WrongCode);
    }

    // Refusals are logged but not written to the audit log: once blocked, an attacker could otherwise fill it.
    private SignInOutcome? RefuseIfLimited(string email, string address, bool onCampus)
    {
        if (failedSignIns.IsBlocked(address, onCampus))
        {
            logger.LogWarning("Sign in refused for {Address} after too many failed attempts", address);
            return new(false, true,
                "Too many failed sign ins from this network. Wait 15 minutes, then try again, or ask the administrator to reset your password.");
        }

        if (failedSignIns.IsAccountBlocked(email, address))
        {
            logger.LogWarning("Sign in refused from {Address} after too many wrong passwords for one account", address);
            return new(false, true,
                "Too many wrong passwords for this account from this network. Wait 10 minutes, then try again, or ask the administrator to reset your password.");
        }

        return null;
    }

    private async Task FailAsync(string email, string? userId, string address, bool onCampus, string reason, CancellationToken cancellationToken)
    {
        var alert = failedSignIns.RecordFailure(email, address, onCampus, clock.GetUtcNow());
        logger.LogWarning("Sign in failed for account {UserId} from {Address}: {Reason}", userId, address, reason);
        await auditLog.RecordAccountEventAsync("SignInFailed", userId, email, reason, cancellationToken);
        if (alert == SignInAlert.None) { return; }

        var description = alert == SignInAlert.PortalWideBurst
            ? $"More than {FailedSignInLimiter.PortalWideAlertThreshold} failed sign ins across the portal in the last hour"
            : $"More than {FailedSignInLimiter.FailuresAllowed} failed sign ins from {address} in 15 minutes";
        logger.LogCritical("Possible attack on sign in: {Description}", description);
        await auditLog.RecordAccountEventAsync("SignInAttackSuspected", null, "Portal", description, cancellationToken);
    }
}
