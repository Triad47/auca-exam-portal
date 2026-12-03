using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Academic;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Academic;

public sealed record CourseListItemDto(int Id, string Code, string Title, int Credits, string DepartmentName);

public sealed record DepartmentOptionDto(int Id, string Name, string FacultyName);

public sealed record CreateCourseRequest(int DepartmentId, string Code, string Title, int Credits);

public sealed record CourseDetailsDto(
    int Id,
    string Code,
    string Title,
    int Credits,
    string DepartmentName,
    IReadOnlyList<UserSummaryDto> Lecturers,
    IReadOnlyList<UserSummaryDto> Students);

public sealed record EnrollmentOutcome(int Added, int AlreadyEnrolled, IReadOnlyList<string> UnknownStudentNumbers);

public sealed class CourseService(
    IAppDbContext db, ICurrentUser currentUser, AuditLog auditLog, IUserDirectory userDirectory, TimeProvider clock)
{
    public async Task<bool> CanTeachAsync(int courseId, CancellationToken cancellationToken) =>
        currentUser.IsInRole(Roles.Lecturer) && await db.Courses.AsNoTracking()
            .AnyAsync(c => c.Id == courseId && (currentUser.IsInRole(Roles.Administrator) || c.Lecturers.Any(l => l.LecturerId == currentUser.UserId)), cancellationToken);

    public Task<PagedList<CourseListItemDto>> ListAllAsync(int page, CancellationToken cancellationToken, string? search = null)
    {
        var courses = db.Courses.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            courses = courses.Where(c => c.Code.ToUpper().Contains(term) || c.Title.ToUpper().Contains(term) || c.Department!.Name.ToUpper().Contains(term));
        }

        return ToListItems(courses).ToPagedListAsync(page, cancellationToken);
    }

    public async Task<IReadOnlyList<CourseListItemDto>> ListAllForSelectionAsync(CancellationToken cancellationToken) =>
        await ToListItems(db.Courses).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CourseListItemDto>> ListTaughtByCurrentUserAsync(CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.Lecturer)) { return []; }
        var userId = currentUser.UserId;
        var everyCourse = currentUser.IsInRole(Roles.Administrator);
        return await ToListItems(db.Courses.Where(c => everyCourse || c.Lecturers.Any(l => l.LecturerId == userId)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CourseListItemDto>> ListEnrolledForCurrentUserAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        return await ToListItems(db.Courses.Where(c => c.Enrollments.Any(e => e.StudentId == userId)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DepartmentOptionDto>> ListDepartmentsAsync(CancellationToken cancellationToken) =>
        await db.Departments
            .AsNoTracking()
            .OrderBy(d => d.Faculty!.Name)
            .ThenBy(d => d.Name)
            .Select(d => new DepartmentOptionDto(d.Id, d.Name, d.Faculty!.Name))
            .ToListAsync(cancellationToken);

    public async Task<Result<int>> CreateAsync(CreateCourseRequest request, CancellationToken cancellationToken)
    {
        if (!await db.Departments.AnyAsync(d => d.Id == request.DepartmentId, cancellationToken))
        {
            return Result<int>.Failure("The selected department no longer exists. Reload the page and choose another.");
        }

        var code = Course.NormalizeCode(request.Code);
        if (await db.Courses.AnyAsync(c => c.Code == code, cancellationToken))
        {
            return Result<int>.Failure($"A course with the code {code} already exists. Use a different code.");
        }

        var course = new Course(request.DepartmentId, code, request.Title, request.Credits);

        // The audit entry needs the new course ID, so both saves share one transaction.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Courses.Add(course);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another request can insert this code after the check above. Keep the unique constraint authoritative.
            await transaction.RollbackAsync(cancellationToken);
            if (!await db.Courses.AsNoTracking().AnyAsync(c => c.Code == code, cancellationToken)) { throw; }
            db.Courses.Entry(course).State = EntityState.Detached;
            return Result<int>.Failure($"A course with the code {code} already exists. Use a different code.");
        }
        auditLog.Record("CourseCreated", nameof(Course), course.Id.ToString(), $"{course.Code} {course.Title}");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result<int>.Success(course.Id);
    }

    public async Task<CourseDetailsDto?> GetDetailsAsync(int courseId, CancellationToken cancellationToken)
    {
        var course = await db.Courses
            .AsNoTracking()
            .Where(c => c.Id == courseId)
            .Select(c => new
            {
                c.Id,
                c.Code,
                c.Title,
                c.Credits,
                DepartmentName = c.Department!.Name,
                LecturerIds = c.Lecturers.Select(l => l.LecturerId).ToList(),
                StudentIds = c.Enrollments.Select(e => e.StudentId).ToList(),
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (course is null)
        {
            return null;
        }

        var users = await userDirectory.GetByIdsAsync([.. course.LecturerIds, .. course.StudentIds], cancellationToken);
        return new CourseDetailsDto(
            course.Id,
            course.Code,
            course.Title,
            course.Credits,
            course.DepartmentName,
            course.LecturerIds.Select(id => users[id]).OrderBy(u => u.FullName).ToList(),
            course.StudentIds.Select(id => users[id]).OrderBy(u => u.StudentNumber).ToList());
    }

    public async Task<Result> AssignLecturerAsync(int courseId, string lecturerId, CancellationToken cancellationToken)
    {
        if (!await userDirectory.IsInRoleAsync(lecturerId, Roles.Lecturer, cancellationToken))
        {
            return Result.Failure("Choose an account that has the Lecturer role.");
        }

        var course = await db.Courses.Include(c => c.Lecturers).SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null)
        {
            return Result.Failure("This course no longer exists.");
        }

        course.AssignLecturer(lecturerId);
        auditLog.Record("LecturerAssigned", nameof(Course), course.Id.ToString(), $"Lecturer {lecturerId}");
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<EnrollmentOutcome>> EnrollStudentsAsync(
        int courseId, IReadOnlyCollection<string> studentNumbers, CancellationToken cancellationToken)
    {
        var numbers = studentNumbers
            .Select(n => n.Trim())
            .Where(n => n.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (numbers.Count == 0)
        {
            return Result<EnrollmentOutcome>.Failure("Enter at least one student number.");
        }

        var course = await db.Courses.Include(c => c.Enrollments).SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null)
        {
            return Result<EnrollmentOutcome>.Failure("This course no longer exists.");
        }

        var students = await userDirectory.FindStudentsByNumberAsync(numbers, cancellationToken);
        var found = students.Select(s => s.StudentNumber!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var unknown = numbers.Where(n => !found.Contains(n)).ToList();

        var alreadyEnrolled = students.Count(s => course.Enrollments.Any(e => e.StudentId == s.Id));
        foreach (var student in students)
        {
            course.Enroll(student.Id, clock.GetUtcNow());
        }

        var added = students.Count - alreadyEnrolled;
        if (added > 0)
        {
            auditLog.Record("StudentsEnrolled", nameof(Course), course.Id.ToString(), $"{added} students added");
            await db.SaveChangesAsync(cancellationToken);
        }

        return Result<EnrollmentOutcome>.Success(new EnrollmentOutcome(added, alreadyEnrolled, unknown));
    }

    private static IQueryable<CourseListItemDto> ToListItems(IQueryable<Course> courses) =>
        courses
            .AsNoTracking()
            .OrderBy(c => c.Code)
            .Select(c => new CourseListItemDto(c.Id, c.Code, c.Title, c.Credits, c.Department!.Name));
}
