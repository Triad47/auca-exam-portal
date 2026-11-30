using AucaExamPortal.Application;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Users;
using AucaExamPortal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests;

public sealed class FakeCurrentUser(string? userId, string? userName = null) : ICurrentUser
{
    public string? UserId { get; set; } = userId;

    public string? UserName { get; set; } = userName;

    public string? Role { get; set; }

    public bool IsInRole(string role) => Roles.Grants(Role, role);
}

public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}

// Reads real user rows from the test database and keeps roles in memory, so tests do not need ASP.NET Core Identity.
public sealed class FakeUserDirectory(AppDbContext db) : IUserDirectory
{
    private readonly Dictionary<string, string> _roles = [];

    public void SetRole(string userId, string role) => _roles[userId] = role;

    public string? RoleFor(string userId) => _roles.GetValueOrDefault(userId);

    public Task<Result<string>> CreateAsync(NewUser user, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Account creation is covered by Identity, not these tests.");

    public Task<PagedList<UserListItemDto>> ListAsync(int page, string? role, string? search, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Not used by these tests.");

    public Task<UserDetailsDto?> GetDetailsAsync(string userId, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Account management is covered by Identity, not these tests.");

    public Task<Result> UpdateProfileAsync(string userId, string fullName, string email, string? studentNumber, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Account management is covered by Identity, not these tests.");

    public Task<Result> ChangeRoleAsync(string userId, string role, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Account management is covered by Identity, not these tests.");

    public Task<Result> SetPasswordAsync(string userId, string password, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Account management is covered by Identity, not these tests.");

    public Task<Result> SetActiveAsync(string userId, bool active, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Account management is covered by Identity, not these tests.");

    public async Task<IReadOnlyList<UserSummaryDto>> ListInRoleAsync(string role, CancellationToken cancellationToken)
    {
        var ids = _roles.Where(r => r.Value == role).Select(r => r.Key).ToList();
        return (await GetByIdsAsync(ids, cancellationToken)).Values.ToList();
    }

    public Task<bool> IsInRoleAsync(string userId, string role, CancellationToken cancellationToken) =>
        Task.FromResult(_roles.GetValueOrDefault(userId) == role);

    public async Task<IReadOnlyDictionary<string, UserSummaryDto>> GetByIdsAsync(
        IReadOnlyCollection<string> userIds, CancellationToken cancellationToken) =>
        await db.Users
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new UserSummaryDto(u.Id, u.FullName, u.Email!, u.StudentNumber))
            .ToDictionaryAsync(u => u.Id, cancellationToken);

    public async Task<IReadOnlyList<UserSummaryDto>> FindStudentsByNumberAsync(
        IReadOnlyCollection<string> studentNumbers, CancellationToken cancellationToken) =>
        await db.Users
            .Where(u => u.StudentNumber != null && studentNumbers.Contains(u.StudentNumber))
            .Select(u => new UserSummaryDto(u.Id, u.FullName, u.Email!, u.StudentNumber))
            .ToListAsync(cancellationToken);
}
