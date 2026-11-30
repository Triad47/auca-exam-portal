using AucaExamPortal.Application.QuestionBank;
using AucaExamPortal.Domain.QuestionBank;

namespace AucaExamPortal.Application.Grading;

public sealed record PaperAnswerDto(Guid QuestionId, IReadOnlyList<Guid> OptionIds, string? Text);
public sealed record CriterionScoreRequest(int CriterionIndex, decimal Score);
public sealed record GradingQueueRowDto(Guid PaperId, int ExamSessionId, string StudentId, int PendingEssays, bool Recorded, string? StudentName = null, string? SessionName = null);
public sealed record GradingQuestionDto(
    Guid QuestionId, QuestionType Type, string Text, decimal MaxScore, decimal? Score, string? AnswerText,
    IReadOnlyList<string> SelectedOptions, string? MarkingGuidance, IReadOnlyList<RubricCriterionRequest> Rubric,
    IReadOnlyList<CriterionScoreRequest> RubricScores, string? Feedback);
public sealed record GradingDetailsDto(
    Guid PaperId, int ExamSessionId, string StudentId, bool Recorded, IReadOnlyList<GradingQuestionDto> Questions, string? StudentName = null, string? SessionName = null);

// One exam in the grading queue, so a lecturer sees how far each pile of papers has got.
public sealed record GradingExamDto(int ExamSessionId, string SessionName, DateTimeOffset StartsAt, IReadOnlyList<GradingQueueRowDto> Papers)
{
    public int EssaysToGrade => Papers.Sum(p => p.PendingEssays);

    public int ReadyToRecord => Papers.Count(p => !p.Recorded && p.PendingEssays == 0);

    public int Recorded => Papers.Count(p => p.Recorded);
}

public sealed record NextEssayDto(Guid PaperId, Guid QuestionId);

public sealed record EssayPositionDto(int PaperNumber, int PaperCount, int EssaysLeftInExam, int EssayNumberOnPaper, int EssaysOnPaper);
