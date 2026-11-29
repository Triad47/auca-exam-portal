namespace AucaExamPortal.Web;

public static class SecurityHeaders
{
    // Scripts and styles load only from our own files. This is why the guide bans inline <script> blocks and style attributes.
    // SignalR uses WebSocket, so connect-src allows ws: and wss:. In dev, ws: also covers the dotnet watch reload socket.
    private const string ContentSecurityPolicy =
        "default-src 'self'; img-src 'self' data:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'; connect-src 'self' ws: wss:";

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app, IWebHostEnvironment environment)
    {
        // ws: in the base policy covers both SignalR and dotnet watch, so dev and prod use the same string.
        _ = environment;
        return app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = ContentSecurityPolicy;
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            await next();
        });
    }
}
