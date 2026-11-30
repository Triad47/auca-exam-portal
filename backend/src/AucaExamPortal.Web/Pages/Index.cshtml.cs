using AucaExamPortal.Application.Home;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages;

public sealed class IndexModel(HomeService homeService, TimeProvider clock) : PageModel
{
    public HomeDto Home { get; private set; } = null!;

    public DateTimeOffset Now { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var home = await homeService.GetAsync(cancellationToken);
        if (home is null)
        {
            return RedirectToPage("/Account/AccessDenied");
        }

        Home = home;
        Now = clock.GetUtcNow();
        return Page();
    }
}
