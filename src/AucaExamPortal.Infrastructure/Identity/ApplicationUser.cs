using Microsoft.AspNetCore.Identity;

namespace AucaExamPortal.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public const int MaxFullNameLength = 150;
    public const int MaxStudentNumberLength = 20;

    public string FullName { get; set; } = string.Empty;

    public string? StudentNumber { get; set; }
}
