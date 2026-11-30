using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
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

    private static async Task<HttpResponseMessage> SignInAsync(HttpClient client, string email, string password)
    {
        var tokens = await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/csrf");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login") { Content = JsonContent.Create(new { email, password }) };
        request.Headers.Add("RequestVerificationToken", tokens.GetProperty("token").GetString());
        return await client.SendAsync(request);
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
