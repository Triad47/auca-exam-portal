using AucaExamPortal.Application;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Web.Pages.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Admin.Users;

public sealed class IndexModel(UserService userService) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Role { get; set; }

    public PagedList<UserListItemDto> Users { get; private set; } = new([], 1, 1, 0);

    public PagerModel Pager => new(Users.Page, Users.TotalPages, Users.TotalCount, "users");

    public async Task OnGetAsync([FromQuery(Name = "pageNumber")] int page, CancellationToken cancellationToken)
    {
        Role = string.IsNullOrEmpty(Role) ? null : Role;
        Users = await userService.ListAsync(page, Role, cancellationToken);
    }
}
