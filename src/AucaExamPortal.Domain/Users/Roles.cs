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
}
