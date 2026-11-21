using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Domain.Users;

namespace AucaExamPortal.Application.Users;

public sealed record CreateUserRequest(string FullName, string Email, string Role, string? StudentNumber, string Password);

public sealed class UserService(IUserDirectory directory, AuditLog auditLog, IAppDbContext db)
{
    public Task<PagedList<UserListItemDto>> ListAsync(int page, string? role, CancellationToken cancellationToken) =>
        directory.ListAsync(page, role is not null && Roles.All.Contains(role) ? role : null, cancellationToken);

    public Task<IReadOnlyList<UserSummaryDto>> ListInRoleAsync(string role, CancellationToken cancellationToken) =>
        directory.ListInRoleAsync(role, cancellationToken);

    public async Task<Result<string>> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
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

        var created = await directory.CreateAsync(
            new NewUser(request.FullName.Trim(), request.Email.Trim(), request.Role, studentNumber, request.Password),
            cancellationToken);
        if (!created.Succeeded)
        {
            return created;
        }

        auditLog.Record("UserCreated", "User", created.Value, $"{request.Email.Trim()} as {request.Role}");
        await db.SaveChangesAsync(cancellationToken);
        return created;
    }
}
