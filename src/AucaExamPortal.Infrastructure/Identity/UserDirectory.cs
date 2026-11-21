using System.Linq.Expressions;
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
        return Result<string>.Success(account.Id);
    }

    public Task<PagedList<UserListItemDto>> ListAsync(int page, string? role, CancellationToken cancellationToken)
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

        return accounts
            .AsNoTracking()
            .OrderBy(a => a.user.FullName)
            .Select(a => new UserListItemDto(a.user.Id, a.user.FullName, a.user.Email!, a.user.StudentNumber, a.RoleName))
            .ToPagedListAsync(page, cancellationToken);
    }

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
