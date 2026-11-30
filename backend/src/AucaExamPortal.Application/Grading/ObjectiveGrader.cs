using System.Globalization;
using AucaExamPortal.Application.Exams;
using AucaExamPortal.Domain.QuestionBank;

namespace AucaExamPortal.Application.Grading;

public static class ObjectiveGrader
{
    public static decimal? Grade(PaperQuestionSnapshot question, PaperAnswerDto answer)
    {
        var content = question.Content;
        var selected = answer.OptionIds.Distinct().ToList();
        return content.Type switch
        {
            QuestionType.MultipleChoice => selected.Count == 1 && question.Options.Any(o => o.Id == selected[0] && o.IsCorrect) ? content.Marks : 0m,
            QuestionType.MultipleResponse => GradeMultipleResponse(question, selected),
            QuestionType.TrueFalse => bool.TryParse(answer.Text?.Trim(), out var boolean) && boolean == content.TrueFalseAnswer ? content.Marks : 0m,
            QuestionType.FillInTheBlank or QuestionType.ShortAnswer => !string.IsNullOrWhiteSpace(answer.Text) &&
                content.AcceptedAnswers.Any(a => a.Trim().Equals(answer.Text.Trim(), StringComparison.OrdinalIgnoreCase)) ? content.Marks : 0m,
            QuestionType.Numeric => decimal.TryParse(answer.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) &&
                WithinTolerance(number, content.NumericAnswer!.Value, content.NumericTolerance!.Value) ? content.Marks : 0m,
            QuestionType.Essay => string.IsNullOrWhiteSpace(answer.Text) ? 0m : null,
            _ => throw new ArgumentOutOfRangeException(nameof(question)),
        };
    }

    private static decimal GradeMultipleResponse(PaperQuestionSnapshot question, IReadOnlyList<Guid> selected)
    {
        var correctIds = question.Options.Where(o => o.IsCorrect).Select(o => o.Id).ToHashSet();
        var correct = selected.Count(correctIds.Contains);
        var incorrect = selected.Count - correct;
        var incorrectTotal = question.Options.Count - correctIds.Count;
        var proportion = correct / (decimal)correctIds.Count - (incorrectTotal == 0 ? 0m : incorrect / (decimal)incorrectTotal);
        return decimal.Round(question.Content.Marks * Math.Clamp(proportion, 0m, 1m), 2, MidpointRounding.AwayFromZero);
    }

    private static bool WithinTolerance(decimal answer, decimal expected, decimal tolerance)
    {
        // An overflowing distance exceeds every possible decimal tolerance.
        try { return Math.Abs(answer - expected) <= tolerance; }
        catch (OverflowException) { return false; }
    }
}
