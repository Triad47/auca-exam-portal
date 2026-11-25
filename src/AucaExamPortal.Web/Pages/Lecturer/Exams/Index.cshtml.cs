using Microsoft.AspNetCore.Mvc;
using AucaExamPortal.Application;
using AucaExamPortal.Application.Exams;
using AucaExamPortal.Web.Pages.Shared;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Lecturer.Exams;

public sealed class IndexModel(ExamService exams) : PageModel
{
    public PagedList<ExamRowDto> Exams { get; private set; } = new([], 1, 25, 0);
    public PagerModel Pager => new(Exams.Page, Exams.TotalPages, Exams.TotalCount, "exams");

    public async Task OnGetAsync([FromQuery(Name = "pageNumber")] int page, CancellationToken cancellationToken) =>
        Exams = await exams.ListAsync(page, cancellationToken);
}
