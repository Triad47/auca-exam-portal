using AucaExamPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Infrastructure.Identity;

// Applies the minimum password length the administrator sets in Settings, on top of Identity's fixed rules
// (at least 8 characters, with a capital, a small letter, a number and a symbol).
internal sealed class SettingsPasswordValidator(AppDbContext db) : IPasswordValidator<ApplicationUser>
{
    public async Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
    {
        var minimum = await db.PortalSettings.AsNoTracking().Select(s => (int?)s.MinimumPasswordLength).SingleOrDefaultAsync() ?? 0;
        return password is not null && password.Length < minimum
            ? IdentityResult.Failed(new IdentityError
            {
                Code = "PasswordTooShortForPortal",
                Description = $"Passwords must be at least {minimum} characters long.",
            })
            : IdentityResult.Success;
    }
}
