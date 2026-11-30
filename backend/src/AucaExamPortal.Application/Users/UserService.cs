using System.Security.Cryptography;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Users;

public sealed record CreateUserRequest(string FullName, string Email, string Role, string? StudentNumber, string Password);

public sealed record UpdateUserRequest(string UserId, string FullName, string Email, string? StudentNumber);

public sealed class UserService(IUserDirectory directory, AuditLog auditLog, IAppDbContext db, ICurrentUser currentUser)
{
    private static readonly string[] StaffRoles = [Roles.Administrator, Roles.ExamOfficer, Roles.Lecturer, Roles.Moderator, Roles.Invigilator];

    public Task<PagedList<UserListItemDto>> ListAsync(int page, string? role, string? search, CancellationToken cancellationToken) =>
        directory.ListAsync(page, role is not null && Roles.All.Contains(role) ? role : null,
            string.IsNullOrWhiteSpace(search) ? null : search.Trim()[..Math.Min(search.Trim().Length, 100)], cancellationToken);

    public Task<UserDetailsDto?> GetAsync(string userId, CancellationToken cancellationToken) =>
        directory.GetDetailsAsync(userId, cancellationToken);

    public bool IsCurrentUser(string userId) => currentUser.UserId == userId;

    public async Task<Result> UpdateAsync(UpdateUserRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.Administrator)) { return Result.Failure("Only an administrator can change accounts."); }
        var user = await directory.GetDetailsAsync(request.UserId, cancellationToken);
        if (user is null) { return Result.Failure("This account no longer exists."); }
        var studentNumber = string.IsNullOrWhiteSpace(request.StudentNumber) ? null : request.StudentNumber.Trim();
        if (user.Role == Roles.Student && studentNumber is null) { return Result.Failure("Enter the student number. Every student account needs one."); }
        if (user.Role != Roles.Student && studentNumber is not null) { return Result.Failure("Only student accounts have a student number. Clear that field."); }
        if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Email))
        {
            return Result.Failure("Enter the full name and email address.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var updated = await directory.UpdateProfileAsync(user.Id, request.FullName.Trim(), request.Email.Trim(), studentNumber, cancellationToken);
        if (!updated.Succeeded) { return updated; }
        auditLog.Record("UserUpdated", "User", user.Id, Changes(
            ("Name", user.FullName, request.FullName.Trim()), ("Email", user.Email, request.Email.Trim()), ("Student number", user.StudentNumber, studentNumber)));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return updated;
    }

    // Staff can move between staff roles. Students and staff are separate kinds of account, so that change means a new account.
    public async Task<Result> ChangeRoleAsync(string userId, string role, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.Administrator)) { return Result.Failure("Only an administrator can change roles."); }
        if (currentUser.UserId == userId) { return Result.Failure("You cannot change your own role. Ask another administrator."); }
        var user = await directory.GetDetailsAsync(userId, cancellationToken);
        if (user is null) { return Result.Failure("This account no longer exists."); }
        if (user.Role == role) { return Result.Success(); }
        if (!StaffRoles.Contains(role) || !StaffRoles.Contains(user.Role))
        {
            return Result.Failure("Roles can only change between staff roles. Create a separate account to move between staff and student.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var changed = await directory.ChangeRoleAsync(userId, role, cancellationToken);
        if (!changed.Succeeded) { return changed; }
        auditLog.Record("UserRoleChanged", "User", userId, $"{user.Email}: {user.Role} to {role}");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return changed;
    }

    // Returns a one-time password for the administrator to hand over. It is never stored or emailed in plain text.
    public async Task<Result<string>> ResetPasswordAsync(string userId, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.Administrator)) { return Result<string>.Failure("Only an administrator can reset passwords."); }
        var user = await directory.GetDetailsAsync(userId, cancellationToken);
        if (user is null) { return Result<string>.Failure("This account no longer exists."); }
        var minimum = await db.PortalSettings.Select(s => (int?)s.MinimumPasswordLength).SingleOrDefaultAsync(cancellationToken) ?? 8;
        var password = TemporaryPassword(Math.Max(minimum, 12));
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var reset = await directory.SetPasswordAsync(userId, password, cancellationToken);
        if (!reset.Succeeded) { return Result<string>.Failure(reset.Error!); }
        auditLog.Record("UserPasswordReset", "User", userId, $"{user.Email}. Two step sign in was reset and a new password must be chosen at the next sign in");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<string>.Success(password);
    }

    public async Task<Result> SetActiveAsync(string userId, bool active, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.Administrator)) { return Result.Failure("Only an administrator can deactivate accounts."); }
        if (currentUser.UserId == userId) { return Result.Failure("You cannot deactivate your own account."); }
        var user = await directory.GetDetailsAsync(userId, cancellationToken);
        if (user is null) { return Result.Failure("This account no longer exists."); }
        if (user.IsActive == active) { return Result.Success(); }
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var changed = await directory.SetActiveAsync(userId, active, cancellationToken);
        if (!changed.Succeeded) { return changed; }
        auditLog.Record(active ? "UserReactivated" : "UserDeactivated", "User", userId, user.Email);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return changed;
    }

    private static string Changes(params (string Field, string? Before, string? After)[] fields)
    {
        var changed = fields.Where(f => f.Before != f.After).Select(f => $"{f.Field}: {f.Before ?? "none"} to {f.After ?? "none"}").ToList();
        return changed.Count == 0 ? "No change" : string.Join("; ", changed);
    }

    // Letters that are easy to tell apart when read aloud or copied by hand, plus the classes Identity requires.
    private static string TemporaryPassword(int length)
    {
        const string upper = "ABCDEFGHJKMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnpqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "@#$%&*!?";
        var all = upper + lower + digits;
        var chars = new List<char>
        {
            upper[RandomNumberGenerator.GetInt32(upper.Length)],
            lower[RandomNumberGenerator.GetInt32(lower.Length)],
            digits[RandomNumberGenerator.GetInt32(digits.Length)],
            symbols[RandomNumberGenerator.GetInt32(symbols.Length)],
        };
        while (chars.Count < length) { chars.Add(all[RandomNumberGenerator.GetInt32(all.Length)]); }
        return new string(chars.OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue)).ToArray());
    }

    public Task<IReadOnlyList<UserSummaryDto>> ListInRoleAsync(string role, CancellationToken cancellationToken) =>
        directory.ListInRoleAsync(role, cancellationToken);

    public async Task<Result<string>> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.Administrator)) { return Result<string>.Failure("Only an administrator can create accounts."); }
        if (!Roles.All.Contains(request.Role))
        {
            return Result<string>.Failure("Choose one of the listed roles.");
        }

        var studentNumber = string.IsNullOrWhiteSpace(request.StudentNumber) ? null : request.StudentNumber.Trim();
        if (request.Role == Roles.Student && studentNumber is null)
        {
            return Result<string>.Failure("Enter the student number. Every student account needs one.");
        }

        if (request.Role != Roles.Student && studentNumber is not null)
        {
            return Result<string>.Failure("Only student accounts have a student number. Clear that field for staff.");
        }

        // The account and its audit entry are saved together, so an account can never appear without a record of who made it.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var created = await directory.CreateAsync(
            new NewUser(request.FullName.Trim(), request.Email.Trim(), request.Role, studentNumber, request.Password),
            cancellationToken);
        if (!created.Succeeded)
        {
            return created;
        }

        auditLog.Record("UserCreated", "User", created.Value, $"{request.Email.Trim()} as {request.Role}");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return created;
    }
}
