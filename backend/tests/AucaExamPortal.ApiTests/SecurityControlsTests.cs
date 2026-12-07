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

    [Theory]
    [InlineData("TRACE")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    [InlineData("PATCH")]
    [InlineData("PROPFIND")]
    public async Task Pages_OtherMethods_AreRefusedWithoutRunningThePage(string method)
    {
        using var client = Client(factory);
        await PostAsync(client, "/api/v1/auth/login", new { email = "student@tests.auca.local", password = PortalFactory.TestPassword });

        foreach (var path in new[] { "/", "/Student/Index", "/Account/Login", "/css/site.css" })
        {
            using var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
            Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
            Assert.Equal(["GET", "HEAD", "POST"], response.Content.Headers.Allow);
        }
    }

    [Fact]
    public async Task LiveUpdates_FromAnotherSite_AreRefused()
    {
        using var client = Client(factory);
        await PostAsync(client, "/api/v1/auth/login", new { email = "student@tests.auca.local", password = PortalFactory.TestPassword });

        async Task<HttpStatusCode> NegotiateFrom(string? origin)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/hubs/exam-monitoring/negotiate?negotiateVersion=1");
            if (origin is not null) { request.Headers.Add("Origin", origin); }
            using var response = await client.SendAsync(request);
            return response.StatusCode;
        }

        Assert.Equal(HttpStatusCode.Forbidden, await NegotiateFrom("https://evil.example"));
        Assert.Equal(HttpStatusCode.Forbidden, await NegotiateFrom("https://students.localhost"));
        Assert.Equal(HttpStatusCode.Forbidden, await NegotiateFrom("https://localhost:8443"));
        Assert.Equal(HttpStatusCode.Forbidden, await NegotiateFrom("http://localhost"));
        Assert.Equal(HttpStatusCode.Forbidden, await NegotiateFrom("null"));
        Assert.Equal(HttpStatusCode.OK, await NegotiateFrom("https://localhost"));
        Assert.Equal(HttpStatusCode.OK, await NegotiateFrom(null));
    }

    [Fact]
    public async Task Responses_IsolateThePortal_AndCookiesRevealNothing()
    {
        using var client = Client(factory);
        using var page = await client.GetAsync("/Account/Login");
        Assert.Equal("DENY", Assert.Single(page.Headers.GetValues("X-Frame-Options")));
        Assert.Equal("same-origin", Assert.Single(page.Headers.GetValues("Cross-Origin-Opener-Policy")));
        Assert.Equal("same-origin", Assert.Single(page.Headers.GetValues("Cross-Origin-Resource-Policy")));
        Assert.Contains("frame-src 'none'", Assert.Single(page.Headers.GetValues("Content-Security-Policy")));

        using var signIn = await PostAsync(client, "/api/v1/auth/login", new { email = "student@tests.auca.local", password = PortalFactory.TestPassword });
        var cookies = page.Headers.GetValues("Set-Cookie").Concat(signIn.Headers.GetValues("Set-Cookie")).ToList();
        Assert.DoesNotContain(cookies, c => c.Contains("AspNetCore", StringComparison.OrdinalIgnoreCase));
        var session = Assert.Single(cookies, c => c.StartsWith("auca.session=", StringComparison.Ordinal));
        Assert.Contains("secure", session, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", session, StringComparison.OrdinalIgnoreCase);

        using var home = await client.GetAsync("/Student/Results");
        Assert.Equal(HttpStatusCode.OK, home.StatusCode);
        Assert.True(home.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task Favicon_Anonymous_ReturnsThePortalIcon()
    {
        using var client = Client(factory);
        using var favicon = await client.GetAsync("/favicon.ico");
        Assert.Equal(HttpStatusCode.MovedPermanently, favicon.StatusCode);
        using var logo = await client.GetAsync(favicon.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, logo.StatusCode);
        Assert.Equal("image/png", logo.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task LiveConnection_StopsWorking_OnceTheAccountIsChanged()
    {
        var invigilator = await AddUserAsync("revoked-invigilator@tests.auca.local", Roles.Invigilator);
        var cookie = await SignInCookieAsync(invigilator.Email!);
        using var socket = await OpenLiveConnectionAsync(cookie);
        await ReceiveAsync(socket);

        // Still valid: the call reaches the service, which says this invigilator has no such session.
        var before = await InvokeAsync(socket, "1");
        Assert.NotNull(before);
        Assert.NotEqual(Ended, before);
        Assert.NotEqual("closed", before);

        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            await users.UpdateSecurityStampAsync((await users.FindByIdAsync(invigilator.Id))!);
        }

        Assert.Contains(await InvokeAsync(socket, "2"), new[] { Ended, "closed" });
    }

    [Fact]
    public async Task LiveConnections_OnePersonCannotHoldHundreds()
    {
        var student = await AddUserAsync("many-sockets@tests.auca.local", Roles.Student);
        var cookie = await SignInCookieAsync(student.Email!);
        var limit = AucaExamPortal.Web.Hubs.CurrentSignInHubFilter.MaxConnectionsPerPerson;
        var open = new List<System.Net.WebSockets.WebSocket>();
        try
        {
            for (var i = 0; i < limit; i++)
            {
                open.Add(await OpenLiveConnectionAsync(cookie));
                Assert.Equal("{}", (await ReceiveAsync(open[^1])).TrimEnd('\u001e'));
            }

            using var extra = await OpenLiveConnectionAsync(cookie);
            Assert.Equal("{}", (await ReceiveAsync(extra)).TrimEnd('\u001e'));
            // The server closes it straight after the handshake, saying why.
            var closing = await ReceiveAsync(extra);
            Assert.True(closing.Contains("\"type\":7", StringComparison.Ordinal) || closing.Contains("closed", StringComparison.Ordinal), closing);

            // Closing one frees a place.
            await open[0].CloseAsync(System.Net.WebSockets.WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
            open[0].Dispose();
            open.RemoveAt(0);
            await Task.Delay(500);
            using var again = await OpenLiveConnectionAsync(cookie);
            Assert.Equal("{}", (await ReceiveAsync(again)).TrimEnd('\u001e'));
        }
        finally
        {
            open.ForEach(s => s.Dispose());
        }
    }

    private async Task<string> SignInCookieAsync(string email)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = false,
        });
        var csrf = await client.GetAsync("/api/v1/auth/csrf");
        using var login = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
        {
            Content = JsonContent.Create(new { email, password = PortalFactory.TestPassword }),
        };
        login.Headers.Add("Cookie", string.Join("; ", csrf.Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0])));
        login.Headers.Add("RequestVerificationToken", (await csrf.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString());
        return string.Join("; ", (await client.SendAsync(login)).Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0]));
    }

    // Opens the live monitor connection the way the browser does, and sends the protocol handshake.
    private async Task<System.Net.WebSockets.WebSocket> OpenLiveConnectionAsync(string cookie)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false, HandleCookies = false,
        });
        using var negotiate = new HttpRequestMessage(HttpMethod.Post, "/hubs/exam-monitoring/negotiate?negotiateVersion=1");
        negotiate.Headers.Add("Cookie", cookie);
        var token = (await (await client.SendAsync(negotiate)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("connectionToken").GetString();
        var sockets = factory.Server.CreateWebSocketClient();
        sockets.ConfigureRequest = request => { request.Scheme = "https"; request.Headers.Cookie = cookie; };
        var socket = await sockets.ConnectAsync(new Uri($"wss://localhost/hubs/exam-monitoring?id={token}"), CancellationToken.None);
        await SendAsync(socket, """{"protocol":"json","version":1}""");
        return socket;
    }

    private static string Ended => AucaExamPortal.Web.Hubs.CurrentSignInHubFilter.Ended;

    private static async Task<string?> InvokeAsync(System.Net.WebSockets.WebSocket socket, string id)
    {
        await SendAsync(socket, $$"""{"type":1,"invocationId":"{{id}}","target":"JoinSession","arguments":[987654]}""");
        while (true)
        {
            foreach (var frame in (await ReceiveAsync(socket)).Split('\u001e', StringSplitOptions.RemoveEmptyEntries))
            {
                var message = JsonDocument.Parse(frame).RootElement;
                if (message.TryGetProperty("invocationId", out var invocation) && invocation.GetString() is { } got && (got == id || got == "closed"))
                {
                    return message.TryGetProperty("error", out var error) ? error.GetString() : null;
                }
            }
        }
    }

    private static Task SendAsync(System.Net.WebSockets.WebSocket socket, string message) =>
        socket.SendAsync(System.Text.Encoding.UTF8.GetBytes(message + "\u001e"), System.Net.WebSockets.WebSocketMessageType.Text, true, CancellationToken.None);

    private static async Task<string> ReceiveAsync(System.Net.WebSockets.WebSocket socket)
    {
        var buffer = new byte[8192];
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var result = await socket.ReceiveAsync(buffer, timeout.Token);
        // The hub closes the connection of a sign in that is no longer valid.
        return result.MessageType == System.Net.WebSockets.WebSocketMessageType.Close
            ? $$"""{"invocationId":"closed","error":"closed"}"""
            : System.Text.Encoding.UTF8.GetString(buffer, 0, result.Count);
    }

    [Fact]
    public async Task ChangePassword_GuessingTheCurrentPassword_IsSlowedDown()
    {
        var student = await AddUserAsync("guessed-password@tests.auca.local", Roles.Student);
        using var client = Client(factory);
        await PostAsync(client, "/api/v1/auth/login", new { email = student.Email, password = PortalFactory.TestPassword });
        var page = await client.GetStringAsync("/Account/ChangePassword");
        var token = System.Text.RegularExpressions.Regex.Match(page, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;

        async Task<HttpStatusCode> GuessAsync(string guess)
        {
            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token, ["Input.CurrentPassword"] = guess,
                ["Input.NewPassword"] = "Another@Pass123", ["Input.ConfirmPassword"] = "Another@Pass123",
            });
            using var response = await client.PostAsync("/Account/ChangePassword", form);
            return response.StatusCode;
        }

        for (var i = 0; i < 5; i++) { Assert.Equal(HttpStatusCode.OK, await GuessAsync($"Guess@{i}0000")); }
        Assert.Equal(HttpStatusCode.TooManyRequests, await GuessAsync(PortalFactory.TestPassword));
    }

    [Fact]
    public async Task NewTranscripts_FromAScript_AreLimited()
    {
        var student = await AddUserAsync("transcript-script@tests.auca.local", Roles.Student);
        using var client = Client(factory);
        await PostAsync(client, "/api/v1/auth/login", new { email = student.Email, password = PortalFactory.TestPassword });
        var page = await client.GetStringAsync("/Student/Transcripts");
        var token = System.Text.RegularExpressions.Regex.Match(page, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;

        async Task<HttpStatusCode> IssueAsync()
        {
            using var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token });
            using var response = await client.PostAsync("/Student/Transcripts?handler=Issue", form);
            return response.StatusCode;
        }

        for (var i = 0; i < 5; i++) { Assert.NotEqual(HttpStatusCode.TooManyRequests, await IssueAsync()); }
        Assert.Equal(HttpStatusCode.TooManyRequests, await IssueAsync());
    }

    [Fact]
    public async Task EveryRequest_FromOnePerson_HasACeiling()
    {
        // A separate copy of the portal, so its limits start empty.
        using var portal = factory.WithWebHostBuilder(_ => { });
        using var client = Client(portal);
        await PostAsync(client, "/api/v1/auth/login", new { email = "student@tests.auca.local", password = PortalFactory.TestPassword });

        for (var i = 0; i < 300; i++)
        {
            using var allowed = await client.GetAsync("/api/v1/auth/session");
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        using var refused = await client.GetAsync("/api/v1/auth/session");
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.True(int.Parse(Assert.Single(refused.Headers.GetValues("Retry-After")), System.Globalization.CultureInfo.InvariantCulture) >= 1);
        Assert.Equal("rate.limited", await CodeAsync(refused));

        // Pages explain the refusal instead of failing silently.
        using var page = await client.GetAsync("/Student/Index");
        Assert.Equal(HttpStatusCode.TooManyRequests, page.StatusCode);
        Assert.Contains("Too many requests", await page.Content.ReadAsStringAsync());

        // Handing in an exam is never refused by a limit. This one has no anti forgery token, so the page itself turns
        // it away; what matters is that the limit let it through.
        using var submit = new HttpRequestMessage(HttpMethod.Post, "/Student/Attempt?handler=Submit") { Content = JsonContent.Create(new { attemptId = 1, sessionToken = "x" }) };
        using var submitted = await client.SendAsync(submit);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, submitted.StatusCode);
    }

    [Fact]
    public async Task EveryRequest_FromOneAddress_HasACeiling_HighEnoughForACampusRush()
    {
        using var portal = factory.WithWebHostBuilder(_ => { });
        using var client = Client(portal);
        // About 400 students signing in at exam start from the campus's one address, three requests each.
        for (var i = 0; i < 1200; i++)
        {
            using var allowed = await client.GetAsync("/api/v1/auth/csrf");
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        using var refused = await client.GetAsync("/api/v1/auth/csrf");
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Equal("rate.limited", await CodeAsync(refused));
        // Images, styles and scripts are files, served before the limit, so a refused visitor still sees a styled page.
        using var style = await client.GetAsync("/css/site.css");
        Assert.Equal(HttpStatusCode.OK, style.StatusCode);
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
