using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages;

[IgnoreAntiforgeryToken]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class ErrorModel : PageModel
{
    public string Heading { get; private set; } = "This page could not be loaded";

    public string Explanation { get; private set; } =
        "An unexpected error stopped this page from loading. It has been logged. Try again in a moment, and tell your administrator if it keeps happening.";

    public void OnGet(int? statusCode)
    {
        if (statusCode == StatusCodes.Status404NotFound)
        {
            Heading = "Page not found";
            Explanation = "The address may be mistyped, or the page may have moved. Check the address or use the menu.";
        }
        else if (statusCode == StatusCodes.Status429TooManyRequests)
        {
            Heading = "Too many requests";
            Explanation = "You sent a lot of requests in a short time. Wait a minute, then try again. Answers you already saved are safe.";
        }
    }
}
