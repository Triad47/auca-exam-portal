namespace AucaExamPortal.Web;

public static class SecurityHeaders
{
    // Scripts and styles load only from our own files. This is why the guide bans inline <script> blocks and style attributes.
    // The SignalR socket needs no extra source: browsers treat 'self' as covering ws and wss to the same host.
    private const string ContentSecurityPolicy =
        "default-src 'self'; img-src 'self' data:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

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
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
            await next();
        });
    }
}
