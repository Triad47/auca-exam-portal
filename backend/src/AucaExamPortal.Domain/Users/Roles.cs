namespace AucaExamPortal.Domain.Users;

public static class Roles
{
    public const string Administrator = "Administrator";
    public const string ExamOfficer = "ExamOfficer";
    public const string Lecturer = "Lecturer";
    public const string Moderator = "Moderator";
    public const string Invigilator = "Invigilator";
    public const string Student = "Student";

    public static readonly IReadOnlyList<string> All =
        [Administrator, ExamOfficer, Lecturer, Moderator, Invigilator, Student];

    // Administrators run the whole portal, so they also hold every staff role. They never sit exams.
    public static readonly IReadOnlyList<string> GrantedToAdministrators =
        [ExamOfficer, Lecturer, Moderator, Invigilator];

    public static bool Grants(string? heldRole, string role) =>
        heldRole == role || (heldRole == Administrator && GrantedToAdministrators.Contains(role));
}
