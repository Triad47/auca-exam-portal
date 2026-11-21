namespace AucaExamPortal.Application.Abstractions;

public interface ICurrentUser
{
    string? UserId { get; }

    string? UserName { get; }

    bool IsInRole(string role);
}
