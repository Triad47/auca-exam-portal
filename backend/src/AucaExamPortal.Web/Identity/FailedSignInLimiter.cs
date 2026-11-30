using System.Collections.Concurrent;
using System.Threading.RateLimiting;

namespace AucaExamPortal.Web.Identity;

public enum SignInAlert
{
    None,
    NetworkBurst,
    PortalWideBurst,
}

// Limits on failed sign ins, all kept in memory. Per network address: stops one common password being tried against
// every account. Per account and address together: stops guessing one password without letting a stranger on
// another network lock a student out before an exam. The campus network gets a far higher network limit, because
// every student there shares one address and ordinary typing mistakes at exam start would otherwise block them all.
// Only failures count, so a whole class signing in at once is never slowed down.
public sealed class FailedSignInLimiter : IDisposable
{
    public const int FailuresAllowed = 50;
    public const int CampusFailuresAllowed = 2000;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
    public const int AccountFailuresAllowed = 5;
    public static readonly TimeSpan AccountWindow = TimeSpan.FromMinutes(10);
    public const int PortalWideAlertThreshold = 500;
    private static readonly TimeSpan AlertQuietPeriod = TimeSpan.FromMinutes(15);

    private readonly PartitionedRateLimiter<string> _networks = SlidingLimiter(FailuresAllowed, Window, 15);
    private readonly PartitionedRateLimiter<string> _campus = SlidingLimiter(CampusFailuresAllowed, Window, 15);
    private readonly PartitionedRateLimiter<string> _accounts = SlidingLimiter(AccountFailuresAllowed, AccountWindow, 10);
    // Counts failures towards an alert, separately from the blocking limits, so the campus still raises one.
    private readonly PartitionedRateLimiter<string> _networkAlerts = SlidingLimiter(FailuresAllowed, Window, 15);
    private readonly PartitionedRateLimiter<string> _portalAlerts = SlidingLimiter(PortalWideAlertThreshold, TimeSpan.FromHours(1), 12);
    private readonly ConcurrentDictionary<string, DateTimeOffset> _lastAlert = new();

    public bool IsBlocked(string address, bool onCampus = false) => IsExhausted(onCampus ? _campus : _networks, address);

    public bool IsAccountBlocked(string email, string address) => IsExhausted(_accounts, AccountKey(email, address));

    public void RecordFailure(string address, bool onCampus = false) => (onCampus ? _campus : _networks).AttemptAcquire(address).Dispose();

    // Returns an alert the first time a threshold is passed, then stays quiet for 15 minutes so logs are not flooded.
    public SignInAlert RecordFailure(string email, string address, bool onCampus, DateTimeOffset now)
    {
        RecordFailure(address, onCampus);
        _accounts.AttemptAcquire(AccountKey(email, address)).Dispose();
        if (!Acquire(_portalAlerts, "portal") && ShouldAlert("portal", now)) { return SignInAlert.PortalWideBurst; }
        if (!Acquire(_networkAlerts, address) && ShouldAlert(address, now)) { return SignInAlert.NetworkBurst; }
        return SignInAlert.None;
    }

    public void Dispose()
    {
        _networks.Dispose();
        _campus.Dispose();
        _accounts.Dispose();
        _networkAlerts.Dispose();
        _portalAlerts.Dispose();
    }

    private bool ShouldAlert(string key, DateTimeOffset now)
    {
        var last = _lastAlert.GetValueOrDefault(key);
        if (now - last < AlertQuietPeriod) { return false; }
        _lastAlert[key] = now;
        return true;
    }

    private static PartitionedRateLimiter<string> SlidingLimiter(int permits, TimeSpan window, int segments) =>
        PartitionedRateLimiter.Create<string, string>(key => RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = window,
            SegmentsPerWindow = segments,
        }));

    private static bool Acquire(PartitionedRateLimiter<string> limiter, string key)
    {
        using var lease = limiter.AttemptAcquire(key);
        return lease.IsAcquired;
    }

    private static bool IsExhausted(PartitionedRateLimiter<string> limiter, string key)
    {
        using var probe = limiter.AttemptAcquire(key, 0);
        return !probe.IsAcquired;
    }

    private static string AccountKey(string email, string address) => $"{email.Trim().ToUpperInvariant()}|{address}";
}
