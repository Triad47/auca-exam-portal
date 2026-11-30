using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using AucaExamPortal.Domain.Users;
using AucaExamPortal.Infrastructure.Identity;
using AucaExamPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AucaExamPortal.ApiTests;

public sealed class SecurityControlsTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private static HttpClient Client(WebApplicationFactory<Program> app) => app.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false,
    });

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body)
    {
        var tokens = await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/csrf");
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("RequestVerificationToken", tokens.GetProperty("token").GetString());
        return await client.SendAsync(request);
    }

    private static async Task<string?> CodeAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    private async Task<ApplicationUser> AddUserAsync(string email, string role)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "Marie Curie" };
        Assert.True((await users.CreateAsync(user, PortalFactory.TestPassword)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
        return user;
    }

    [Fact]
    public async Task SignIn_SuccessAndFailure_AreInTheAuditLogWithTheirOutcome()
    {
        await AddUserAsync("audited@tests.auca.local", Roles.Student);
        using var client = Client(factory);
        await PostAsync(client, "/api/v1/auth/login", new { email = "audited@tests.auca.local", password = "Wrong@1234" });
        await PostAsync(client, "/api/v1/auth/login", new { email = "audited@tests.auca.local", password = PortalFactory.TestPassword });

        using var scope = factory.Services.CreateScope();
        var actions = await scope.ServiceProvider.GetRequiredService<AppDbContext>().AuditEntries
            .Where(e => e.UserName == "audited@tests.auca.local").OrderBy(e => e.Id).Select(e => new { e.Action, e.Details, e.RequestId }).ToListAsync();
        Assert.Equal(["SignInFailed", "SignedIn"], actions.Select(a => a.Action));
        Assert.Equal("Wrong password", actions[0].Details);
        Assert.All(actions, a => Assert.False(string.IsNullOrEmpty(a.RequestId)));
    }

    [Fact]
    public async Task TwoStepSignIn_RequiredForStaff_BlocksUntilSetUpThenAsksForTheCode()
    {
        var officer = await AddUserAsync("officer-2fa@tests.auca.local", Roles.ExamOfficer);
        using var strict = factory.WithWebHostBuilder(builder => builder.UseSetting("SignIn:RequireTwoFactorForStaff", "true"));
        using (var client = Client(strict))
        {
            Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(client, "/api/v1/auth/login", new { email = officer.Email, password = PortalFactory.TestPassword })).StatusCode);
            var session = await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/session");
            Assert.True(session.GetProperty("twoFactorSetupRequired").GetBoolean());
            var page = await client.GetAsync("/ExamOfficer/Index");
            Assert.Equal("/Account/TwoFactor", page.Headers.Location?.OriginalString);
        }

        string key;
        using (var scope = strict.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var stored = (await users.FindByIdAsync(officer.Id))!;
            await users.ResetAuthenticatorKeyAsync(stored);
            key = (await users.GetAuthenticatorKeyAsync(stored))!;
            await users.SetTwoFactorEnabledAsync(stored, true);
        }

        using var second = Client(strict);
        var password = await PostAsync(second, "/api/v1/auth/login", new { email = officer.Email, password = PortalFactory.TestPassword });
        Assert.Equal("auth.code_required", await CodeAsync(password));
        Assert.Equal(HttpStatusCode.Unauthorized, (await second.GetAsync("/api/v1/auth/session")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync(second, "/api/v1/auth/login/code", new { code = "000000" == Totp(key) ? "111111" : "000000" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(second, "/api/v1/auth/login/code", new { code = Totp(key) })).StatusCode);
        var signedIn = await second.GetFromJsonAsync<JsonElement>("/api/v1/auth/session");
        Assert.False(signedIn.GetProperty("twoFactorSetupRequired").GetBoolean());
    }

    [Theory]
    [InlineData("Password@2026")]
    [InlineData("Auca@2026xyz")]
    [InlineData("Lovelace#2026")]
    public async Task GuessablePassword_IsRefused(string password)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = $"{Guid.NewGuid():N}@tests.auca.local", Email = $"{Guid.NewGuid():N}@tests.auca.local", FullName = "Ada Lovelace" };
        var created = await users.CreateAsync(user, password);
        Assert.False(created.Succeeded);
    }

    [Fact]
    public async Task Search_ScriptedRepeatedly_IsLimitedPerPerson()
    {
        await AddUserAsync("searcher@tests.auca.local", Roles.Student);
        using var client = Client(factory);
        await PostAsync(client, "/api/v1/auth/login", new { email = "searcher@tests.auca.local", password = PortalFactory.TestPassword });
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 31; i++) { statuses.Add((await client.GetAsync("/Search?q=test")).StatusCode); }
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[^1]);
        Assert.DoesNotContain(HttpStatusCode.TooManyRequests, statuses.Take(30));
    }

    // The code an authenticator app would show now (RFC 6238: HMAC-SHA1, 30 second steps, 6 digits).
    private static string Totp(string base32Key)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bits = string.Concat(base32Key.TrimEnd('=').ToUpperInvariant().Select(c => Convert.ToString(alphabet.IndexOf(c), 2).PadLeft(5, '0')));
        var key = Enumerable.Range(0, bits.Length / 8).Select(i => Convert.ToByte(bits.Substring(i * 8, 8), 2)).ToArray();
        var counter = BitConverter.GetBytes(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
        if (BitConverter.IsLittleEndian) { Array.Reverse(counter); }
        var hash = HMACSHA1.HashData(key, counter);
        var offset = hash[^1] & 0x0F;
        var value = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (value % 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
    }
}
