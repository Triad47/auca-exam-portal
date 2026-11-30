using Microsoft.AspNetCore.Mvc;
using AucaExamPortal.Application;
using AucaExamPortal.Application.Auditing;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.ExamOfficer;

public sealed class AuditLogModel(AuditLog auditLog) : PageModel
{
    public PagedList<AuditEntryDto> Entries { get; private set; } = new([], 1, 1, 0);

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    public async Task OnGetAsync([FromQuery(Name = "pageNumber")] int page, CancellationToken cancellationToken)
    {
        Search = string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();
        Entries = await auditLog.ListAsync(page, cancellationToken, Search);
    }
}
