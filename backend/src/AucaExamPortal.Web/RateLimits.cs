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
        // Opening a live connection. Reconnects and reloads need a few a minute; a script opening hundreds would hold memory.
        ("live-connections", r => r.Path.StartsWithSegments("/hubs") && r.Path.Value!.EndsWith("/negotiate", StringComparison.OrdinalIgnoreCase), 20, TimeSpan.FromMinutes(1)),
        // Each transcript adds rows and an audit entry. Nobody needs more than a few an hour; a script could add millions.
        ("new-transcripts", r => IsPost(r) && IsHandler(r, "/Student/Transcripts", "Issue"), 5, TimeSpan.FromHours(1)),
        // Guessing the current password from a session someone left open would turn it into a password that outlives it.
        ("password", r => IsPost(r) && r.Path.StartsWithSegments("/Account/ChangePassword", StringComparison.OrdinalIgnoreCase), 5, TimeSpan.FromMinutes(15)),
        ("search",r => HttpMethods.IsGet(r.Method) && r.Path.StartsWithSegments("/Search", StringComparison.OrdinalIgnoreCase), 30, TimeSpan.FromMinutes(1)),
    ];

    public static IServiceCollection AddPortalRateLimits(this IServiceCollection services, IConfiguration configuration)
    {
        // Every other request also has a ceiling, so a script or scanner cannot hammer any page or API call. A signed
        // in person is counted alone. Visitors who are not signed in are counted by network address, and the campus
        // shares one address: at exam start a few hundred students sign in within a minute, about three requests each.
        // Static files are served before this and never count. Raise these in settings for a larger campus.
        var perPerson = configuration.GetValue("RateLimits:PerPersonPerMinute", 300);
        var perVisitorAddress = configuration.GetValue("RateLimits:VisitorsPerAddressPerMinute", 1200);
        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (rejected, cancellationToken) =>
            {
                var http = rejected.HttpContext;
                // Sliding windows do not say when room frees up, so they get the minute the message asks for.
                var seconds = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait) ? (int)Math.Ceiling(wait.TotalSeconds) : 60;
                http.Response.Headers.RetryAfter = Math.Max(1, seconds).ToString(System.Globalization.CultureInfo.InvariantCulture);

                // Pages show the error page, which explains what to do. The API answers with its usual problem format.
                if (http.Request.Path.StartsWithSegments("/api"))
                {
                    await Results.Problem(statusCode: StatusCodes.Status429TooManyRequests, title: "Too many requests.",
                        detail: "You sent a lot of requests in a short time. Wait a minute, then try again.",
                        extensions: new Dictionary<string, object?> { ["code"] = "rate.limited" }).ExecuteAsync(http);
                }
            };
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var address = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                foreach (var (name, matches, permits, window) in PerPerson)
                {
                    if (!matches(context.Request)) { continue; }
                    return Sliding($"{name}|{userId ?? address}", permits, window);
                }

                // Handing in an exam is never refused. The error page explains a refusal, so it is never refused itself.
                // Live monitor calls are checked one by one in the hub, and a busy exam can send many over a fallback
                // connection.
                if (IsHandler(context.Request, "/Student/Attempt", "Submit")
                    || context.Request.Path.StartsWithSegments("/Error") || context.Request.Path.StartsWithSegments("/hubs"))
                {
                    return RateLimitPartition.GetNoLimiter("exempt");
                }

                return userId is not null
                    ? Sliding($"person|{userId}", perPerson, TimeSpan.FromMinutes(1))
                    : Sliding($"visitor|{address}", perVisitorAddress, TimeSpan.FromMinutes(1));
            });
            options.AddPolicy(Verification, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
        });
    }

    private static RateLimitPartition<string> Sliding(string key, int permits, TimeSpan window) =>
        RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = permits, Window = window, SegmentsPerWindow = 10,
        });

    private static bool IsPost(HttpRequest request) => HttpMethods.IsPost(request.Method);

    private static bool IsHandler(HttpRequest request, string page, string handler) =>
        request.Path.StartsWithSegments(page, StringComparison.OrdinalIgnoreCase)
        && string.Equals(request.Query["handler"].FirstOrDefault(), handler, StringComparison.OrdinalIgnoreCase);
}
