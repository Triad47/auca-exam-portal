using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.QuestionBank;
using AucaExamPortal.Domain.QuestionBank;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AucaExamPortal.Web.Pages.Lecturer.Questions;

public sealed class CreateModel(QuestionBankService questions) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();
    public IReadOnlyList<SelectListItem> Courses { get; private set; } = [];

    public async Task OnGetAsync(int? courseId, CancellationToken cancellationToken)
    {
        Input.CourseId = courseId;
        await LoadCoursesAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var created = await questions.CreateAsync(Input.ToRequest(), cancellationToken);
            if (created.Succeeded)
            {
                TempData["StatusMessage"] = "Question saved as draft.";
                return RedirectToPage("Edit", new { id = created.Value });
            }

            ModelState.AddModelError(string.Empty, created.Error!);
        }

        await LoadCoursesAsync(cancellationToken);
        return Page();
    }

    private async Task LoadCoursesAsync(CancellationToken cancellationToken) =>
        Courses = (await questions.ListCoursesAsync(cancellationToken)).Select(c => new SelectListItem($"{c.Code} {c.Title}", c.Id.ToString())).ToList();

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Choose a course assigned to you.")]
        public int? CourseId { get; set; }
        public QuestionType Type { get; set; }
        [Required(ErrorMessage = "Enter the question text.")]
        [StringLength(Question.MaxTextLength, ErrorMessage = "Keep the question text to 10000 characters or fewer.")]
        public string Text { get; set; } = string.Empty;
        [Required(ErrorMessage = "Enter a topic for question selection.")]
        [StringLength(Question.MaxTopicLength, ErrorMessage = "Keep the topic to 100 characters or fewer.")]
        public string Topic { get; set; } = string.Empty;
        public QuestionDifficulty Difficulty { get; set; } = QuestionDifficulty.Medium;
        public decimal Marks { get; set; } = 1m;
        public List<OptionInput> Options { get; set; } = [new(), new(), new(), new()];
        public string? AcceptedAnswers { get; set; }
        public decimal? NumericAnswer { get; set; }
        public decimal? NumericTolerance { get; set; }
        public bool? TrueFalseAnswer { get; set; }
        public string? MarkingGuidance { get; set; }
        public List<CriterionInput> Rubric { get; set; } = [new(), new(), new()];

        public SaveQuestionRequest ToRequest() => new(CourseId!.Value, Text, Type, Topic, Difficulty, Marks,
            Options.Where(o => !string.IsNullOrWhiteSpace(o.Text) || o.IsCorrect).Select(o => new QuestionOptionRequest(o.Text ?? string.Empty, o.IsCorrect)).ToList(),
            (AcceptedAnswers ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            NumericAnswer, NumericTolerance, TrueFalseAnswer, MarkingGuidance,
            Rubric.Where(c => !string.IsNullOrWhiteSpace(c.Description) || (c.Marks ?? 0) != 0)
                .Select(c => new RubricCriterionRequest(c.Description ?? string.Empty, c.Marks ?? 0)).ToList());

        public static InputModel From(SaveQuestionRequest question) => new()
        {
            CourseId = question.CourseId, Type = question.Type, Text = question.Text, Topic = question.Topic,
            Difficulty = question.Difficulty, Marks = question.Marks,
            Options = question.Options.Count > 0 ? question.Options.Select(o => new OptionInput { Text = o.Text, IsCorrect = o.IsCorrect }).ToList() : [new(), new()],
            AcceptedAnswers = string.Join('\n', question.AcceptedAnswers), NumericAnswer = question.NumericAnswer,
            NumericTolerance = question.NumericTolerance, TrueFalseAnswer = question.TrueFalseAnswer,
            MarkingGuidance = question.MarkingGuidance,
            Rubric = question.Rubric.Count > 0 ? question.Rubric.Select(c => new CriterionInput { Description = c.Description, Marks = c.Marks }).ToList() : [new()],
        };
    }

    public sealed class OptionInput
    {
        public string? Text { get; set; }
        public bool IsCorrect { get; set; }
    }

    public sealed class CriterionInput
    {
        public string? Description { get; set; }
        public decimal? Marks { get; set; }
    }
}
