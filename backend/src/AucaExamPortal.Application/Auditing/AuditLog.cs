using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Domain.Auditing;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Auditing;

public sealed record AuditEntryDto(
    DateTimeOffset OccurredAt, string? UserName, string Action, string EntityType, string EntityId, string? Details, string? IpAddress);

public sealed record AuditChainStatusDto(int SealedCount, long? FirstBrokenEntryId, int UnsealedTooLong, DateTimeOffset CheckedAt)
{
    public bool IsIntact => FirstBrokenEntryId is null && UnsealedTooLong == 0;
}

public sealed class AuditLog(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock)
{
    // New entries are sealed into the chain a few seconds after they are saved, by one background job. Sealing
    // later, instead of while saving, keeps audited saves free of a shared lock and never links an entry to one
    // whose transaction is later rolled back.
    public static readonly TimeSpan SealDelay = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan UnsealedLimit = TimeSpan.FromMinutes(5);
    private const int SealBatchSize = 500;

    // Adds the entry to the current unit of work. It is saved together with the change it describes.
    public AuditEntry Record(string action, string entityType, string entityId, string? details = null)
    {
        var entry = new AuditEntry(clock.GetUtcNow(), currentUser.UserId, currentUser.UserName, action, entityType, entityId, details,
            currentUser.IpAddress, currentUser.RequestId);
        db.AuditEntries.Add(entry);
        return entry;
    }

    // Sign ins happen before anyone is signed in, so the account is named here and the entry is saved at once.
    public async Task RecordAccountEventAsync(
        string action, string? userId, string userName, string? details, CancellationToken cancellationToken)
    {
        db.AuditEntries.Add(new AuditEntry(clock.GetUtcNow(), userId, Truncate(userName, 256), action, "Account", userId ?? "unknown",
            Truncate(details, 2000), currentUser.IpAddress, currentUser.RequestId));
        await db.SaveChangesAsync(cancellationToken);
    }

    // Who opened a student's personal record, answers or conduct report. Saved at once, because nothing else changes.
    public async Task RecordViewAsync(string action, string entityType, string entityId, string? details, CancellationToken cancellationToken)
    {
        Record(action, entityType, entityId, details);
        await db.SaveChangesAsync(cancellationToken);
    }

    public void DiscardPending(AuditEntry entry)
    {
        if (db.AuditEntries.Entry(entry).State != EntityState.Added)
        {
            throw new InvalidOperationException("Saved audit entries cannot be removed.");
        }

        db.AuditEntries.Remove(entry);
    }

    public Task<PagedList<AuditEntryDto>> ListAsync(int page, CancellationToken cancellationToken, string? search = null)
    {
        var entries = db.AuditEntries.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            entries = entries.Where(e => e.Action.ToLower().Contains(term) || (e.UserName != null && e.UserName.ToLower().Contains(term))
                || (e.Details != null && e.Details.ToLower().Contains(term)) || e.EntityType.ToLower().Contains(term)
                || (e.IpAddress != null && e.IpAddress.Contains(term)));
        }

        return entries
            .OrderByDescending(e => e.Id)
            .Select(e => new AuditEntryDto(e.OccurredAt, e.UserName, e.Action, e.EntityType, e.EntityId, e.Details, e.IpAddress))
            .ToPagedListAsync(page, cancellationToken);
    }

    // Only the background sealing job calls this, so entries are appended one at a time.
    public async Task<int> SealPendingAsync(CancellationToken cancellationToken)
    {
        var sealedCount = 0;
        while (true)
        {
            var cutoff = clock.GetUtcNow() - SealDelay;
            var pending = await db.AuditEntries
                .Where(e => e.Hash == null && e.OccurredAt <= cutoff)
                .OrderBy(e => e.Id)
                .Take(SealBatchSize)
                .ToListAsync(cancellationToken);
            if (pending.Count == 0) { return sealedCount; }

            var tail = await db.AuditEntries
                .Where(e => e.ChainPosition != null)
                .OrderByDescending(e => e.ChainPosition)
                .Select(e => new { e.ChainPosition, e.Hash })
                .FirstOrDefaultAsync(cancellationToken);
            var position = tail?.ChainPosition ?? 0;
            var previous = tail?.Hash ?? AuditChain.GenesisHash;
            foreach (var entry in pending)
            {
                entry.Seal(++position, previous);
                previous = entry.Hash!;
            }

            await db.SaveChangesAsync(cancellationToken);
            sealedCount += pending.Count;
        }
    }

    public async Task<AuditChainStatusDto> VerifyChainAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var sealedEntries = db.AuditEntries.AsNoTracking().Where(e => e.ChainPosition != null).OrderBy(e => e.ChainPosition).AsAsyncEnumerable();
        var count = 0;
        long? broken = null;
        var previous = AuditChain.GenesisHash;
        // Streamed rather than loaded at once, because the audit log only grows.
        await foreach (var entry in sealedEntries.WithCancellation(cancellationToken))
        {
            count++;
            if (broken is null && !AuditChain.Fits(entry, count, previous)) { broken = entry.Id; }
            previous = entry.Hash!;
        }

        // An entry still unsealed long after the job runs every few seconds had its seal removed in the database.
        var unsealedLimit = now - UnsealedLimit;
        var unsealed = await db.AuditEntries.CountAsync(e => e.Hash == null && e.OccurredAt < unsealedLimit, cancellationToken);
        return new AuditChainStatusDto(count, broken, unsealed, now);
    }

    private static string? Truncate(string? value, int length) => value?.Length > length ? value[..length] : value;
}
