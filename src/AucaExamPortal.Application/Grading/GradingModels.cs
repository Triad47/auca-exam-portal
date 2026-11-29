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
