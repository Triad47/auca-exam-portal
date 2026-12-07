using System.Security.Cryptography;
using System.Text;

namespace AucaExamPortal.Web;

internal static class AttemptSessionCookie
{
    public static string Name(int attemptId) => $"exam_token_{attemptId}";

    public static string Read(HttpRequest request, int attemptId) => request.Cookies[Name(attemptId)] ?? string.Empty;

    // Tabs share cookies. A page opened before a session change must still prove which session rendered it.
    public static string ViewId(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public static string ReadForView(HttpRequest? request, int attemptId, string? viewId)
    {
        if (request is null || viewId is not { Length: 64 }) { return string.Empty; }

        var token = Read(request, attemptId);
        return token.Length > 0 && string.Equals(ViewId(token), viewId, StringComparison.Ordinal) ? token : string.Empty;
    }
}
