using AucaExamPortal.Domain.QuestionBank;

namespace AucaExamPortal.Application.QuestionBank;

public sealed record QuestionOptionRequest(string Text, bool IsCorrect);
public sealed record RubricCriterionRequest(string Description, decimal Marks);
public sealed record SaveQuestionRequest(
    int CourseId, string Text, QuestionType Type, string Topic, QuestionDifficulty Difficulty, decimal Marks,
    IReadOnlyList<QuestionOptionRequest> Options, IReadOnlyList<string> AcceptedAnswers,
    decimal? NumericAnswer, decimal? NumericTolerance, bool? TrueFalseAnswer,
    string? MarkingGuidance, IReadOnlyList<RubricCriterionRequest> Rubric);

public sealed record QuestionRowDto(
    int Id, int CourseId, string Text, string Topic, QuestionType Type,
    QuestionDifficulty Difficulty, decimal Marks, QuestionStatus Status);

public sealed record QuestionDetailsDto(int Id, QuestionStatus Status, string? ReturnComment, SaveQuestionRequest Question);

// Answer keys stay inside staff pages and server-side paper snapshots.
public sealed record ApprovedQuestionDto(int Id, SaveQuestionRequest Content);

public static class QuestionValidation
{
    public static string? FindProblem(SaveQuestionRequest question)
    {
        if (string.IsNullOrWhiteSpace(question.Text) || question.Text.Length > Question.MaxTextLength)
        {
            return "Enter question text of 10000 characters or fewer.";
        }

        if (string.IsNullOrWhiteSpace(question.Topic) || question.Topic.Length > Question.MaxTopicLength)
        {
            return "Enter a topic of 100 characters or fewer.";
        }

        if (!Enum.IsDefined(question.Type) || !Enum.IsDefined(question.Difficulty))
        {
            return "Choose a listed question type and difficulty.";
        }

        if (question.Marks <= 0 || question.Marks > Question.MaxMarks || decimal.Round(question.Marks, 2) != question.Marks)
        {
            return "Enter marks above zero and at most 1000, with up to two decimal places.";
        }

        return FindAnswerProblem(question);
    }

    private static string? FindAnswerProblem(SaveQuestionRequest question) => question.Type switch
    {
        QuestionType.MultipleChoice or QuestionType.MultipleResponse => FindOptionProblem(question),
        QuestionType.TrueFalse when question.TrueFalseAnswer is null => "Choose the correct true or false answer.",
        QuestionType.Numeric when question.NumericAnswer is null || question.NumericTolerance is null or < 0
            => "Enter a numeric answer and a tolerance of zero or greater.",
        QuestionType.FillInTheBlank or QuestionType.ShortAnswer
            when question.AcceptedAnswers.Count is 0 or > 50 || question.AcceptedAnswers.Any(a => string.IsNullOrWhiteSpace(a) || a.Length > Question.MaxTextLength)
            => "Enter 1 to 50 nonempty accepted answers, with at most 10000 characters per answer.",
        QuestionType.Essay => FindRubricProblem(question),
        _ => null,
    };

    private static string? FindOptionProblem(SaveQuestionRequest question)
    {
        if (question.Options.Count < 2 || question.Options.Count > 20 ||
            question.Options.Any(o => string.IsNullOrWhiteSpace(o.Text) || o.Text.Length > Question.MaxTextLength))
        {
            return "Enter between 2 and 20 nonempty options, with at most 10000 characters per option.";
        }

        var correct = question.Options.Count(o => o.IsCorrect);
        if (question.Options.Select(o => o.Text.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != question.Options.Count)
        {
            return "Use different text for each answer option so students can distinguish their choices.";
        }

        return correct == 0 || (question.Type == QuestionType.MultipleChoice && correct != 1)
            ? "Mark one correct option for multiple choice, or at least one for multiple response."
            : null;
    }

    private static string? FindRubricProblem(SaveQuestionRequest question)
    {
        if (string.IsNullOrWhiteSpace(question.MarkingGuidance) || question.MarkingGuidance.Length > Question.MaxTextLength)
        {
            return "Enter marking guidance of 10000 characters or fewer.";
        }

        return question.Rubric.Count is 0 or > 20 || question.Rubric.Any(c => string.IsNullOrWhiteSpace(c.Description) ||
            c.Description.Length > 1000 || c.Marks <= 0 || c.Marks > question.Marks || decimal.Round(c.Marks, 2) != c.Marks) ||
            question.Rubric.Sum(c => c.Marks) != question.Marks
            ? "Add 1 to 20 rubric criteria with positive marks and up to two decimal places. Their marks must total the question marks."
            : null;
    }
}
