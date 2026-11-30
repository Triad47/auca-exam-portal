using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Users;
using AucaExamPortal.Web.Api;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;

namespace AucaExamPortal.Web.Identity;

public static class IdentityEndpoints
{
    public static void MapPortalIdentity<TUser>(this IEndpointRouteBuilder endpoints) where TUser : IdentityUser
    {
        var group = endpoints.MapGroup("/api/v1/auth").RequireAuthorization().AddEndpointFilter<ApiAntiforgeryFilter>();
        group.MapGet("/csrf", (HttpContext context, IAntiforgery antiforgery) =>
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            return Results.Ok(new { token = tokens.RequestToken });
        }).AllowAnonymous().WithName("IssueAntiforgeryToken");
        group.MapPost("/login", LoginAsync).AllowAnonymous().WithName("SignIn");
        group.MapGet("/session", SessionAsync).WithName("CurrentSession");
        group.MapPost("/logout", async (SignInManager<TUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        }).WithName("SignOut");
    }

    private static async Task<IResult> LoginAsync(LoginRequest request, HttpContext context, PortalSignIn portalSignIn)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(request, new ValidationContext(request), errors, validateAllProperties: true))
        {
            return Results.ValidationProblem(errors.SelectMany(e => e.MemberNames.Select(name => (name, e.ErrorMessage!)))
                .GroupBy(e => e.name).ToDictionary(g => g.Key, g => g.Select(e => e.Item2).ToArray()));
        }

        var outcome = await portalSignIn.SignInAsync(request.Email, request.Password, context.Connection.RemoteIpAddress);
        if (outcome.Succeeded)
        {
            return Results.NoContent();
        }

        return outcome.Limited
            ? Results.Problem(statusCode: StatusCodes.Status429TooManyRequests, title: "Sign in is paused.", detail: outcome.Error,
                extensions: new Dictionary<string, object?> { ["code"] = "auth.limited" })
            : Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Sign in was not accepted.", detail: outcome.Error,
                extensions: new Dictionary<string, object?> { ["code"] = "auth.sign_in_failed" });
    }

    private static async Task<IResult> SessionAsync(
        ICurrentUser currentUser, IUserDirectory users, HttpContext context, CancellationToken cancellationToken)
    {
        var people = await users.GetByIdsAsync([currentUser.UserId!], cancellationToken);
        return people.TryGetValue(currentUser.UserId!, out var account)
            ? Results.Ok(new
            {
                account.Id, account.FullName, account.Email, roles = Roles.All.Where(currentUser.IsInRole).ToArray(),
                mustChangePassword = context.User.HasClaim(c => c.Type == AccountClaims.MustChangePassword),
            })
            : Results.Unauthorized();
    }

    public sealed record LoginRequest(
        [property: Required(ErrorMessage = "Enter your email address.")]
        [property: EmailAddress(ErrorMessage = "Enter a valid email address, for example name@auca.ac.rw.")]
        [property: StringLength(256, ErrorMessage = "Keep your email address to 256 characters or fewer.")]
        string Email,
        [property: Required(ErrorMessage = "Enter your password.")]
        [property: StringLength(4096, ErrorMessage = "Keep your password to 4096 characters or fewer.")] string Password);
}
