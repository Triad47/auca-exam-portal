using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Domain.Academic;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Academic;

public sealed record FacultyDto(int Id, string Name, IReadOnlyList<DepartmentDto> Departments);

public sealed record DepartmentDto(int Id, string Name, int CourseCount);

public sealed class AcademicStructureService(IAppDbContext db, AuditLog auditLog)
{
    public async Task<IReadOnlyList<FacultyDto>> ListAsync(CancellationToken cancellationToken) =>
        await db.Faculties
            .AsNoTracking()
            .OrderBy(f => f.Name)
            .Select(f => new FacultyDto(
                f.Id,
                f.Name,
                f.Departments
                    .OrderBy(d => d.Name)
                    .Select(d => new DepartmentDto(d.Id, d.Name, d.Courses.Count))
                    .ToList()))
            .ToListAsync(cancellationToken);

    public async Task<Result> CreateFacultyAsync(string name, CancellationToken cancellationToken)
    {
        name = name.Trim();
        if (await db.Faculties.AnyAsync(f => f.Name == name, cancellationToken))
        {
            return Result.Failure($"A faculty called {name} already exists.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var faculty = new Faculty(name);
        db.Faculties.Add(faculty);
        await db.SaveChangesAsync(cancellationToken);
        auditLog.Record("FacultyCreated", nameof(Faculty), faculty.Id.ToString(), name);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> CreateDepartmentAsync(int facultyId, string name, CancellationToken cancellationToken)
    {
        name = name.Trim();
        if (!await db.Faculties.AnyAsync(f => f.Id == facultyId, cancellationToken))
        {
            return Result.Failure("The selected faculty no longer exists. Reload the page and choose another.");
        }

        if (await db.Departments.AnyAsync(d => d.FacultyId == facultyId && d.Name == name, cancellationToken))
        {
            return Result.Failure($"This faculty already has a department called {name}.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var department = new Department(facultyId, name);
        db.Departments.Add(department);
        await db.SaveChangesAsync(cancellationToken);
        auditLog.Record("DepartmentCreated", nameof(Department), department.Id.ToString(), name);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}
