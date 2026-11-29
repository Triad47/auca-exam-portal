using AucaExamPortal.Application.Exams;
using AucaExamPortal.Application.Integrity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Student;

// The page between "my exams" and the exam room. Nothing starts until the student presses Start exam,
// so they read the length, the marks and this session's rules before the clock runs.
public sealed class BriefingModel(ExamPaperService papers, IntegrityService integrity, TimeProvider clock) : PageModel
{
    public ExamBriefingDto? Briefing { get; private set; }

    public IntegrityPolicyDto? Policy { get; private set; }

    public DateTimeOffset Now { get; private set; }

    public bool IsOpen => Briefing is { } b && Now >= b.StartsAt && Now < b.EndsAt;

    public int MinutesLeft => Briefing is null ? 0 : (int)Math.Ceiling(Math.Max(0, (Briefing.EndsAt - Now).TotalMinutes));

    public async Task<IActionResult> OnGetAsync(int sessionId, CancellationToken cancellationToken)
    {
        Briefing = await papers.GetBriefingAsync(sessionId, cancellationToken);
        if (Briefing is null) { return NotFound(); }

        Now = clock.GetUtcNow();
        Policy = await integrity.GetPolicyForSessionAsync(sessionId, cancellationToken);
        return Page();
    }
}
