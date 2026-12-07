using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Results;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Infrastructure.Documents;
using AucaExamPortal.Infrastructure.Email;
using AucaExamPortal.Infrastructure.Identity;
using AucaExamPortal.Infrastructure.Persistence;
using AucaExamPortal.Infrastructure.Seeding;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AucaExamPortal.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is missing. See the Configuration section of the README.");

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddSingleton<IResultCheckpointStore>(provider =>
        {
            var root = provider.GetRequiredService<IHostEnvironment>().ContentRootPath;
            var path = configuration["Results:CheckpointPath"] ?? Path.Combine("App_Data", "results.checkpoint");
            return new FileResultCheckpointStore(Path.GetFullPath(path, root));
        });

        services
            .AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                // The sign in page already stops a network after 5 wrong passwords for one account. This lockout only
                // catches guessing spread over many networks, so it is set high enough that a stranger cannot use it
                // to keep a student out of an exam with a few wrong passwords.
                options.Lockout.MaxFailedAccessAttempts = 20;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders()
            .AddPasswordValidator<SettingsPasswordValidator>();

        services.AddScoped<IUserDirectory, UserDirectory>();
        services.AddSingleton<ITranscriptPdfRenderer, TranscriptPdfRenderer>();
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.AddHostedService<EmailOutboxWorker>();
        services.AddScoped<DatabaseInitializer>();
        services.AddScoped<DevelopmentSeeder>();
        services.AddScoped<DemoActivitySeeder>();
        return services;
    }
}
