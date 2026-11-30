using AucaExamPortal.Domain.Users;

namespace AucaExamPortal.Web.Identity;

// Someone signed in with a password an administrator chose can only change it or sign out. Until then the
// administrator also knows the password, so nothing they do could be attributed to them alone.
public static class PasswordChangeGate
{
    private static readonly PathString[] StillOpen =
    [
        "/Account/ChangePassword", "/Account/Logout", "/Account/Login", "/Error",
        "/api/v1/auth", "/api/v1/branding", "/api/v1/presentation", "/branding",
    ];

    public static IApplicationBuilder UsePasswordChangeGate(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        if (!context.User.HasClaim(c => c.Type == AccountClaims.MustChangePassword)
            || StillOpen.Any(path => context.Request.Path.StartsWithSegments(path)))
        {
            await next();
            return;
        }

        if (context.Request.Path.StartsWithSegments("/api"))
        {
            await Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Change your password first.",
                detail: "Your password was set by an administrator. Open Account settings and choose a new password.",
                extensions: new Dictionary<string, object?> { ["code"] = "auth.password_change_required" }).ExecuteAsync(context);
            return;
        }

        context.Response.Redirect("/Account/ChangePassword");
    });
}
