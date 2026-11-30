using AucaExamPortal.Web.Identity;

namespace AucaExamPortal.ApiTests;

public sealed class SignInLimitTests
{
    [Fact]
    public void FailedSignIns_ExhaustedNetwork_BlocksOnlyThatNetwork()
    {
        using var limiter = new FailedSignInLimiter();
        Assert.False(limiter.IsBlocked("network-a"));
        for (var attempt = 0; attempt < FailedSignInLimiter.FailuresAllowed; attempt++)
        {
            limiter.RecordFailure("network-a");
        }
        Assert.True(limiter.IsBlocked("network-a"));
        Assert.False(limiter.IsBlocked("network-b"));
    }

    [Fact]
    public void FailedSignIns_ExhaustedAccount_BlocksOnlyThatAccountOnThatNetwork()
    {
        using var limiter = new FailedSignInLimiter();
        for (var attempt = 0; attempt < FailedSignInLimiter.AccountFailuresAllowed; attempt++)
        {
            limiter.RecordFailure("s25131@auca.ac.rw", "network-a", onCampus: false, DateTimeOffset.UtcNow);
        }
        Assert.True(limiter.IsAccountBlocked("S25131@auca.ac.rw ", "network-a"));
        Assert.False(limiter.IsAccountBlocked("s25131@auca.ac.rw", "network-b"));
        Assert.False(limiter.IsAccountBlocked("s25132@auca.ac.rw", "network-a"));
        Assert.False(limiter.IsBlocked("network-a"));
    }
}
