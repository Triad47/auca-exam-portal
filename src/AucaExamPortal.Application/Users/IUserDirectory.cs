namespace AucaExamPortal.Application.Users;

public sealed record UserSummaryDto(string Id, string FullName, string Email, string? StudentNumber);

public sealed record UserListItemDto(string Id, string FullName, string Email, string? StudentNumber, string Role, bool IsActive = true);

public sealed record UserDetailsDto(
    string Id, string FullName, string Email, string? StudentNumber, string Role, bool IsActive, DateTimeOffset? LockedUntil, int FailedSignIns);

public sealed record NewUser(string FullName, string Email, string Role, string? StudentNumber, string Password);

// The account store lives in ASP.NET Core Identity (Infrastructure). Application code reaches it only through this port.
public interface IUserDirectory
{
    Task<Result<string>> CreateAsync(NewUser user, CancellationToken cancellationToken);

    Task<PagedList<UserListItemDto>> ListAsync(int page, string? role, string? search, CancellationToken cancellationToken);

    Task<UserDetailsDto?> GetDetailsAsync(string userId, CancellationToken cancellationToken);

    Task<Result> UpdateProfileAsync(string userId, string fullName, string email, string? studentNumber, CancellationToken cancellationToken);

    Task<Result> ChangeRoleAsync(string userId, string role, CancellationToken cancellationToken);

    Task<Result> SetPasswordAsync(string userId, string password, CancellationToken cancellationToken);

    // A deactivated account cannot sign in, and is signed out of any device within the next security check.
    Task<Result> SetActiveAsync(string userId, bool active, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserSummaryDto>> ListInRoleAsync(string role, CancellationToken cancellationToken);

    Task<bool> IsInRoleAsync(string userId, string role, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<string, UserSummaryDto>> GetByIdsAsync(
        IReadOnlyCollection<string> userIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserSummaryDto>> FindStudentsByNumberAsync(
        IReadOnlyCollection<string> studentNumbers, CancellationToken cancellationToken);
}
