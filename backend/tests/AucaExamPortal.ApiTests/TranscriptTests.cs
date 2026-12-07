using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AucaExamPortal.Application.Results;
using AucaExamPortal.Domain.Results;
using AucaExamPortal.Domain.Scheduling;
using AucaExamPortal.Infrastructure.Identity;
using AucaExamPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AucaExamPortal.ApiTests;

public sealed class TranscriptTests : IAsyncLifetime
{
    private const string Code = "ABCD2345EFGH";
    private readonly PortalFactory _factory = new();
    private int _transcriptId;
    private int _sessionId;
    private string _studentId = string.Empty;
    private string _adminId = string.Empty;

    public async Task InitializeAsync()
    {
        await ((IAsyncLifetime)_factory).InitializeAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        _studentId = (await db.Users.SingleAsync(u => u.Email == "student@tests.auca.local")).Id;
        _adminId = (await db.Users.SingleAsync(u => u.Email == "admin@tests.auca.local")).Id;
        var room = new Room("Transcript test room", 30);
        db.Rooms.Add(room);
        await db.SaveChangesAsync();
        var when = new DateTimeOffset(2026, 11, 20, 7, 0, 0, TimeSpan.Zero);
        var session = new ExamSession(1, "Final examination", when, 120, room.Id);
        db.ExamSessions.Add(session);
        await db.SaveChangesAsync();
        _sessionId = session.Id;
        var entry = new ResultEntry(ResultChain.GenesisHash, session.Id, _studentId, 76, 100, when, _adminId, "Graded");
        await AppendCheckpointAsync(scope.ServiceProvider, db, entry);
        db.ResultEntries.Add(entry);
        db.ResultPublications.Add(new ResultPublication(session.Id, _adminId, when));
        await db.SaveChangesAsync();
        var transcript = new Transcript(_studentId, Code, when, [entry]);
        db.Transcripts.Add(transcript);
        await db.SaveChangesAsync();
        _transcriptId = transcript.Id;

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var other = new ApplicationUser { UserName = "other@tests.auca.local", Email = "other@tests.auca.local", FullName = "Other student" };
        Assert.True((await users.CreateAsync(other, PortalFactory.TestPassword)).Succeeded);
        Assert.True((await users.AddToRoleAsync(other, "Student")).Succeeded);
    }

    public async Task DisposeAsync() => await ((IAsyncLifetime)_factory).DisposeAsync();

    private HttpClient Client() => _factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false,
    });

    private static async Task LoginAsync(HttpClient client, string email = "student@tests.auca.local")
    {
        var token = (await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/csrf")).GetProperty("token").GetString();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
        {
            Content = JsonContent.Create(new { email, password = PortalFactory.TestPassword }),
        };
        request.Headers.Add("RequestVerificationToken", token);
        Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(request)).StatusCode);
    }

    [Theory]
    [InlineData("View", "inline")]
    [InlineData("Download", "attachment")]
    public async Task Pdf_OwnTranscript_ReturnsProtectedPdfWithCorrectDisposition(string handler, string disposition)
    {
        using var client = Client();
        await LoginAsync(client);
        var response = await client.GetAsync($"/Student/Transcripts?handler={handler}&id={_transcriptId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(disposition, response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(bytes, 0, 8));
        var policy = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains(handler == "View" ? "object-src 'self'" : "object-src 'none'", policy);
    }

    [Theory]
    [InlineData("View")]
    [InlineData("Download")]
    public async Task Pdf_AnotherStudent_Returns404(string handler)
    {
        using var client = Client();
        await LoginAsync(client, "other@tests.auca.local");
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/Student/Transcripts?handler={handler}&id={_transcriptId}")).StatusCode);
        var preview = await client.GetStringAsync($"/Student/Transcripts?preview={_transcriptId}");
        Assert.DoesNotContain(Code, preview);
    }

    [Fact]
    public async Task Pdf_Anonymous_RedirectsToSignInWithoutReturningDocument()
    {
        using var client = Client();
        var response = await client.GetAsync($"/Student/Transcripts?handler=View&id={_transcriptId}");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
        Assert.NotEqual("application/pdf", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Preview_OwnTranscript_ShowsLogoQrAndSummaryWithNormalHtmlPolicy()
    {
        using var client = Client();
        await LoginAsync(client);
        var response = await client.GetAsync("/Student/Transcripts");
        var html = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(Code, html);
        Assert.Contains("/images/auca-logo-256.png", html);
        Assert.Contains("Credit weighted average", html);
        Assert.Contains("76.0%", html);
        Assert.Contains("object-src 'none'", Assert.Single(response.Headers.GetValues("Content-Security-Policy")));
        Assert.Matches("data:image/png;base64,[A-Za-z0-9+/=]+", html);
    }

    [Theory]
    [InlineData("genuine", "Genuine. This transcript matches")]
    [InlineData("corrected", "out of date")]
    [InlineData("tampered", "Do not rely on this transcript")]
    [InlineData("correction removed", "Do not rely on this transcript")]
    [InlineData("unknown", "No transcript has this code")]
    public async Task Verify_AnonymousScannedCode_ShowsAuthoritativeVerdict(string scenario, string expected)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (scenario is "corrected" or "correction removed")
        {
            var prior = await db.ResultEntries.SingleAsync();
            var correction = new ResultEntry(prior.Hash, _sessionId, _studentId, 90, 100,
                prior.RecordedAt.AddDays(1), _adminId, "Corrected after appeal");
            await AppendCheckpointAsync(scope.ServiceProvider, db, correction);
            db.ResultEntries.Add(correction);
            await db.SaveChangesAsync();
            if (scenario == "correction removed")
            {
                await db.ResultEntries.Where(entry => entry.Id == correction.Id).ExecuteDeleteAsync();
            }
        }
        if (scenario == "tampered")
        {
            await db.Database.ExecuteSqlRawAsync("UPDATE ResultEntries SET Score = 99");
        }
        using var client = Client();
        var response = await client.GetAsync("/Verify?code=" + (scenario == "unknown" ? "ZZZZZZZZZZZZ" : Code));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(expected, await response.Content.ReadAsStringAsync());
        if (scenario == "correction removed")
        {
            await LoginAsync(client, "admin@tests.auca.local");
            var integrity = await client.GetStringAsync("/ExamOfficer/Integrity");
            Assert.Contains("Recent marks may be missing.", integrity);

            using var student = Client();
            await LoginAsync(student);
            var tokens = await student.GetFromJsonAsync<JsonElement>("/api/v1/auth/csrf");
            using var issue = new HttpRequestMessage(HttpMethod.Post, "/Student/Transcripts?handler=Issue");
            issue.Headers.Add("RequestVerificationToken", tokens.GetProperty("token").GetString());
            using var blocked = await student.SendAsync(issue);
            Assert.Equal(HttpStatusCode.OK, blocked.StatusCode);
            Assert.Contains("Transcripts are unavailable while the results record is being checked.", await blocked.Content.ReadAsStringAsync());
            Assert.Equal(1, await db.Transcripts.CountAsync());
        }
    }

    private static async Task AppendCheckpointAsync(IServiceProvider services, AppDbContext db, ResultEntry entry)
    {
        var checkpoint = await db.ResultChainCheckpoints.SingleAsync();
        var previous = new ResultCheckpoint(checkpoint.EntryCount, checkpoint.LastHash);
        checkpoint.Append(entry);
        services.GetRequiredService<IResultCheckpointStore>().Append(previous, new ResultCheckpoint(checkpoint.EntryCount, checkpoint.LastHash));
    }

    [Fact]
    public async Task Pdf_CustomBranding_SupportsUploadedLogoAndUnicodeFilename()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var settings = AucaExamPortal.Domain.Settings.PortalSettings.CreateDefault();
        settings.Update("Université de test", "École", "2026/2027", 1, 0, true, true, 8, null, false);
        var environment = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
        await using var stream = environment.WebRootFileProvider.GetFileInfo("images/auca-logo-256.png").CreateReadStream();
        using var image = new MemoryStream();
        await stream.CopyToAsync(image);
        settings.SetLogo(image.ToArray(), "image/png", new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero));
        db.PortalSettings.Add(settings);
        await db.SaveChangesAsync();

        using var client = Client();
        await LoginAsync(client);
        var response = await client.GetAsync($"/Student/Transcripts?handler=View&id={_transcriptId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("École", response.Content.Headers.ContentDisposition!.FileNameStar);
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(await response.Content.ReadAsByteArrayAsync(), 0, 8));
        Assert.Contains("/branding/logo?v=", await client.GetStringAsync("/Student/Transcripts"));
    }

    [Fact]
    public async Task Pdf_ViewAndDownload_ShareLimitWhileHtmlPreviewRemainsAvailable()
    {
        using var client = Client();
        await LoginAsync(client);
        for (var request = 0; request < 10; request++)
        {
            var handler = request % 2 == 0 ? "View" : "Download";
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/Student/Transcripts?handler={handler}&id={_transcriptId}")).StatusCode);
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.GetAsync($"/Student/Transcripts?handler=View&id={_transcriptId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Student/Transcripts")).StatusCode);
    }
}
