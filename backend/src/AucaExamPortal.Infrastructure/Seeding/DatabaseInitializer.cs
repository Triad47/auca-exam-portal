using AucaExamPortal.Domain.Users;
using AucaExamPortal.Infrastructure.Identity;
using AucaExamPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AucaExamPortal.Infrastructure.Seeding;

// Safe to run on every start in any environment: it only applies pending migrations, adds missing roles,
// and creates the first administrator when none exists yet.
public sealed class DatabaseInitializer(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IConfiguration configuration,
    ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await db.Database.MigrateAsync(cancellationToken);
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        await EnsureFirstAdministratorAsync();
    }

    private async Task EnsureFirstAdministratorAsync()
    {
        if ((await userManager.GetUsersInRoleAsync(Roles.Administrator)).Count > 0)
        {
            return;
        }

        var email = configuration["Bootstrap:AdminEmail"];
        var password = configuration["Bootstrap:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("No administrator exists. Set Bootstrap:AdminEmail and Bootstrap:AdminPassword to create the first one");
            return;
        }

        var admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "System Administrator" };
        var created = await userManager.CreateAsync(admin, password);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not create the first administrator: {string.Join(" ", created.Errors.Select(e => e.Description))}");
        }

        await userManager.AddToRoleAsync(admin, Roles.Administrator);
        await userManager.AddClaimAsync(admin, new System.Security.Claims.Claim(AccountClaims.MustChangePassword, "true"));
        logger.LogInformation("Created the first administrator {Email}. Remove Bootstrap:AdminPassword from the configuration now", email);
    }
}
