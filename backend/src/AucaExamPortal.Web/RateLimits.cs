using System.Security.Claims;
using System.Threading.RateLimiting;

namespace AucaExamPortal.Web;

public static class RateLimits
{
    public const string Verification = "verification";

    // Per signed in person, high enough that no one reaches them by hand and low enough to stop a script. Exam
    // submission is never limited. A refused answer save is retried by the exam room every few seconds, so nothing is lost.
    private static readonly (string Name, Func<HttpRequest, bool> Matches, int Permits, TimeSpan Window)[] PerPerson =
    [
        ("flags", r => IsPost(r) && IsHandler(r, "/Student/Attempt", "RecordIntegrityEvent"), 20, TimeSpan.FromSeconds(10)),
        ("saves", r => IsPost(r) && IsHandler(r, "/Student/Attempt", "SaveAnswer"), 40, TimeSpan.FromSeconds(10)),
        ("transcripts", r => HttpMethods.IsGet(r.Method) && (IsHandler(r, "/Student/Transcripts", "Download") || IsHandler(r, "/Student/Transcripts", "View")), 10, TimeSpan.FromMinutes(1)),
        ("search", r => HttpMethods.IsGet(r.Method) && r.Path.StartsWithSegments("/Search", StringComparison.OrdinalIgnoreCase), 30, TimeSpan.FromMinutes(1)),
    ];

    public static IServiceCollection AddPortalRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                foreach (var (name, matches, permits, window) in PerPerson)
                {
                    if (!matches(context.Request)) { continue; }
                    var who = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                    return RateLimitPartition.GetSlidingWindowLimiter($"{name}|{who}", _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = permits, Window = window, SegmentsPerWindow = 10,
                    });
                }

                return RateLimitPartition.GetNoLimiter("unlimited");
            });
            options.AddPolicy(Verification, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
        });

    private static bool IsPost(HttpRequest request) => HttpMethods.IsPost(request.Method);

    private static bool IsHandler(HttpRequest request, string page, string handler) =>
        request.Path.StartsWithSegments(page, StringComparison.OrdinalIgnoreCase)
        && string.Equals(request.Query["handler"].FirstOrDefault(), handler, StringComparison.OrdinalIgnoreCase);
}
