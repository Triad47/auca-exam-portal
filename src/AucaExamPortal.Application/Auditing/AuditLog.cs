using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Domain.Auditing;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Auditing;

public sealed record AuditEntryDto(
    DateTimeOffset OccurredAt, string? UserName, string Action, string EntityType, string EntityId, string? Details);

public sealed class AuditLog(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock)
{
    // Adds the entry to the current unit of work. It is saved together with the change it describes.
    public void Record(string action, string entityType, string entityId, string? details = null)
    {
        db.AuditEntries.Add(new AuditEntry(
            clock.GetUtcNow(), currentUser.UserId, currentUser.UserName, action, entityType, entityId, details));
    }

    public Task<PagedList<AuditEntryDto>> ListAsync(int page, CancellationToken cancellationToken) =>
        db.AuditEntries
            .AsNoTracking()
            .OrderByDescending(e => e.Id)
            .Select(e => new AuditEntryDto(e.OccurredAt, e.UserName, e.Action, e.EntityType, e.EntityId, e.Details))
            .ToPagedListAsync(page, cancellationToken);
}
