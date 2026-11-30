using AucaExamPortal.Application.Students;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.ExamOfficer.Students;

public sealed class DetailsModel(StudentRecordService records) : PageModel
{
    public StudentRecordDto Record { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(string id, CancellationToken cancellationToken)
    {
        var record = await records.GetAsync(id, cancellationToken);
        if (record is null) { return NotFound(); }
        Record = record;
        return Page();
    }
}
