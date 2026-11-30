using AucaExamPortal.Application;
using AucaExamPortal.Application.Exams;
using AucaExamPortal.Application.QuestionBank;
using AucaExamPortal.Domain.QuestionBank;
using AucaExamPortal.Web.Pages.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Lecturer.Exams;

public sealed class BuildModel(ExamService exams) : PageModel
{
    public ExamDetailsDto Exam { get; private set; } = null!;
    public IReadOnlyList<ApprovedQuestionDto> Questions { get; private set; } = [];

    // Questions not yet in the exam, for the Add question list.
    public IReadOnlyList<ApprovedQuestionDto> AvailableQuestions { get; private set; } = [];
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var exam = await exams.GetAsync(id, cancellationToken);
        if (exam is null) { return NotFound(); }
        Exam = exam;
        var available = await exams.ListQuestionsAsync(id, cancellationToken);
        if (!available.Succeeded) { return NotFound(); }
        var chosen = exam.Sections.SelectMany(section => section.QuestionIds).ToHashSet();
        Questions = available.Value;
        AvailableQuestions = available.Value.Where(question => !chosen.Contains(question.Id)).ToList();
        return Page();
    }

    public async Task<IActionResult> OnPostSectionAsync(int id, CancellationToken cancellationToken) =>
        await RespondAsync(id, ModelState.IsValid ? await exams.AddSectionAsync(id, Input.Title, cancellationToken) : BindingFailure(), cancellationToken);

    public async Task<IActionResult> OnPostRuleAsync(int id, CancellationToken cancellationToken) =>
        await RespondAsync(id, ModelState.IsValid ? await exams.AddRuleAsync(id, Input.SectionId,
            new(Input.Topic, Input.Difficulty, Input.Count, Input.QuestionMarks, Input.Type), cancellationToken) : BindingFailure(), cancellationToken);

    public async Task<IActionResult> OnPostQuestionsAsync(int id, int sectionId, int[] questionIds, CancellationToken cancellationToken)
    {
        var outcome = await Bulk.RunAsync(questionIds, questionId => exams.AddQuestionAsync(id, sectionId, questionId, cancellationToken));
        TempData.Report(outcome, "question", "questions", "added");
        return RedirectToPage(new { id });
    }

    // Each entry arrives as "question:12" or "rule:3", so questions and random selections can be removed together.
    public async Task<IActionResult> OnPostBulkRemoveAsync(int id, int sectionId, string[] entries, CancellationToken cancellationToken)
    {
        var outcome = await Bulk.RunAsync(entries, entry =>
        {
            var parts = entry.Split(':');
            return parts.Length == 2 && parts[0] is "question" or "rule" && int.TryParse(parts[1], out var entryId)
                ? exams.RemoveAsync(id, sectionId, parts[0], entryId, cancellationToken)
                : Task.FromResult(Result.Failure("Reload the page and select the entries again."));
        });
        TempData.Report(outcome, "entry", "entries", "removed");
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRemoveAsync(int id, int sectionId, string entryType, int entryId, CancellationToken cancellationToken) =>
        await RespondAsync(id, ModelState.IsValid ? await exams.RemoveAsync(id, sectionId, entryType, entryId, cancellationToken) : BindingFailure(), cancellationToken);

    public async Task<IActionResult> OnPostPublishAsync(int id, CancellationToken cancellationToken) =>
        await RespondAsync(id, await exams.PublishAsync(id, cancellationToken), cancellationToken,
            "Exam published. Students receive their papers when the session starts.");

    public async Task<IActionResult> OnPostUnpublishAsync(int id, CancellationToken cancellationToken) =>
        await RespondAsync(id, await exams.UnpublishAsync(id, cancellationToken), cancellationToken,
            "Exam moved back to draft. Publish it again before the session starts.");

    private async Task<IActionResult> RespondAsync(int id, Result saved, CancellationToken cancellationToken, string message = "Exam saved.")
    {
        if (!saved.Succeeded)
        {
            ModelState.AddModelError(string.Empty, saved.Error!);
            return await OnGetAsync(id, cancellationToken);
        }

        TempData["StatusMessage"] = message;
        return RedirectToPage(new { id });
    }

    private static Result BindingFailure() => Result.Failure("Check the selected section and enter valid numbers before saving.");

    public sealed class InputModel
    {
        public string Title { get; set; } = string.Empty;
        public int SectionId { get; set; }
        public string Topic { get; set; } = string.Empty;
        public QuestionDifficulty Difficulty { get; set; } = QuestionDifficulty.Medium;
        public int Count { get; set; } = 1;
        public decimal QuestionMarks { get; set; } = 1m;
        public QuestionType? Type { get; set; }
    }
}
