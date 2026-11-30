using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Grading;
using AucaExamPortal.Domain.QuestionBank;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Lecturer.Grading;

public sealed class EssayModel(GradingService grading) : PageModel
{
    public GradingDetailsDto Submission { get; private set; } = null!;
    public GradingQuestionDto Question { get; private set; } = null!;
    public EssayPositionDto? Position { get; private set; }
    public bool Recorded => Submission.Recorded;
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(Guid id, Guid questionId, CancellationToken cancellationToken)
    {
        var loaded = await LoadAsync(id, questionId, cancellationToken, opening: true);
        if (loaded is not PageResult) { return loaded; }
        Input = new InputModel
        {
            Feedback = Question.Feedback,
            Criteria = Question.Rubric.Select((_, index) => new CriterionInput
                { CriterionIndex = index, Score = Question.RubricScores.SingleOrDefault(s => s.CriterionIndex == index)?.Score }).ToList(),
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, Guid questionId, CancellationToken cancellationToken)
    {
        var loaded = await LoadAsync(id, questionId, cancellationToken);
        if (loaded is not PageResult) { return loaded; }
        if (ModelState.IsValid)
        {
            var saved = await grading.GradeEssayAsync(id, questionId,
                Input.Criteria.Select(c => new CriterionScoreRequest(c.CriterionIndex, c.Score!.Value)).ToList(), Input.Feedback, cancellationToken);
            if (saved.Succeeded)
            {
                TempData["StatusMessage"] = "Essay grade saved.";
                return RedirectToPage("Next", new { sessionId = Submission.ExamSessionId });
            }

            ModelState.AddModelError(string.Empty, saved.Error!);
        }

        return Page();
    }

    private async Task<IActionResult> LoadAsync(Guid id, Guid questionId, CancellationToken cancellationToken, bool opening = false)
    {
        var submission = opening ? await grading.OpenAsync(id, cancellationToken) : await grading.GetAsync(id, cancellationToken);
        var question = submission?.Questions.SingleOrDefault(q => q.QuestionId == questionId && q.Type == QuestionType.Essay);
        if (submission is null || question is null) { return NotFound(); }
        Submission = submission;
        Question = question;
        Position = await grading.GetEssayPositionAsync(id, questionId, cancellationToken);
        return Page();
    }

    public sealed class InputModel
    {
        public List<CriterionInput> Criteria { get; set; } = [];
        [StringLength(2000, ErrorMessage = "Keep feedback to 2000 characters or fewer.")]
        public string? Feedback { get; set; }
    }

    public sealed class CriterionInput
    {
        public int CriterionIndex { get; set; }
        [Required(ErrorMessage = "Enter a score for each criterion, including zero where appropriate.")]
        public decimal? Score { get; set; }
    }
}
