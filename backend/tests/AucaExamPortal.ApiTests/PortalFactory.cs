using AucaExamPortal.Application.Results;
using AucaExamPortal.Domain.Academic;
using AucaExamPortal.Domain.Users;
using AucaExamPortal.Infrastructure.Identity;
using AucaExamPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace AucaExamPortal.ApiTests;

public sealed class PortalFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestPassword = "PortalTest@123";
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly string _storage = Path.Combine(Path.GetTempPath(), "auca-api-tests", Guid.NewGuid().ToString());

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("DataProtection:KeysPath", _storage);
        builder.UseSetting("Results:CheckpointPath", Path.Combine(_storage, "results.checkpoint"));
        // Most tests sign in as an administrator with a password only; TwoFactorTests turns this back on.
        builder.UseSetting("SignIn:RequireTwoFactorForStaff", "false");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
            services.RemoveAll<IHostedService>();
        });
    }

    async Task IAsyncLifetime.InitializeAsync()
    {
        await _connection.OpenAsync();
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        Assert.True(await scope.ServiceProvider.GetRequiredService<ResultService>().InitializeCheckpointAsync(CancellationToken.None));
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles.All)
        {
            Assert.True((await roles.CreateAsync(new IdentityRole(role))).Succeeded);
        }

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await AddUserAsync(users, "admin@tests.auca.local", Roles.Administrator);
        await AddUserAsync(users, "student@tests.auca.local", Roles.Student);
        await AddUserAsync(users, "lecturer@tests.auca.local", Roles.Lecturer);
        var faculty = new Faculty("Test faculty");
        db.Faculties.Add(faculty);
        await db.SaveChangesAsync();
        var department = new Department(faculty.Id, "Test department");
        db.Departments.Add(department);
        await db.SaveChangesAsync();
        db.Courses.Add(new Course(department.Id, "TEST 100", "Existing test course", 3));
        await db.SaveChangesAsync();
    }

    private static async Task AddUserAsync(UserManager<ApplicationUser> users, string email, string role)
    {
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "Ada Lovelace" };
        Assert.True((await users.CreateAsync(user, TestPassword)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _connection.DisposeAsync();
    }
}
