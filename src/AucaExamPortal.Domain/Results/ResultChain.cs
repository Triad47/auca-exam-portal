using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AucaExamPortal.Domain.Results;

// Every result entry stores the hash of the entry before it. Changing, inserting or deleting any
// entry in the database breaks every hash after it, which VerifyChain detects.
public static class ResultChain
{
    public static readonly string GenesisHash = new('0', 64);

    public static string ComputeHash(
        string previousHash,
        int examSessionId,
        string studentId,
        decimal score,
        decimal maxScore,
        DateTimeOffset recordedAt,
        string recordedById,
        string reason)
    {
        var canonical = string.Join('|',
            previousHash,
            examSessionId.ToString(CultureInfo.InvariantCulture),
            studentId,
            score.ToString("F2", CultureInfo.InvariantCulture),
            maxScore.ToString("F2", CultureInfo.InvariantCulture),
            recordedAt.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture),
            recordedById,
            reason);

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
    }

    // Returns the ID of the first entry whose stored hash no longer matches its content or its predecessor, or null if the chain is intact.
    public static long? FindFirstBrokenEntry(IEnumerable<ResultEntry> entriesInOrder)
    {
        var expectedPrevious = GenesisHash;
        foreach (var entry in entriesInOrder)
        {
            if (entry.PreviousHash != expectedPrevious || !entry.HasValidHash())
            {
                return entry.Id;
            }

            expectedPrevious = entry.Hash;
        }

        return null;
    }
}
