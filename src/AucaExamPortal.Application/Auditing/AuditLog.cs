using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Domain.Auditing;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Auditing;

public sealed record AuditEntryDto(
    DateTimeOffset OccurredAt, string? UserName, string Action, string EntityType, string EntityId, string? Details);

public sealed class AuditLog(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock)
{
    // Adds the entry to the current unit of work. It is saved together with the change it describes.
    public AuditEntry Record(string action, string entityType, string entityId, string? details = null)
    {
        var entry = new AuditEntry(clock.GetUtcNow(), currentUser.UserId, currentUser.UserName, action, entityType, entityId, details);
        db.AuditEntries.Add(entry);
        return entry;
    }

    public void DiscardPending(AuditEntry entry)
    {
        if (db.AuditEntries.Entry(entry).State != EntityState.Added)
        {
            throw new InvalidOperationException("Saved audit entries cannot be removed.");
        }

        db.AuditEntries.Remove(entry);
    }

    public Task<PagedList<AuditEntryDto>> ListAsync(int page, CancellationToken cancellationToken) =>
        db.AuditEntries
            .AsNoTracking()
            .OrderByDescending(e => e.Id)
            .Select(e => new AuditEntryDto(e.OccurredAt, e.UserName, e.Action, e.EntityType, e.EntityId, e.Details))
            .ToPagedListAsync(page, cancellationToken);
}
