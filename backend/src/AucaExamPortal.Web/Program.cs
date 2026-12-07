using System.Globalization;
using AucaExamPortal.Application;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Results;
using AucaExamPortal.Domain.Users;
using AucaExamPortal.Infrastructure;
using AucaExamPortal.Infrastructure.Seeding;
using AucaExamPortal.Infrastructure.Identity;
using AucaExamPortal.Web;
using AucaExamPortal.Web.Api;
using AucaExamPortal.Web.Hubs;
using AucaExamPortal.Web.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Serilog;

// Number fields post values like 1.5 whatever language the server runs in. Without one fixed culture,
// a server set to French would read marks as 15 or reject them.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-GB");
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-GB");

var builder = WebApplication.CreateBuilder(args);
// The largest real request is a 1 MB logo. Without a cap, anyone could send 30 MB bodies (the default) that are read
// into memory before any check, including to the sign in endpoint.
const long maxRequestBytes = 2 * 1024 * 1024;
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = maxRequestBytes;
});
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options => options.MultipartBodyLengthLimit = maxRequestBytes);

builder.Host.UseSerilog((context, logger) => logger.ReadFrom.Configuration(context.Configuration));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddTransient<IClaimsTransformation, AdministratorRoles>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<ExpiredAttemptWorker>();
builder.Services.AddHostedService<AuditSealWorker>();
builder.Services.AddPortalRateLimits(builder.Configuration);
builder.Services.AddSingleton<FailedSignInLimiter>();
builder.Services.AddScoped<PortalSignIn>();
// Outside Development every cookie is marked Secure, even if a proxy forgets to say the visitor used HTTPS, so a
// cookie is never sent over plain HTTP. Neutral names give scanners nothing to fingerprint the framework by.
var cookiePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
    options.Cookie.Name = "auca.csrf";
    options.Cookie.SecurePolicy = cookiePolicy;
});
builder.Services.Configure<Microsoft.AspNetCore.Mvc.CookieTempDataProviderOptions>(options =>
{
    options.Cookie.Name = "auca.notice";
    options.Cookie.SecurePolicy = cookiePolicy;
});
builder.Services.Configure<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions>(IdentityConstants.TwoFactorUserIdScheme, options =>
{
    options.Cookie.Name = "auca.signin-step";
    options.Cookie.SecurePolicy = cookiePolicy;
});
builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
});
builder.Services.AddScoped<ApiAntiforgeryFilter>();
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    context.ProblemDetails.Extensions.TryAdd("traceId", context.HttpContext.TraceIdentifier);
    context.ProblemDetails.Extensions.TryAdd("code", context.ProblemDetails.Status switch
    {
        400 => "request.invalid", 401 => "auth.required", 403 => "access.denied", 404 => "resource.unavailable", 429 => "rate.limited",
        _ => "server.error",
    });
});
var protection = builder.Services.AddDataProtection();
if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
{
    protection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
}
if (builder.Configuration["DataProtection:ApplicationName"] is { Length: > 0 } applicationName)
{
    protection.SetApplicationName(applicationName);
}

// Role changes, password resets and deactivation reach signed-in sessions within a minute.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromMinutes(1);
    // The refreshed sign in must remember that it used two step sign in, or staff would be asked to set it up again.
    options.OnRefreshingPrincipal = context =>
    {
        if (context.CurrentPrincipal?.HasClaim("amr", "mfa") == true && context.NewPrincipal?.Identity is System.Security.Claims.ClaimsIdentity identity
            && !identity.HasClaim("amr", "mfa"))
        {
            identity.AddClaim(new System.Security.Claims.Claim("amr", "mfa"));
        }
        return Task.CompletedTask;
    };
});
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "auca.session";
    options.Cookie.SecurePolicy = cookiePolicy;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }
        return Task.CompletedTask;
    };
});

builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(Roles.Administrator, policy => policy.RequireRole(Roles.Administrator))
    .AddPolicy(Roles.ExamOfficer, policy => policy.RequireRole(Roles.ExamOfficer))
    .AddPolicy(Roles.Lecturer, policy => policy.RequireRole(Roles.Lecturer))
    .AddPolicy(Roles.Moderator, policy => policy.RequireRole(Roles.Moderator))
    .AddPolicy(Roles.Invigilator, policy => policy.RequireRole(Roles.Invigilator))
    .AddPolicy(Roles.Student, policy => policy.RequireRole(Roles.Student));

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Admin", Roles.Administrator);
    options.Conventions.AuthorizeFolder("/ExamOfficer", Roles.ExamOfficer);
    options.Conventions.AuthorizeFolder("/Lecturer", Roles.Lecturer);
    options.Conventions.AuthorizeFolder("/Moderator", Roles.Moderator);
    options.Conventions.AuthorizeFolder("/Invigilator", Roles.Invigilator);
    options.Conventions.AuthorizeFolder("/Student", Roles.Student);
    options.Conventions.AllowAnonymousToPage("/Account/Login");
    options.Conventions.AllowAnonymousToPage("/Account/LoginWithCode");
    options.Conventions.AllowAnonymousToPage("/Account/AccessDenied");
    options.Conventions.AllowAnonymousToPage("/Error");
    options.Conventions.AllowAnonymousToFolder("/Verify");
});

builder.Services.AddScoped<CurrentSignInHubFilter>();
builder.Services.AddSignalR(options => Microsoft.AspNetCore.SignalR.HubOptionsExtensions.AddFilter<CurrentSignInHubFilter>(options));

var app = builder.Build();

if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    if (app.Environment.IsDevelopment())
    {
        await scope.ServiceProvider.GetRequiredService<DevelopmentSeeder>().SeedAsync(app.Lifetime.ApplicationStopping);
    }
    else
    {
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(app.Lifetime.ApplicationStopping);
    }

    try
    {
        if (!await scope.ServiceProvider.GetRequiredService<ResultService>().InitializeCheckpointAsync(app.Lifetime.ApplicationStopping))
        {
            app.Logger.LogError("The results record does not match its external checkpoint");
        }
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
        app.Logger.LogError(exception, "The external result checkpoint could not be initialized");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

// Behind a reverse proxy (see docs/deployment.md) the real client address and scheme arrive in forwarded headers.
// Rate limits and HTTPS redirects need them. Only proxies listed in settings are believed, because anyone can send
// these headers; by default that is a proxy on the same machine, such as the Next.js frontend.
var forwarded = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
};
// The frontend sends requests with the backend's own host name, so redirects and transcript verification links
// need the public one from X-Forwarded-Host. Only names listed here are accepted, so a visitor cannot put their own
// site into a printed transcript.
var publicHosts = app.Configuration.GetSection("ReverseProxy:AllowedHosts").Get<string[]>() ?? [];
if (publicHosts.Length > 0)
{
    forwarded.ForwardedHeaders |= ForwardedHeaders.XForwardedHost;
    forwarded.AllowedHosts = publicHosts;
}
foreach (var proxy in app.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [])
{
    forwarded.KnownProxies.Add(System.Net.IPAddress.Parse(proxy));
}
foreach (var network in app.Configuration.GetSection("ReverseProxy:KnownNetworks").Get<string[]>() ?? [])
{
    forwarded.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
}
app.UseForwardedHeaders(forwarded);
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseWhen(context => context.Request.Path.StartsWithSegments("/api"), api =>
{
    api.UseExceptionHandler();
    api.UseStatusCodePages();
    api.Use(async (context, next) =>
    {
        DefaultToNoStore(context.Response);
        await next();
    });
});
app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api"), pages =>
    pages.UseStatusCodePagesWithReExecute("/Error", "?statusCode={0}"));
app.UseSecurityHeaders(app.Environment);
// The Next.js frontend on this machine calls the backend over plain HTTP; HTTPS is handled where visitors connect.
// Redirecting those calls to HTTPS would send every page, style and API call away from the frontend. Requests that
// still look local after forwarded headers are applied, and that came through the frontend, are left as they are.
app.UseWhen(context => !(context.Connection.RemoteIpAddress is { } from && System.Net.IPAddress.IsLoopback(from)
        // Once the forwarded host is applied, ASP.NET Core moves the frontend's header to X-Original-Host.
        && (context.Request.Headers.ContainsKey("X-Forwarded-Host") || context.Request.Headers.ContainsKey("X-Original-Host"))),
    secure => secure.UseHttpsRedirection());
app.UseStaticFiles();
app.UseSerilogRequestLogging();
app.UseRouting();
app.UseAuthentication();
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        DefaultToNoStore(context.Response);
    }

    await next();
});
app.UseAuthorization();
app.UseAccountGate();
app.UseRateLimiter();
app.MapRazorPages();
app.MapControllers();
app.MapOpenApi("/api/openapi/{documentName}.json").RequireAuthorization(Roles.Administrator);
app.MapSwaggerUI("swagger", options => options.SwaggerEndpoint("/api/openapi/v1.json", "AUCA Exam Portal API v1"))
    .RequireAuthorization(Roles.Administrator);
app.MapPortalIdentity<ApplicationUser>();
app.Map("/api/{**path}", () => Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "This API operation does not exist."))
    .AllowAnonymous();
app.MapHub<ExamMonitoringHub>("/hubs/exam-monitoring", options => options.CloseOnAuthenticationExpiration = true)
    .RequireAuthorization();

app.MapGet("/favicon.ico", () => Results.Redirect("/images/auca-logo-64.png", permanent: true)).AllowAnonymous();

// The logo an administrator uploaded in Settings, or the AUCA seal shipped with the portal. Public, because the
// sign-in page shows it. The page adds ?v= with the upload time, so a new logo replaces the cached one at once.
app.MapGet("/branding/logo", async (HttpContext context, AucaExamPortal.Application.Settings.PortalSettingsService settings, CancellationToken cancellationToken) =>
{
    var logo = await settings.GetLogoAsync(cancellationToken);
    context.Response.Headers.CacheControl = "public, max-age=86400";
    return logo is null
        ? Results.Redirect("/images/auca-logo-256.png")
        : Results.File(logo.Bytes, logo.ContentType);
}).AllowAnonymous();

app.Run();

static void DefaultToNoStore(HttpResponse response)
{
    // Antiforgery sets its own cache headers when generating a token.
    response.OnStarting(() =>
    {
        response.Headers.TryAdd("Cache-Control", "no-store");
        return Task.CompletedTask;
    });
}

public partial class Program;
