using System.Threading.RateLimiting;

namespace AucaExamPortal.Web.Identity;

// Account lockout stops guessing one person's password, but not one common password tried against every account.
// Counting failures per network address stops that. Only failures count, so a whole class signing in at once
// from one campus address is never slowed down.
public sealed class FailedSignInLimiter : IDisposable
{
    public const int FailuresAllowed = 50;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private readonly PartitionedRateLimiter<string> _limiter = PartitionedRateLimiter.Create<string, string>(address =>
        RateLimitPartition.GetSlidingWindowLimiter(address, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = FailuresAllowed,
            Window = Window,
            SegmentsPerWindow = 15,
        }));

    public bool IsBlocked(string address)
    {
        using var probe = _limiter.AttemptAcquire(address, 0);
        return !probe.IsAcquired;
    }

    public void RecordFailure(string address) => _limiter.AttemptAcquire(address).Dispose();

    public void Dispose() => _limiter.Dispose();
}
