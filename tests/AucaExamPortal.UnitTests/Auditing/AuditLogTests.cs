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

    public void Dispose() => _world.Dispose();
}
