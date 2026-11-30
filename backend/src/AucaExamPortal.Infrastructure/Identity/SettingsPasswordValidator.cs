using AucaExamPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Infrastructure.Identity;

// Applies the minimum password length the administrator sets in Settings, on top of Identity's fixed rules
// (at least 8 characters, with a capital, a small letter, a number and a symbol). Also refuses the passwords an
// attacker tries first against every account: the university's name, the person's own name or number, and the
// commonest words people dress up with a capital, a digit and a symbol.
internal sealed class SettingsPasswordValidator(AppDbContext db) : IPasswordValidator<ApplicationUser>
{
    private static readonly string[] CommonWords =
    [
        "password", "passw0rd", "motdepasse", "qwerty", "azerty", "welcome", "letmein", "iloveyou", "changeme",
        "exam", "exams", "rwanda", "kigali", "university", "monkey", "dragon",
    ];

    public async Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
    {
        if (password is null) { return IdentityResult.Success; }
        var minimum = await db.PortalSettings.AsNoTracking().Select(s => (int?)s.MinimumPasswordLength).SingleOrDefaultAsync() ?? 0;
        if (password.Length < minimum)
        {
            return Failed("PasswordTooShortForPortal", $"Passwords must be at least {minimum} characters long.");
        }

        var lower = password.ToLowerInvariant();
        if (lower.Contains("auca", StringComparison.Ordinal))
        {
            return Failed("PasswordHasPortalName", "Do not use AUCA in your password. It is the first thing someone guessing would try.");
        }

        var personal = (user.FullName ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Append(user.StudentNumber ?? string.Empty)
            .Select(part => part.ToLowerInvariant().Trim('.', ','))
            .Where(part => part.Length >= 4);
        if (personal.Any(part => lower.Contains(part, StringComparison.Ordinal)))
        {
            return Failed("PasswordHasPersonalDetails", "Do not use your name or student number in your password.");
        }

        // "Password@2026" is still "password" to an attacker, so only the letters are compared.
        var letters = new string([.. lower.Where(char.IsLetter)]);
        if (CommonWords.Contains(letters))
        {
            return Failed("PasswordTooCommon", "This password is one of the first ones attackers try. Choose words that mean something only to you.");
        }

        return IdentityResult.Success;
    }

    private static IdentityResult Failed(string code, string description) =>
        IdentityResult.Failed(new IdentityError { Code = code, Description = description });
}
