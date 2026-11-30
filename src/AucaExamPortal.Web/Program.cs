using System.Globalization;
using AucaExamPortal.Application;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Domain.Users;
using AucaExamPortal.Infrastructure;
using AucaExamPortal.Infrastructure.Seeding;
using AucaExamPortal.Web;
using AucaExamPortal.Web.Hubs;
using AucaExamPortal.Web.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Serilog;

// Number fields post values like 1.5 whatever language the server runs in. Without one fixed culture,
// a server set to French would read marks as 15 or reject them.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-GB");
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-GB");

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, logger) => logger.ReadFrom.Configuration(context.Configuration));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddTransient<IClaimsTransformation, AdministratorRoles>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<ExpiredAttemptWorker>();
builder.Services.AddPortalRateLimits();
builder.Services.AddSingleton<FailedSignInLimiter>();

// Role changes, password resets and deactivation reach signed-in sessions within a minute.
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(1));
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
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
    options.Conventions.AllowAnonymousToPage("/Account/AccessDenied");
    options.Conventions.AllowAnonymousToPage("/Error");
    options.Conventions.AllowAnonymousToFolder("/Verify");
});

builder.Services.AddSignalR();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    if (app.Environment.IsDevelopment())
    {
        await scope.ServiceProvider.GetRequiredService<DevelopmentSeeder>().SeedAsync(app.Lifetime.ApplicationStopping);
    }
    else
    {
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(app.Lifetime.ApplicationStopping);
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// Behind a reverse proxy (see docs/deployment.md) the real client address and scheme arrive in forwarded headers.
// Rate limits and HTTPS redirects need them. Only proxies listed in settings are believed, because anyone can send
// these headers; by default that is a proxy on the same machine.
var forwarded = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
};
foreach (var proxy in app.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [])
{
    forwarded.KnownProxies.Add(System.Net.IPAddress.Parse(proxy));
}
foreach (var network in app.Configuration.GetSection("ReverseProxy:KnownNetworks").Get<string[]>() ?? [])
{
    forwarded.KnownNetworks.Add(Microsoft.AspNetCore.HttpOverrides.IPNetwork.Parse(network));
}
app.UseForwardedHeaders(forwarded);

app.UseStatusCodePagesWithReExecute("/Error", "?statusCode={0}");
app.UseSecurityHeaders(app.Environment);
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseSerilogRequestLogging();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapRazorPages();
app.MapHub<ExamMonitoringHub>("/hubs/exam-monitoring").RequireAuthorization();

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
