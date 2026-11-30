using System.Threading.RateLimiting;

namespace AucaExamPortal.Web;

public static class RateLimits
{
    public const string Verification = "verification";

    public static IServiceCollection AddPortalRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            // Only browser flags are throttled. Answer saves and submissions must remain independent.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                HttpMethods.IsPost(context.Request.Method)
                && context.Request.Path.StartsWithSegments("/Student/Attempt", StringComparison.OrdinalIgnoreCase)
                && string.Equals(context.Request.Query["handler"].FirstOrDefault(), "RecordIntegrityEvent", StringComparison.OrdinalIgnoreCase)
                    ? RateLimitPartition.GetSlidingWindowLimiter(
                        context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                            ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = 20, Window = TimeSpan.FromSeconds(10), SegmentsPerWindow = 10,
                        })
                    : RateLimitPartition.GetNoLimiter("unlimited"));
            options.AddPolicy(Verification, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
        });
}
