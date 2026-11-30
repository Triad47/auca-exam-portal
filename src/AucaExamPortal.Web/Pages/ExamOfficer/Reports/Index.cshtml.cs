using AucaExamPortal.Application.Integrity;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.ExamOfficer.Reports;

public sealed class IndexModel(ConductReportService reports) : PageModel
{
    public IReadOnlyList<ConductSummaryDto> Exams { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) => Exams = await reports.ListAsync(cancellationToken);
}
