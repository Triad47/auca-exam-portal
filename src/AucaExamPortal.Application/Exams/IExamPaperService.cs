namespace AucaExamPortal.Application.Exams;

public enum QuestionType
{
    MultipleChoice,
    ShortAnswer,
    Essay,
    Code,
}

public sealed record QuestionChoiceDto(string Key, string Text);

public sealed record PaperQuestionDto(
    int QuestionId,
    int QuestionNumber,
    string Prompt,
    QuestionType Type,
    decimal Marks,
    IReadOnlyList<QuestionChoiceDto> Choices);

public sealed record ExamPaperDto(
    int ExamSessionId,
    string Title,
    string Instructions,
    decimal TotalMarks,
    IReadOnlyList<PaperQuestionDto> Questions);

public interface IExamPaperService
{
    Task<ExamPaperDto?> GetPaperForSessionAsync(int examSessionId, CancellationToken cancellationToken);
}
