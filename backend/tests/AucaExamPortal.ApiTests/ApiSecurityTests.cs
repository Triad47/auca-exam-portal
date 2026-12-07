using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using AucaExamPortal.Application.Exams;
using AucaExamPortal.Application.QuestionBank;
using AucaExamPortal.Domain.Exams;
using AucaExamPortal.Domain.QuestionBank;
using AucaExamPortal.Domain.Scheduling;
using AucaExamPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AucaExamPortal.ApiTests;

public sealed class ApiSecurityTests(PortalFactory factory) : IClassFixture<PortalFactory>
{
    private HttpClient Client() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false,
    });

    private static async Task<string> TokenAsync(HttpClient client)
    {
        var tokens = await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/csrf");
        return tokens.GetProperty("token").GetString()!;
    }

    private static async Task LoginAsync(HttpClient client, string email)
    {
        client.DefaultRequestHeaders.Remove("RequestVerificationToken");
        client.DefaultRequestHeaders.Add("RequestVerificationToken", await TokenAsync(client));
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = PortalFactory.TestPassword, rememberMe = false });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        client.DefaultRequestHeaders.Remove("RequestVerificationToken");
    }

    [Fact]
    public async Task ExamRoom_ResumeInAnotherTab_KeepsCredentialInCookieAndInvalidatesTheOldView()
    {
        const string studentEmail = "student@tests.auca.local";
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTimeOffset.UtcNow;
        var student = await db.Users.SingleAsync(user => user.Email == studentEmail);
        var course = await db.Courses.Include(course => course.Enrollments).SingleAsync(course => course.Code == "TEST 100");
        course.Enroll(student.Id, now);
        var room = new Room("Browser test room", 20);
        db.Rooms.Add(room);
        await db.SaveChangesAsync();
        var session = new ExamSession(course.Id, "Browser test exam", now.AddMinutes(-1), 60, room.Id);
        db.ExamSessions.Add(session);
        await db.SaveChangesAsync();
        var question = new ApprovedQuestionDto(1, new SaveQuestionRequest(course.Id, "Sample statement.", QuestionType.TrueFalse,
            "Sample", QuestionDifficulty.Easy, 1, [], [], null, null, true, null, []));
        var exam = new Exam(session.Id, course.Id, session.Title);
        exam.Publish(JsonSerializer.Serialize(new PublishedExamContent([new PublishedSection("Questions", [question], [])])), now);
        db.Exams.Add(exam);
        await db.SaveChangesAsync();

        using var client = Client();
        await LoginAsync(client, studentEmail);
        client.DefaultRequestHeaders.Add("RequestVerificationToken", await TokenAsync(client));
        async Task<(string Path, string Html)> StartAsync()
        {
            using var form = new FormUrlEncodedContent([new("sessionId", session.Id.ToString())]);
            using var start = await client.PostAsync("/Student?handler=StartExam", form);
            Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
            var cookie = Assert.Single(start.Headers.GetValues("Set-Cookie"), value => value.StartsWith("exam_token_", StringComparison.Ordinal));
            Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
            var path = start.Headers.Location!.OriginalString;
            var html = await client.GetStringAsync(path);
            Assert.DoesNotContain(cookie.Split(';')[0].Split('=')[1], html);
            Assert.DoesNotContain("data-session-token", html);
            return (path, html);
        }

        var oldView = await StartAsync();
        var newView = await StartAsync();
        Assert.Equal(oldView.Path, newView.Path);
        var attemptId = int.Parse(newView.Path.Split('/').Last());
        var questionId = Guid.Parse(Regex.Match(newView.Html, "data-question-id=\"([^\"]+)\"").Groups[1].Value);
        var previousId = Regex.Match(oldView.Html, "data-view-id=\"([A-F0-9]{64})\"").Groups[1].Value;
        var currentId = Regex.Match(newView.Html, "data-view-id=\"([A-F0-9]{64})\"").Groups[1].Value;
        Assert.NotEqual(previousId, currentId);

        Task<HttpResponseMessage> SaveAsync(string viewId) => client.PostAsJsonAsync(newView.Path + "?handler=SaveAnswer",
            new { attemptId, viewId, questionId, optionIds = Array.Empty<Guid>(), answerText = "true" });
        using var refused = await SaveAsync(previousId);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        using var saved = await SaveAsync(currentId);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/auth/session")]
    [InlineData("/api/v1/presentation")]
    [InlineData("/api/openapi/v1.json")]
    [InlineData("/api/v1/courses")]
    [InlineData("/api/v1/courses/departments")]
    [InlineData("/api/v1/courses/1")]
    public async Task ProtectedApi_Anonymous_Returns401WithoutRedirect(string path)
    {
        using var client = Client();
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("auth.required", problem.GetProperty("code").GetString());
    }

    [Theory]
    [InlineData("/swagger")]
    [InlineData("/swagger/index.html")]
    [InlineData("/swagger/swagger-ui.css")]
    public async Task SwaggerUi_Anonymous_DoesNotServeDocumentation(string path)
    {
        using var client = Client();
        var response = await client.GetAsync(path);
        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("student@tests.auca.local", "/swagger/index.html")]
    [InlineData("student@tests.auca.local", "/swagger/index.js")]
    [InlineData("lecturer@tests.auca.local", "/swagger/swagger-ui.css")]
    public async Task SwaggerUi_NonAdministrator_DoesNotServeDocumentation(string email, string path)
    {
        using var client = Client();
        await LoginAsync(client, email);
        var response = await client.GetAsync(path);
        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SwaggerUi_Administrator_ServesUiAndProtectedDocument()
    {
        using var client = Client();
        await LoginAsync(client, "admin@tests.auca.local");
        var entry = await client.GetAsync("/swagger");
        Assert.Equal(HttpStatusCode.MovedPermanently, entry.StatusCode);
        Assert.Equal("swagger/index.html", entry.Headers.Location?.OriginalString);
        var ui = await client.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, ui.StatusCode);
        Assert.Contains("index.js", await ui.Content.ReadAsStringAsync());
        var initialization = await client.GetAsync("/swagger/index.js");
        Assert.Equal(HttpStatusCode.OK, initialization.StatusCode);
        Assert.Contains("/api/openapi/v1.json", await initialization.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/swagger/swagger-ui.css")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/openapi/v1.json")).StatusCode);
    }

    [Theory]
    [InlineData("student@tests.auca.local")]
    [InlineData("lecturer@tests.auca.local")]
    public async Task Courses_NonAdministrator_Returns403(string email)
    {
        using var client = Client();
        await LoginAsync(client, email);
        var response = await client.GetAsync("/api/v1/courses/1");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Antiforgery_Https_IssuesSecureHttpOnlyCookieWithoutCaching()
    {
        using var client = Client();
        var response = await client.GetAsync("/api/v1/auth/csrf");
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task Login_MissingAntiforgery_DoesNotAuthenticate()
    {
        using var client = Client();
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = "admin@tests.auca.local", password = PortalFactory.TestPassword });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/session")).StatusCode);
    }

    [Fact]
    public async Task Login_AnotherBrowsersToken_DoesNotAuthenticate()
    {
        using var client = Client();
        using var other = Client();
        client.DefaultRequestHeaders.Add("RequestVerificationToken", await TokenAsync(other));
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = "admin@tests.auca.local", password = PortalFactory.TestPassword });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_ValidCredentials_PreservesAdministratorStaffRoles()
    {
        using var client = Client();
        await LoginAsync(client, "admin@tests.auca.local");
        var session = await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/session");
        var roles = session.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).ToList();
        Assert.Contains("Administrator", roles);
        Assert.Contains("Lecturer", roles);
        Assert.Contains("Invigilator", roles);
        Assert.DoesNotContain("Student", roles);
        Assert.False(session.TryGetProperty("password", out _));
    }

    [Fact]
    public async Task Logout_MissingToken_KeepsSessionUntilProtectedLogout()
    {
        using var client = Client();
        await LoginAsync(client, "admin@tests.auca.local");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/v1/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/auth/session")).StatusCode);
        client.DefaultRequestHeaders.Add("RequestVerificationToken", await TokenAsync(client));
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/v1/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/session")).StatusCode);
    }

    [Fact]
    public async Task CourseCreation_ValidRequest_NormalizesCodeAndRecordsAudit()
    {
        using var client = Client();
        await LoginAsync(client, "admin@tests.auca.local");
        client.DefaultRequestHeaders.Add("RequestVerificationToken", await TokenAsync(client));
        var response = await client.PostAsJsonAsync("/api/v1/courses", new { departmentId = 1, code = " new   200 ", title = "New API course", credits = 4 });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var course = await client.GetFromJsonAsync<JsonElement>(response.Headers.Location!);
        Assert.Equal("NEW 200", course.GetProperty("code").GetString());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await db.AuditEntries.AnyAsync(e => e.Action == "CourseCreated" && e.EntityId == course.GetProperty("id").GetInt32().ToString()));
    }

    [Fact]
    public async Task CourseCreation_InvalidFields_ReturnsFieldErrorsWithoutSaving()
    {
        using var client = Client();
        await LoginAsync(client, "admin@tests.auca.local");
        client.DefaultRequestHeaders.Add("RequestVerificationToken", await TokenAsync(client));
        var response = await client.PostAsJsonAsync("/api/v1/courses", new { departmentId = 0, code = "", title = "", credits = 31 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").EnumerateObject().Count() >= 4);
    }

    [Fact]
    public async Task CourseCreation_MissingToken_DoesNotSave()
    {
        using var client = Client();
        await LoginAsync(client, "admin@tests.auca.local");
        var response = await client.PostAsJsonAsync("/api/v1/courses", new { departmentId = 1, code = "NO CSRF", title = "Rejected course", credits = 3 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<AppDbContext>().Courses.AnyAsync(c => c.Code == "NO CSRF"));
    }

    [Fact]
    public async Task UnknownApiRoute_Returns404ProblemInsteadOfHtml()
    {
        using var client = Client();
        var response = await client.GetAsync("/api/v1/not-an-operation");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Branding_Anonymous_DoesNotExposePrivateSettings()
    {
        using var client = Client();
        var branding = await client.GetFromJsonAsync<JsonElement>("/api/v1/branding");
        Assert.Equal("AUCA", branding.GetProperty("shortName").GetString());
        Assert.False(branding.TryGetProperty("minimumPasswordLength", out _));
        Assert.False(branding.TryGetProperty("emailOnAppealDecided", out _));
        Assert.False(branding.TryGetProperty("announcement", out _));
    }

    [Fact]
    public async Task OpenApi_Administrator_DocumentsImplementedCoursesOperations()
    {
        using var client = Client();
        await LoginAsync(client, "admin@tests.auca.local");
        var document = await client.GetFromJsonAsync<JsonElement>("/api/openapi/v1.json");
        var courses = document.GetProperty("paths").GetProperty("/api/v1/courses");
        Assert.True(courses.TryGetProperty("get", out _));
        Assert.True(courses.TryGetProperty("post", out _));
    }

    [Fact]
    public async Task IntegrityReports_BurstLimit_DoesNotThrottleAnswersSubmissionsOrPageReads()
    {
        using var client = Client();
        await LoginAsync(client, "student@tests.auca.local");
        client.DefaultRequestHeaders.Add("RequestVerificationToken", await TokenAsync(client));
        for (var request = 0; request < 20; request++)
        {
            var response = await client.PostAsJsonAsync("/Student/Attempt/1?handler=RecordIntegrityEvent", new
            {
                examSessionId = 1, attemptId = 1, sessionToken = "forged", eventType = 1, details = "Probe",
            });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsJsonAsync(
            "/Student/Attempt/1?handler=RecordIntegrityEvent", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(
            "/Student/Attempt/1?handler=SaveAnswer", new { attemptId = 1, sessionToken = "forged" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(
            "/Student/Attempt/1?handler=Submit", new { attemptId = 1, sessionToken = "forged" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Student/Attempt/1")).StatusCode);
    }

    [Fact]
    public async Task CourseCreation_DuplicateCode_ReturnsBusinessErrorWithoutServerFailure()
    {
        using var client = Client();
        await LoginAsync(client, "admin@tests.auca.local");
        client.DefaultRequestHeaders.Add("RequestVerificationToken", await TokenAsync(client));
        var response = await client.PostAsJsonAsync("/api/v1/courses", new
        {
            departmentId = 1, code = "TEST 100", title = "Duplicate", credits = 3,
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("course.creation_refused", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Login_OversizedPassword_ReturnsValidationError()
    {
        using var client = Client();
        client.DefaultRequestHeaders.Add("RequestVerificationToken", await TokenAsync(client));
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "admin@tests.auca.local", password = new string('x', 100_000), rememberMe = false,
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty("Password", out _));
    }

    [Theory]
    [InlineData(int.MaxValue)]
    [InlineData(85_899_347)]
    public async Task Courses_DistantPage_ReturnsEmptyPageWithoutIntegerOverflow(int page)
    {
        using var client = Client();
        await LoginAsync(client, "admin@tests.auca.local");
        var response = await client.GetFromJsonAsync<JsonElement>($"/api/v1/courses?page={page}");
        Assert.Empty(response.GetProperty("items").EnumerateArray());
        Assert.Equal(page, response.GetProperty("page").GetInt32());
        Assert.True(response.GetProperty("totalCount").GetInt32() > 0);
    }

    [Fact]
    public void RuntimeUpgrade_ExistingSqlServerSchema_HasNoPendingModelChanges()
    {
        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=unused;Database=unused;Integrated Security=true").Options);
        Assert.False(db.Database.HasPendingModelChanges());
    }
}
