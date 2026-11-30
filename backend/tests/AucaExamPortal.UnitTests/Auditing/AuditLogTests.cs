using AucaExamPortal.Application.Auditing;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.Auditing;

public sealed class AuditLogTests : IDisposable
{
    private readonly TestWorld _world = new();

    [Fact]
    public async Task DiscardPending_UnsavedEntry_DoesNotWriteAuditEntry()
    {
        var audit = new AuditLog(_world.Database.Context, _world.CurrentUser, _world.Clock);
        var entry = audit.Record("GradingFinalized", "GradingSubmission", "paper-1");
        audit.DiscardPending(entry);
        await _world.Database.Context.SaveChangesAsync();
        Assert.Empty(await _world.Database.Context.AuditEntries.ToListAsync());
    }

    [Fact]
    public async Task DiscardPending_SavedEntry_CannotDeleteAuditHistory()
    {
        var audit = new AuditLog(_world.Database.Context, _world.CurrentUser, _world.Clock);
        var entry = audit.Record("GradingFinalized", "GradingSubmission", "paper-1");
        await _world.Database.Context.SaveChangesAsync();
        Assert.Throws<InvalidOperationException>(() => audit.DiscardPending(entry));
        using var verification = _world.Database.CreateContext();
        Assert.Single(await verification.AuditEntries.ToListAsync());
    }

    [Fact]
    public async Task Record_SignedInRequest_KeepsAddressAndRequest()
    {
        var audit = new AuditLog(_world.Database.Context, _world.CurrentUser, _world.Clock);
        audit.Record("CourseCreated", "Course", "1");
        await _world.Database.Context.SaveChangesAsync();
        var entry = await _world.Database.Context.AuditEntries.SingleAsync();
        Assert.Equal("192.0.2.10", entry.IpAddress);
        Assert.Equal("test-request", entry.RequestId);
    }

    [Fact]
    public async Task SealPending_NewEntries_WaitThenJoinAnIntactChain()
    {
        var audit = await RecordThreeAsync();
        Assert.Equal(0, await audit.SealPendingAsync(CancellationToken.None));

        _world.Clock.Now += AuditLog.SealDelay;
        Assert.Equal(3, await audit.SealPendingAsync(CancellationToken.None));
        var status = await audit.VerifyChainAsync(CancellationToken.None);
        Assert.True(status.IsIntact);
        Assert.Equal(3, status.SealedCount);
    }

    [Fact]
    public async Task VerifyChain_EntryChangedInDatabase_ReportsThatEntry()
    {
        var audit = await SealedThreeAsync();
        var middle = await _world.Database.Context.AuditEntries.OrderBy(e => e.Id).Skip(1).Select(e => e.Id).FirstAsync();
        await _world.Database.Context.Database.ExecuteSqlAsync($"UPDATE AuditEntries SET Details = 'nothing happened' WHERE Id = {middle}");

        var status = await audit.VerifyChainAsync(CancellationToken.None);
        Assert.Equal(middle, status.FirstBrokenEntryId);
    }

    [Fact]
    public async Task VerifyChain_EntryDeletedInDatabase_ReportsTheNextEntry()
    {
        var audit = await SealedThreeAsync();
        var ids = await _world.Database.Context.AuditEntries.OrderBy(e => e.Id).Select(e => e.Id).ToListAsync();
        await _world.Database.Context.Database.ExecuteSqlAsync($"DELETE FROM AuditEntries WHERE Id = {ids[1]}");

        var status = await audit.VerifyChainAsync(CancellationToken.None);
        Assert.Equal(ids[2], status.FirstBrokenEntryId);
    }

    [Fact]
    public async Task VerifyChain_SealRemovedInDatabase_ReportsUnsealedEntry()
    {
        var audit = await SealedThreeAsync();
        var last = await _world.Database.Context.AuditEntries.MaxAsync(e => e.Id);
        await _world.Database.Context.Database.ExecuteSqlAsync(
            $"UPDATE AuditEntries SET Hash = NULL, PreviousHash = NULL, ChainPosition = NULL WHERE Id = {last}");
        _world.Clock.Now += TimeSpan.FromMinutes(10);

        var status = await audit.VerifyChainAsync(CancellationToken.None);
        Assert.False(status.IsIntact);
        Assert.Equal(1, status.UnsealedTooLong);
    }

    private async Task<AuditLog> RecordThreeAsync()
    {
        var audit = new AuditLog(_world.Database.Context, _world.CurrentUser, _world.Clock);
        foreach (var id in new[] { "1", "2", "3" }) { audit.Record("CourseCreated", "Course", id, $"Course {id}"); }
        await _world.Database.Context.SaveChangesAsync();
        return audit;
    }

    private async Task<AuditLog> SealedThreeAsync()
    {
        var audit = await RecordThreeAsync();
        _world.Clock.Now += AuditLog.SealDelay;
        await audit.SealPendingAsync(CancellationToken.None);
        _world.Database.Context.ChangeTracker.Clear();
        return audit;
    }

    public void Dispose() => _world.Dispose();
}
