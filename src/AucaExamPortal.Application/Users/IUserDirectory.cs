namespace AucaExamPortal.Application.Users;

public sealed record UserSummaryDto(string Id, string FullName, string Email, string? StudentNumber);

public sealed record UserListItemDto(string Id, string FullName, string Email, string? StudentNumber, string Role);

public sealed record NewUser(string FullName, string Email, string Role, string? StudentNumber, string Password);

// The account store lives in ASP.NET Core Identity (Infrastructure). Application code reaches it only through this port.
public interface IUserDirectory
{
    Task<Result<string>> CreateAsync(NewUser user, CancellationToken cancellationToken);

    Task<PagedList<UserListItemDto>> ListAsync(int page, string? role, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserSummaryDto>> ListInRoleAsync(string role, CancellationToken cancellationToken);

    Task<bool> IsInRoleAsync(string userId, string role, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<string, UserSummaryDto>> GetByIdsAsync(
        IReadOnlyCollection<string> userIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserSummaryDto>> FindStudentsByNumberAsync(
        IReadOnlyCollection<string> studentNumbers, CancellationToken cancellationToken);
}
