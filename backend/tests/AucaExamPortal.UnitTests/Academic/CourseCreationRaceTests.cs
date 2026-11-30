using System.Data.Common;
using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Domain.Academic;
using AucaExamPortal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AucaExamPortal.UnitTests.Academic;

public sealed class CourseCreationRaceTests
{
    [Fact]
    public async Task CreateAsync_CodeInsertedAfterDuplicateCheck_ReturnsFailureWithoutAnotherCourseOrAudit()
    {
        using var database = new TestDatabase();
        var faculty = new Faculty("Faculty");
        database.Context.Faculties.Add(faculty);
        await database.Context.SaveChangesAsync();
        var department = new Department(faculty.Id, "Department");
        database.Context.Departments.Add(department);
        await database.Context.SaveChangesAsync();

        var interceptor = new InsertCompetingCourse(database.Context, department.Id);
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(database.Context.Database.GetDbConnection()).AddInterceptors(interceptor).Options);
        var user = new FakeCurrentUser("admin", "admin@tests.auca.local");
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));
        var service = new CourseService(context, user, new AuditLog(context, user, clock),
            new FakeUserDirectory(context), clock);

        var created = await service.CreateAsync(new CreateCourseRequest(department.Id, "RACE 100", "Second request", 3),
            CancellationToken.None);

        Assert.False(created.Succeeded);
        Assert.Contains("already exists", created.Error);
        Assert.Equal("First request", (await database.Context.Courses.SingleAsync()).Title);
        Assert.Empty(await database.Context.AuditEntries.ToListAsync());
    }

    // Insert at the point where a competing committed request can invalidate the earlier uniqueness check.
    private sealed class InsertCompetingCourse(AppDbContext context, int departmentId) : DbTransactionInterceptor
    {
        public override async ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(
            DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result,
            CancellationToken cancellationToken = default)
        {
            context.Courses.Add(new Course(departmentId, "RACE 100", "First request", 3));
            await context.SaveChangesAsync(cancellationToken);
            return result;
        }
    }
}
