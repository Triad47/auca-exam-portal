using AucaExamPortal.Domain.QuestionBank;

namespace AucaExamPortal.Domain.Grading;

public sealed class QuestionGrade
{
    private QuestionGrade() { }

    public QuestionGrade(Guid submissionId, Guid questionId, QuestionType type, decimal maxScore, decimal? score)
    {
        GradingSubmissionId = submissionId;
        PaperQuestionId = questionId;
        Type = type;
        MaxScore = maxScore;
        Score = score;
    }

    public int Id { get; private set; }
    public Guid GradingSubmissionId { get; private set; }
    public Guid PaperQuestionId { get; private set; }
    public QuestionType Type { get; private set; }
    public decimal MaxScore { get; private set; }
    public decimal? Score { get; private set; }
    public string? Feedback { get; private set; }
    public string? RubricScoresJson { get; private set; }

    public void GradeEssay(decimal score, string rubricScoresJson, string? feedback)
    {
        Score = score;
        RubricScoresJson = rubricScoresJson;
        Feedback = feedback?.Trim();
    }
}
