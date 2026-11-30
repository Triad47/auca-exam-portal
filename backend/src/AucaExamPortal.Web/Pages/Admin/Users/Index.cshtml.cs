using AucaExamPortal.Application;
using AucaExamPortal.Application.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Admin.Users;

public sealed class IndexModel(UserService userService) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Role { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    public PagedList<UserListItemDto> Users { get; private set; } = new([], 1, 1, 0);

    public async Task OnGetAsync([FromQuery(Name = "pageNumber")] int page, CancellationToken cancellationToken)
    {
        Role = string.IsNullOrEmpty(Role) ? null : Role;
        Search = string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();
        Users = await userService.ListAsync(page, Role, Search, cancellationToken);
    }
}
