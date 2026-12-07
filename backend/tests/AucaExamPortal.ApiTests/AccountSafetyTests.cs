using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Users;
using AucaExamPortal.Infrastructure.Identity;
using AucaExamPortal.Web.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace AucaExamPortal.ApiTests;

public sealed class AccountSafetyTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private HttpClient Client() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false,
    });

    private async Task<ApplicationUser> AddUserAsync(string email, string role, Func<UserManager<ApplicationUser>, ApplicationUser, Task>? change = null)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "Grace Hopper" };
        Assert.True((await users.CreateAsync(user, PortalFactory.TestPassword)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
        if (change is not null) { await change(users, user); }
        return user;
    }

    private static Task<HttpResponseMessage> SignInAsync(HttpClient client, string email, string password) =>
        PostAuthAsync(client, "login", new { email, password });

    private static async Task<HttpResponseMessage> PostAuthAsync(HttpClient client, string operation, object credentials)
    {
        var tokens = await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/csrf");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/auth/{operation}") { Content = JsonContent.Create(credentials) };
        request.Headers.Add("RequestVerificationToken", tokens.GetProperty("token").GetString());
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task SignInWithCode_IdentityRecoveryCode_CanBeUsedOnce()
    {
        const string email = "recovery@tests.auca.local";
        var recoveryCode = string.Empty;
        await AddUserAsync(email, Roles.Student, async (users, user) =>
        {
            Assert.True((await users.ResetAuthenticatorKeyAsync(user)).Succeeded);
            Assert.True((await users.SetTwoFactorEnabledAsync(user, true)).Succeeded);
            recoveryCode = Assert.Single((await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 1))!);
        });

        using var first = Client();
        using var second = Client();
        await RequireCodeAsync(first);
        using var accepted = await PostAuthAsync(first, "login/code", new { code = recoveryCode });
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        using var page = await first.GetAsync("/Account/TwoFactor");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.True(page.Headers.CacheControl?.NoStore);
        Assert.Contains("Make new recovery codes", await page.Content.ReadAsStringAsync());

        await RequireCodeAsync(second);
        using var reused = await PostAuthAsync(second, "login/code", new { code = recoveryCode });
        Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);

        static async Task RequireCodeAsync(HttpClient client)
        {
            using var response = await SignInAsync(client, email, PortalFactory.TestPassword);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("auth.code_required", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        }
    }

    [Fact]
    public async Task SetPasswordAsync_ResetsAuthenticatorAndClearsSavedRecoveryCodes()
    {
        var account = await AddUserAsync("reset-recovery@tests.auca.local", Roles.Student, async (users, user) =>
        {
            Assert.True((await users.ResetAuthenticatorKeyAsync(user)).Succeeded);
            Assert.True((await users.SetTwoFactorEnabledAsync(user, true)).Succeeded);
            Assert.NotNull(await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 2));
        });
        using var scope = factory.Services.CreateScope();
        var directory = scope.ServiceProvider.GetRequiredService<IUserDirectory>();
        var reset = await directory.SetPasswordAsync(account.Id, "NewTemporary@123", CancellationToken.None);
        Assert.True(reset.Succeeded, reset.Error);

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var updated = (await users.FindByIdAsync(account.Id))!;
        Assert.False(await users.GetTwoFactorEnabledAsync(updated));
        Assert.Equal(0, await users.CountRecoveryCodesAsync(updated));
        Assert.Contains(await users.GetClaimsAsync(updated), claim => claim.Type == AccountClaims.MustChangePassword);
    }

    private static async Task<string?> DetailAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString();

    [Fact]
    public async Task TemporaryPassword_SignedIn_AllowsOnlyChangingIt()
    {
        await AddUserAsync("temporary@tests.auca.local", Roles.Administrator,
            (users, user) => users.AddClaimAsync(user, new Claim(AccountClaims.MustChangePassword, "true")));
        using var client = Client();
        Assert.Equal(HttpStatusCode.NoContent, (await SignInAsync(client, "temporary@tests.auca.local", PortalFactory.TestPassword)).StatusCode);

        var session = await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/session");
        Assert.True(session.GetProperty("mustChangePassword").GetBoolean());

        var courses = await client.GetAsync("/api/v1/courses");
        Assert.Equal(HttpStatusCode.Forbidden, courses.StatusCode);
        Assert.Equal("auth.password_change_required",
            (await courses.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        var page = await client.GetAsync("/Admin/Users");
        Assert.Equal(HttpStatusCode.Redirect, page.StatusCode);
        Assert.Equal("/Account/ChangePassword", page.Headers.Location?.OriginalString);

        using var setup = await client.GetAsync("/Account/TwoFactor");
        Assert.Equal("/Account/ChangePassword", setup.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task LockedAccount_WrongPassword_AnswersLikeAnUnknownEmail()
    {
        await AddUserAsync("locked@tests.auca.local", Roles.Student,
            (users, user) => users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(10)));
        using var client = Client();

        Assert.Equal(PortalSignIn.Incorrect, await DetailAsync(await SignInAsync(client, "locked@tests.auca.local", "Wrong@1234")));
        Assert.Equal(PortalSignIn.Incorrect, await DetailAsync(await SignInAsync(client, "nobody@tests.auca.local", "Wrong@1234")));
        Assert.Contains("locked", await DetailAsync(await SignInAsync(client, "locked@tests.auca.local", PortalFactory.TestPassword)));
    }

    [Fact]
    public async Task WrongPasswords_FromOneNetwork_PauseOnlyThatAccountThere()
    {
        await AddUserAsync("target@tests.auca.local", Roles.Student);
        await AddUserAsync("classmate@tests.auca.local", Roles.Student);
        using var client = Client();
        for (var attempt = 0; attempt < FailedSignInLimiter.AccountFailuresAllowed; attempt++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(client, "target@tests.auca.local", "Wrong@1234")).StatusCode);
        }

        var paused = await SignInAsync(client, "target@tests.auca.local", PortalFactory.TestPassword);
        Assert.Equal(HttpStatusCode.TooManyRequests, paused.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SignInAsync(Client(), "classmate@tests.auca.local", PortalFactory.TestPassword)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.False(await users.IsLockedOutAsync((await users.FindByEmailAsync("target@tests.auca.local"))!));
    }
}
