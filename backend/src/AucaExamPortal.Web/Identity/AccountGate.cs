using AucaExamPortal.Domain.Users;

namespace AucaExamPortal.Web.Identity;

// Two things must be settled before a signed in person can use the portal:
// * A password an administrator chose must be replaced, because the administrator also knows it.
// * Administrators and the exam office must use two step sign in (when SignIn:RequireTwoFactorForStaff is on),
//   because one stolen password for those accounts reaches every exam and every mark.
public static class AccountGate
{
    public const string TwoFactorSetupPage = "/Account/TwoFactor";
    public const string ChangePasswordPage = "/Account/ChangePassword";

    private static readonly PathString[] StillOpen =
    [
        ChangePasswordPage, "/Account/Logout", "/Account/Login", "/Account/LoginWithCode", "/Error",
        "/api/v1/auth", "/api/v1/branding", "/api/v1/presentation", "/branding",
    ];

    public static bool MustChangePassword(HttpContext context) =>
        context.User.HasClaim(c => c.Type == AccountClaims.MustChangePassword);

    public static bool MustSetUpTwoFactor(HttpContext context) =>
        context.RequestServices.GetRequiredService<IConfiguration>().GetValue("SignIn:RequireTwoFactorForStaff", true)
        && (context.User.IsInRole(Roles.Administrator) || context.User.IsInRole(Roles.ExamOfficer))
        && !context.User.HasClaim("amr", "mfa");

    public static IApplicationBuilder UseAccountGate(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        if (context.User.Identity?.IsAuthenticated != true || StillOpen.Any(path => context.Request.Path.StartsWithSegments(path)))
        {
            await next();
            return;
        }

        var mustChangePassword = MustChangePassword(context);
        if (!mustChangePassword && context.Request.Path.StartsWithSegments(TwoFactorSetupPage))
        {
            await next();
            return;
        }

        var (page, code, detail) = mustChangePassword
            ? (ChangePasswordPage, "auth.password_change_required", "Your password was set by an administrator. Open Account settings and choose a new password.")
            : MustSetUpTwoFactor(context)
                ? (TwoFactorSetupPage, "auth.two_factor_setup_required", "Your role needs two step sign in. Open Two step sign in and set up an authenticator app.")
                : (null, null, null);
        if (page is null)
        {
            await next();
            return;
        }

        if (context.Request.Path.StartsWithSegments("/api"))
        {
            await Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Finish securing your account first.", detail: detail,
                extensions: new Dictionary<string, object?> { ["code"] = code }).ExecuteAsync(context);
            return;
        }

        context.Response.Redirect(page);
    });
}
