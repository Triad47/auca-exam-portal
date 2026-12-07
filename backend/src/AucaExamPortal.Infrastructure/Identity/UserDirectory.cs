using System.Linq.Expressions;
using System.Security.Claims;
using AucaExamPortal.Application;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Users;
using AucaExamPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Infrastructure.Identity;

internal sealed class UserDirectory(UserManager<ApplicationUser> userManager, AppDbContext db) : IUserDirectory
{
    public async Task<Result<string>> CreateAsync(NewUser user, CancellationToken cancellationToken)
    {
        if (user.StudentNumber is not null
            && await db.Users.AnyAsync(u => u.StudentNumber == user.StudentNumber, cancellationToken))
        {
            return Result<string>.Failure($"Student number {user.StudentNumber} already belongs to another account.");
        }

        var account = new ApplicationUser
        {
            UserName = user.Email,
            Email = user.Email,
            EmailConfirmed = true,
            FullName = user.FullName,
            StudentNumber = user.StudentNumber,
        };

        var created = await userManager.CreateAsync(account, user.Password);
        if (!created.Succeeded)
        {
            return Result<string>.Failure(string.Join(" ", created.Errors.Select(e => e.Description)));
        }

        await userManager.AddToRoleAsync(account, user.Role);
        await userManager.AddClaimAsync(account, new Claim(AccountClaims.MustChangePassword, "true"));
        return Result<string>.Success(account.Id);
    }

    // Deactivation is a lockout that never ends. Lockouts from mistyped passwords last minutes, so anything
    // locked beyond this point was switched off by an administrator.
    private static readonly DateTimeOffset DeactivatedFrom = new(9000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public Task<PagedList<UserListItemDto>> ListAsync(int page, string? role, string? search, CancellationToken cancellationToken)
    {
        var accounts =
            from user in db.Users
            join userRole in db.UserRoles on user.Id equals userRole.UserId
            join identityRole in db.Roles on userRole.RoleId equals identityRole.Id
            select new { user, RoleName = identityRole.Name! };

        if (role is not null)
        {
            accounts = accounts.Where(a => a.RoleName == role);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            accounts = accounts.Where(a => a.user.FullName.ToLower().Contains(term)
                || a.user.Email!.ToLower().Contains(term)
                || (a.user.StudentNumber != null && a.user.StudentNumber.Contains(term)));
        }

        return accounts
            .AsNoTracking()
            .OrderBy(a => a.user.FullName)
            .Select(a => new UserListItemDto(a.user.Id, a.user.FullName, a.user.Email!, a.user.StudentNumber, a.RoleName,
                a.user.LockoutEnd == null || a.user.LockoutEnd < DeactivatedFrom))
            .ToPagedListAsync(page, cancellationToken);
    }

    public async Task<UserDetailsDto?> GetDetailsAsync(string userId, CancellationToken cancellationToken)
    {
        var account = await (
            from user in db.Users.AsNoTracking()
            join userRole in db.UserRoles on user.Id equals userRole.UserId
            join identityRole in db.Roles on userRole.RoleId equals identityRole.Id
            where user.Id == userId
            select new { user, RoleName = identityRole.Name! }).FirstOrDefaultAsync(cancellationToken);
        if (account is null) { return null; }
        var lockout = account.user.LockoutEnd;
        var active = lockout is null || lockout < DeactivatedFrom;
        return new UserDetailsDto(account.user.Id, account.user.FullName, account.user.Email!, account.user.StudentNumber, account.RoleName,
            active, active && lockout > DateTimeOffset.UtcNow ? lockout : null, account.user.AccessFailedCount);
    }

    public async Task<Result> UpdateProfileAsync(string userId, string fullName, string email, string? studentNumber, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) { return Result.Failure("This account no longer exists."); }
        if (studentNumber is not null && await db.Users.AnyAsync(u => u.StudentNumber == studentNumber && u.Id != userId, cancellationToken))
        {
            return Result.Failure($"Student number {studentNumber} already belongs to another account.");
        }

        user.FullName = fullName;
        user.StudentNumber = studentNumber;
        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            var emailChanged = await userManager.SetEmailAsync(user, email);
            if (!emailChanged.Succeeded) { return Failure(emailChanged); }
            await userManager.SetUserNameAsync(user, email);
            user.EmailConfirmed = true;
        }

        var updated = await userManager.UpdateAsync(user);
        return updated.Succeeded ? Result.Success() : Failure(updated);
    }

    public async Task<Result> ChangeRoleAsync(string userId, string role, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) { return Result.Failure("This account no longer exists."); }
        var current = await userManager.GetRolesAsync(user);
        var removed = await userManager.RemoveFromRolesAsync(user, current);
        if (!removed.Succeeded) { return Failure(removed); }
        var added = await userManager.AddToRoleAsync(user, role);
        if (!added.Succeeded) { return Failure(added); }

        // The new role applies at the next request instead of whenever the old sign-in cookie expires.
        var revoked = await userManager.UpdateSecurityStampAsync(user);
        return revoked.Succeeded ? Result.Success() : Failure(revoked);
    }

    public async Task<Result> SetPasswordAsync(string userId, string password, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) { return Result.Failure("This account no longer exists."); }
        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var reset = await userManager.ResetPasswordAsync(user, token, password);
        if (!reset.Succeeded) { return Failure(reset); }
        var clearedFailures = await userManager.ResetAccessFailedCountAsync(user);
        if (!clearedFailures.Succeeded) { return Failure(clearedFailures); }
        if (user.LockoutEnd is { } end && end < DeactivatedFrom)
        {
            var unlocked = await userManager.SetLockoutEndDateAsync(user, null);
            if (!unlocked.Succeeded) { return Failure(unlocked); }
        }

        // A reset replaces every credential, so someone who lost their phone can set two step sign in up again.
        if (user.TwoFactorEnabled)
        {
            var disabled = await userManager.SetTwoFactorEnabledAsync(user, false);
            if (!disabled.Succeeded) { return Failure(disabled); }
            var replacedKey = await userManager.ResetAuthenticatorKeyAsync(user);
            if (!replacedKey.Succeeded) { return Failure(replacedKey); }
        }

        if (await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 0) is null)
        {
            return Result.Failure("Recovery codes could not be cleared. Try resetting the password again.");
        }

        if (!(await userManager.GetClaimsAsync(user)).Any(c => c.Type == AccountClaims.MustChangePassword))
        {
            var marked = await userManager.AddClaimAsync(user, new Claim(AccountClaims.MustChangePassword, "true"));
            if (!marked.Succeeded) { return Failure(marked); }
        }
        return Result.Success();
    }

    public async Task<Result> SetActiveAsync(string userId, bool active, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) { return Result.Failure("This account no longer exists."); }
        var enabled = await userManager.SetLockoutEnabledAsync(user, true);
        if (!enabled.Succeeded) { return Failure(enabled); }
        var changed = await userManager.SetLockoutEndDateAsync(user, active ? null : DateTimeOffset.MaxValue);
        if (!changed.Succeeded) { return Failure(changed); }
        var updated = active
            ? await userManager.ResetAccessFailedCountAsync(user)
            : await userManager.UpdateSecurityStampAsync(user);
        return updated.Succeeded ? Result.Success() : Failure(updated);
    }

    private static Result Failure(IdentityResult result) => Result.Failure(string.Join(" ", result.Errors.Select(e => e.Description)));

    public async Task<IReadOnlyList<UserSummaryDto>> ListInRoleAsync(string role, CancellationToken cancellationToken) =>
        await UsersInRole(role).OrderBy(u => u.FullName).Select(ToSummary).ToListAsync(cancellationToken);

    public Task<bool> IsInRoleAsync(string userId, string role, CancellationToken cancellationToken) =>
        (
            from userRole in db.UserRoles
            join identityRole in db.Roles on userRole.RoleId equals identityRole.Id
            where userRole.UserId == userId && identityRole.Name == role
            select userRole)
            .AnyAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<string, UserSummaryDto>> GetByIdsAsync(
        IReadOnlyCollection<string> userIds, CancellationToken cancellationToken)
    {
        // EF Core translates Contains only for plain arrays and lists, not every collection type a caller might pass.
        var ids = userIds.Distinct().ToArray();
        return await db.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(ToSummary)
            .ToDictionaryAsync(u => u.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<UserSummaryDto>> FindStudentsByNumberAsync(
        IReadOnlyCollection<string> studentNumbers, CancellationToken cancellationToken)
    {
        var numbers = studentNumbers.ToArray();
        return await UsersInRole(Roles.Student)
            .Where(u => u.StudentNumber != null && numbers.Contains(u.StudentNumber))
            .Select(ToSummary)
            .ToListAsync(cancellationToken);
    }

    // Sorting and filtering must happen before projecting to the DTO, or EF Core cannot translate them to SQL.
    private static readonly Expression<Func<ApplicationUser, UserSummaryDto>> ToSummary =
        u => new UserSummaryDto(u.Id, u.FullName, u.Email!, u.StudentNumber);

    private IQueryable<ApplicationUser> UsersInRole(string role) =>
        from user in db.Users.AsNoTracking()
        join userRole in db.UserRoles on user.Id equals userRole.UserId
        join identityRole in db.Roles on userRole.RoleId equals identityRole.Id
        where identityRole.Name == role
        select user;
}
