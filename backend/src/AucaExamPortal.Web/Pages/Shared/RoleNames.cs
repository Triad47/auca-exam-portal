using AucaExamPortal.Domain.Users;

namespace AucaExamPortal.Web.Pages.Shared;

public static class RoleNames
{
    public static string Display(string role) => role switch
    {
        Roles.ExamOfficer => "Exam officer",
        _ => role,
    };
}
