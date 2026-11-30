using AucaExamPortal.Domain.QuestionBank;

namespace AucaExamPortal.Web.Pages.Shared;

public static class QuestionNames
{
    public static string Type(QuestionType type) => type switch
    {
        QuestionType.MultipleChoice => "Multiple choice",
        QuestionType.MultipleResponse => "Multiple response",
        QuestionType.TrueFalse => "True or false",
        QuestionType.FillInTheBlank => "Fill in the blank",
        QuestionType.Numeric => "Numeric",
        QuestionType.ShortAnswer => "Short answer",
        QuestionType.Essay => "Essay",
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };
}
