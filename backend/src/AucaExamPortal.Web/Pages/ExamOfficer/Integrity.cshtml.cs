using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Results;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.ExamOfficer;

public sealed class IntegrityModel(ResultService resultService, AuditLog auditLog) : PageModel
{
    public ChainStatusDto Status { get; private set; } = null!;

    public AuditChainStatusDto AuditStatus { get; private set; } = null!;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Status = await resultService.VerifyChainAsync(cancellationToken);
        AuditStatus = await auditLog.VerifyChainAsync(cancellationToken);
    }
}
