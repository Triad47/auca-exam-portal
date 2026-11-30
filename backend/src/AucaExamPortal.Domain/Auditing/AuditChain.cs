using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AucaExamPortal.Domain.Auditing;

// Like the results chain: each sealed audit entry stores the hash of the one before it, so changing, inserting or
// deleting an entry in the database breaks the chain at that point.
public static class AuditChain
{
    public static readonly string GenesisHash = new('0', 64);

    public static string ComputeHash(AuditEntry entry)
    {
        var canonical = string.Join('|',
            entry.PreviousHash,
            entry.ChainPosition?.ToString(CultureInfo.InvariantCulture),
            entry.Id.ToString(CultureInfo.InvariantCulture),
            entry.OccurredAt.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture),
            entry.UserId,
            entry.UserName,
            entry.Action,
            entry.EntityType,
            entry.EntityId,
            entry.Details,
            entry.IpAddress,
            entry.RequestId);

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    }

    // Takes the sealed entries in chain order and returns the first one that does not fit, or null if all do.
    public static long? FindFirstBrokenEntry(IEnumerable<AuditEntry> sealedInOrder)
    {
        var expectedPrevious = GenesisHash;
        var expectedPosition = 1L;
        foreach (var entry in sealedInOrder)
        {
            if (!Fits(entry, expectedPosition, expectedPrevious))
            {
                return entry.Id;
            }

            expectedPrevious = entry.Hash!;
            expectedPosition++;
        }

        return null;
    }

    public static bool Fits(AuditEntry entry, long expectedPosition, string expectedPrevious) =>
        entry.ChainPosition == expectedPosition && entry.PreviousHash == expectedPrevious && entry.HasValidHash();
}
