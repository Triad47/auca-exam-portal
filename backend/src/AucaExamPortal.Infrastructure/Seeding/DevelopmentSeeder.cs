using AucaExamPortal.Domain.Academic;
using AucaExamPortal.Domain.Results;
using AucaExamPortal.Domain.Scheduling;
using AucaExamPortal.Domain.Users;
using AucaExamPortal.Infrastructure.Identity;
using AucaExamPortal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AucaExamPortal.Infrastructure.Seeding;

// Fills an empty development database with roles, one account per role and a small academic structure.
// It is never run outside Development, so these passwords cannot reach a real deployment.
public sealed class DevelopmentSeeder(
    AppDbContext db,
    DatabaseInitializer initializer,
    DemoActivitySeeder demoActivity,
    UserManager<ApplicationUser> userManager,
    TimeProvider clock,
    ILogger<DevelopmentSeeder> logger)
{
    private static readonly (string Role, string Email, string Password, string FullName, string? StudentNumber)[] Accounts =
    [
        (Roles.Administrator, "admin@auca.ac.rw", "Admin@123", "System Administrator", null),
        (Roles.ExamOfficer, "officer@auca.ac.rw", "Officer@123", "Grace Uwase", null),
        (Roles.Lecturer, "lecturer@auca.ac.rw", "Lecturer@123", "Jean Habimana", null),
        (Roles.Moderator, "moderator@auca.ac.rw", "Moderator@123", "Esther Mukamana", null),
        (Roles.Invigilator, "invigilator@auca.ac.rw", "Invig@123", "Patrick Niyonzima", null),
        (Roles.Student, "student@auca.ac.rw", "Student@123", "Aline Iradukunda", "25123"),
    ];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        await initializer.InitializeAsync(cancellationToken);
        await SeedAccountsAsync();
        await SeedAcademicStructureAsync(cancellationToken);
        await SeedExamsAndResultsAsync(cancellationToken);
        await demoActivity.SeedAsync(cancellationToken);
    }

    private async Task SeedAccountsAsync()
    {
        foreach (var account in Accounts)
        {
            if (await userManager.FindByEmailAsync(account.Email) is not null)
            {
                continue;
            }

            var user = new ApplicationUser
            {
                UserName = account.Email,
                Email = account.Email,
                EmailConfirmed = true,
                FullName = account.FullName,
                StudentNumber = account.StudentNumber,
            };

            var created = await userManager.CreateAsync(user, account.Password);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not seed {account.Email}: {string.Join(" ", created.Errors.Select(e => e.Description))}");
            }

            await userManager.AddToRoleAsync(user, account.Role);
            logger.LogInformation("Seeded {Role} account {Email}", account.Role, account.Email);
        }
    }

    private async Task SeedAcademicStructureAsync(CancellationToken cancellationToken)
    {
        if (await db.Faculties.AnyAsync(cancellationToken))
        {
            return;
        }

        var faculty = new Faculty("Faculty of Information Technology");
        db.Faculties.Add(faculty);
        await db.SaveChangesAsync(cancellationToken);

        var softwareEngineering = new Department(faculty.Id, "Software Engineering");
        var informationManagement = new Department(faculty.Id, "Information Management");
        db.Departments.AddRange(softwareEngineering, informationManagement);
        await db.SaveChangesAsync(cancellationToken);

        var courses = new[]
        {
            new Course(softwareEngineering.Id, "SENG 2111", "Object Oriented Programming", 4),
            new Course(softwareEngineering.Id, "SENG 3215", "Web Application Development", 4),
            new Course(informationManagement.Id, "INSY 2312", "Database Systems", 3),
        };
        db.Courses.AddRange(courses);

        var lecturer = await userManager.FindByEmailAsync("lecturer@auca.ac.rw");
        var student = await userManager.FindByEmailAsync("student@auca.ac.rw");
        foreach (var course in courses.Take(2))
        {
            course.AssignLecturer(lecturer!.Id);
            course.Enroll(student!.Id, clock.GetUtcNow());
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded demo academic structure with {CourseCount} courses", courses.Length);
    }

    // One graded and published exam, one graded but unpublished exam, and one upcoming exam,
    // so every scheduling and results page has something to show.
    private async Task SeedExamsAndResultsAsync(CancellationToken cancellationToken)
    {
        if (await db.Rooms.AnyAsync(cancellationToken))
        {
            return;
        }

        var mainHall = new Room("Main Hall", 120);
        var lab = new Room("Computer Lab 3", 40);
        db.Rooms.AddRange(mainHall, lab);
        await db.SaveChangesAsync(cancellationToken);

        var programming = await db.Courses.SingleAsync(c => c.Code == "SENG 2111", cancellationToken);
        var web = await db.Courses.SingleAsync(c => c.Code == "SENG 3215", cancellationToken);
        var lecturer = await userManager.FindByEmailAsync("lecturer@auca.ac.rw");
        var officer = await userManager.FindByEmailAsync("officer@auca.ac.rw");
        var invigilator = await userManager.FindByEmailAsync("invigilator@auca.ac.rw");
        var student = await userManager.FindByEmailAsync("student@auca.ac.rw");
        var now = clock.GetUtcNow();
        var today = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);

        var midterm = new ExamSession(programming.Id, "Midterm exam", today.AddDays(-14).AddHours(7), 120, mainHall.Id);
        var quiz = new ExamSession(web.Id, "Practical quiz", today.AddDays(-3).AddHours(7), 60, lab.Id);
        var final = new ExamSession(programming.Id, "Final exam", today.AddDays(10).AddHours(7), 180, mainHall.Id);
        db.ExamSessions.AddRange(midterm, quiz, final);
        await db.SaveChangesAsync(cancellationToken);
        final.AssignInvigilator(invigilator!.Id);

        var checkpoint = await db.ResultChainCheckpoints.SingleAsync(cancellationToken);
        var midtermResult = new ResultEntry(
            checkpoint.LastHash, midterm.Id, student!.Id, 68, 100, now.AddDays(-10), lecturer!.Id, "Graded");
        checkpoint.Append(midtermResult);
        db.ResultEntries.Add(midtermResult);
        await db.SaveChangesAsync(cancellationToken);
        var quizResult = new ResultEntry(checkpoint.LastHash, quiz.Id, student.Id, 17, 20, now.AddDays(-1), lecturer.Id, "Graded");
        checkpoint.Append(quizResult);
        db.ResultEntries.Add(quizResult);
        db.ResultPublications.Add(new ResultPublication(midterm.Id, officer!.Id, now.AddDays(-9)));
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded demo rooms, exam sessions and results");
    }
}
