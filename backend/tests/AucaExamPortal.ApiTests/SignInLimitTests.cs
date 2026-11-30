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
}
