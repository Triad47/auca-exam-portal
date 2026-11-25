using AucaExamPortal.Domain.QuestionBank;

namespace AucaExamPortal.Domain.Exams;

public sealed class ExamSelectionRule
{
    private ExamSelectionRule() => Topic = string.Empty;

    public ExamSelectionRule(int sectionId, string topic, QuestionDifficulty difficulty, int count, decimal questionMarks, QuestionType? type)
    {
        ExamSectionId = sectionId;
        Topic = topic.Trim();
        Difficulty = difficulty;
        Count = count;
        QuestionMarks = questionMarks;
        Type = type;
    }

    public int Id { get; private set; }
    public int ExamSectionId { get; private set; }
    public string Topic { get; private set; }
    public QuestionDifficulty Difficulty { get; private set; }
    public int Count { get; private set; }
    public decimal QuestionMarks { get; private set; }
    public QuestionType? Type { get; private set; }
}
