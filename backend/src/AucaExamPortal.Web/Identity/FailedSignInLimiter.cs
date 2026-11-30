using System.Threading.RateLimiting;

namespace AucaExamPortal.Web.Identity;

// Two limits on failed sign ins, both kept in memory. Per network address: stops one common password being tried
// against every account. Per account and address together: stops guessing one password without letting a stranger
// on another network lock a student out before an exam. Only failures count, so a whole class signing in at once
// from one campus address is never slowed down.
public sealed class FailedSignInLimiter : IDisposable
{
    public const int FailuresAllowed = 50;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
    public const int AccountFailuresAllowed = 5;
    public static readonly TimeSpan AccountWindow = TimeSpan.FromMinutes(10);

    private readonly PartitionedRateLimiter<string> _networks = PartitionedRateLimiter.Create<string, string>(address =>
        RateLimitPartition.GetSlidingWindowLimiter(address, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = FailuresAllowed,
            Window = Window,
            SegmentsPerWindow = 15,
        }));

    private readonly PartitionedRateLimiter<string> _accounts = PartitionedRateLimiter.Create<string, string>(key =>
        RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = AccountFailuresAllowed,
            Window = AccountWindow,
            SegmentsPerWindow = 10,
        }));

    public bool IsBlocked(string address) => IsExhausted(_networks, address);

    public bool IsAccountBlocked(string email, string address) => IsExhausted(_accounts, AccountKey(email, address));

    public void RecordFailure(string address) => _networks.AttemptAcquire(address).Dispose();

    public void RecordFailure(string email, string address)
    {
        RecordFailure(address);
        _accounts.AttemptAcquire(AccountKey(email, address)).Dispose();
    }

    public void Dispose()
    {
        _networks.Dispose();
        _accounts.Dispose();
    }

    private static bool IsExhausted(PartitionedRateLimiter<string> limiter, string key)
    {
        using var probe = limiter.AttemptAcquire(key, 0);
        return !probe.IsAcquired;
    }

    private static string AccountKey(string email, string address) => $"{email.Trim().ToUpperInvariant()}|{address}";
}
