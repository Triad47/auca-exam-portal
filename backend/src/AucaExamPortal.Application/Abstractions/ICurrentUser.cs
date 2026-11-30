namespace AucaExamPortal.Application.Abstractions;

public interface ICurrentUser
{
    string? UserId { get; }

    string? UserName { get; }

    string? IpAddress { get; }

    string? RequestId { get; }

    bool IsInRole(string role);
}
