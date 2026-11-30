using AucaExamPortal.Application.Search;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Search;

public sealed class IndexModel(SearchService search) : PageModel
{
    [BindProperty(SupportsGet = true, Name = "q")]
    public string? Query { get; set; }

    public IReadOnlyList<SearchHit> Hits { get; private set; } = [];

    public bool TooShort => (Query?.Trim().Length ?? 0) < SearchService.MinimumLength;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Hits = await search.SearchAsync(Query, cancellationToken);

        // One clear match goes straight to it, the way people expect from a search box.
        if (Hits.Count == 1)
        {
            var (page, route) = Target(Hits[0]);
            return RedirectToPage(page, route);
        }

        return Page();
    }

    public static (string Page, object Route) Target(SearchHit hit) => hit.Target switch
    {
        SearchTarget.UserAccount => ("/Admin/Users/Details", new { id = hit.Id }),
        SearchTarget.StudentRecord => ("/ExamOfficer/Students/Details", new { id = hit.Id }),
        SearchTarget.Course => ("/Admin/Courses/Details", new { id = hit.Id }),
        SearchTarget.QuestionBank => ("/Lecturer/Questions/Index", new { courseId = hit.Id }),
        SearchTarget.OfficerSession => ("/ExamOfficer/Sessions/Details", new { id = hit.Id }),
        SearchTarget.LecturerResults => ("/Lecturer/Results/Session", new { id = hit.Id }),
        SearchTarget.ExamBuilder => ("/Lecturer/Exams/Index", new { }),
        SearchTarget.Monitor => ("/Invigilator/Monitor", new { id = hit.Id }),
        SearchTarget.Briefing => ("/Student/Briefing", new { sessionId = hit.Id }),
        _ => ("/Student/Results", new { }),
    };
}
