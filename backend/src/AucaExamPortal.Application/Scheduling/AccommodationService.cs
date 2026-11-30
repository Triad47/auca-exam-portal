using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Scheduling;

public sealed record AccommodationDto(string StudentId, string StudentName, string? StudentNumber, int ExtraTimePercent, string Note);

public sealed class AccommodationService(IAppDbContext db, IUserDirectory userDirectory, AuditLog auditLog)
{
    public async Task<IReadOnlyList<AccommodationDto>> ListAsync(CancellationToken cancellationToken)
    {
        var accommodations = await db.Accommodations.AsNoTracking().ToListAsync(cancellationToken);
        var students = await userDirectory.GetByIdsAsync(accommodations.Select(a => a.StudentId).ToList(), cancellationToken);
        return accommodations
            .Select(a => new AccommodationDto(
                a.StudentId, students[a.StudentId].FullName, students[a.StudentId].StudentNumber, a.ExtraTimePercent, a.Note))
            .OrderBy(a => a.StudentNumber)
            .ToList();
    }

    public async Task<Result> SetAsync(string studentNumber, int extraTimePercent, string note, CancellationToken cancellationToken)
    {
        var student = (await userDirectory.FindStudentsByNumberAsync([studentNumber.Trim()], cancellationToken)).SingleOrDefault();
        if (student is null)
        {
            return Result.Failure($"No student has the number {studentNumber.Trim()}. Check the number and try again.");
        }

        var existing = await db.Accommodations.SingleOrDefaultAsync(a => a.StudentId == student.Id, cancellationToken);
        if (existing is null)
        {
            db.Accommodations.Add(new Accommodation(student.Id, extraTimePercent, note));
        }
        else
        {
            existing.Update(extraTimePercent, note);
        }

        auditLog.Record("AccommodationSet", nameof(Accommodation), student.Id, $"{extraTimePercent}% extra time for {student.StudentNumber}");
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task RemoveAsync(string studentId, CancellationToken cancellationToken)
    {
        var existing = await db.Accommodations.SingleOrDefaultAsync(a => a.StudentId == studentId, cancellationToken);
        if (existing is null)
        {
            return;
        }

        db.Accommodations.Remove(existing);
        auditLog.Record("AccommodationRemoved", nameof(Accommodation), studentId);
        await db.SaveChangesAsync(cancellationToken);
    }
}
