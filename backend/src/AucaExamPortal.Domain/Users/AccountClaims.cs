namespace AucaExamPortal.Domain.Users;

public static class AccountClaims
{
    // Set when someone other than the account holder chose the password (an administrator resetting it,
    // creating the account, or the first administrator from configuration). Cleared by Change password.
    public const string MustChangePassword = "auca:must_change_password";
}
