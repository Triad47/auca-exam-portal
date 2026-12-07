namespace AucaExamPortal.Web;

public static class SecurityHeaders
{
    // Scripts and styles load only from our own files. This is why the guide bans inline <script> blocks and style attributes.
    // The SignalR socket needs no extra source: browsers treat 'self' as covering ws and wss to the same host.
    private const string ContentSecurityPolicy =
        "default-src 'self'; img-src 'self' data:; object-src 'none'; frame-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    private static readonly string[] PageMethods = [HttpMethods.Get, HttpMethods.Head, HttpMethods.Post];

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app, IWebHostEnvironment environment)
    {
        // dotnet watch reloads the browser over a local WebSocket, which the policy would otherwise block.
        var policy = environment.IsDevelopment()
            ? ContentSecurityPolicy + "; connect-src 'self' ws://localhost:* wss://localhost:*"
            : ContentSecurityPolicy;

        return app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = policy;
            headers.XContentTypeOptions = "nosniff";
            // Older browsers ignore frame-ancestors. Set before anti forgery adds its weaker SAMEORIGIN.
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
            // A window this portal opens, or that opens it, gets no handle on the other, and no other site may embed
            // its files, marks or transcripts.
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            headers["Cross-Origin-Resource-Policy"] = "same-origin";

            var request = context.Request;
            var hub = request.Path.StartsWithSegments("/hubs");
            // Razor Pages render a page even when no handler matches the method, skipping the code that loads its
            // data, so TRACE or PUT crashed signed in pages. Pages only ever take GET and POST. SignalR also uses
            // DELETE, and the API answers unknown methods itself.
            if (!hub && !request.Path.StartsWithSegments("/api") && !PageMethods.Contains(request.Method, StringComparer.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
                headers.Allow = "GET, HEAD, POST";
                await context.Response.WriteAsync("This address only accepts GET and POST requests.");
                return;
            }

            // Hub calls carry no anti forgery token, and browsers send the sign in cookie to a WebSocket opened by
            // any page on the same site, such as another subdomain. Only the portal's own pages may connect.
            var origins = request.Headers.Origin;
            if (hub && origins.Count > 0 && (origins.Count != 1 || !IsSameOrigin(origins[0], request)))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsync("Live updates are only available from the portal's own pages.");
                return;
            }

            await next();
        });
    }

    private static bool IsSameOrigin(string? origin, HttpRequest request) =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && string.Equals(uri.Scheme, request.Scheme, StringComparison.OrdinalIgnoreCase)
        && string.Equals(uri.Host, request.Host.Host, StringComparison.OrdinalIgnoreCase)
        && (request.Host.Port is { } port ? uri.Port == port : uri.IsDefaultPort)
        && uri.AbsolutePath == "/" && uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0;
}
