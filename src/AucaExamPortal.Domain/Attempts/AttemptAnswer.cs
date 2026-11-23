namespace AucaExamPortal.Domain.Attempts;

public sealed class AttemptAnswer
{
    private AttemptAnswer()
    {
    }

    public AttemptAnswer(int attemptId, int questionId, string? answerText, DateTimeOffset savedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(questionId);

        AttemptId = attemptId;
        QuestionId = questionId;
        AnswerText = answerText;
        LastSavedAt = savedAt.ToUniversalTime();
    }

    public int Id { get; private set; }

    public int AttemptId { get; private set; }

    public Attempt? Attempt { get; private set; }

    public int QuestionId { get; private set; }

    public string? AnswerText { get; private set; }

    public DateTimeOffset LastSavedAt { get; private set; }

    public void UpdateAnswer(string? answerText, DateTimeOffset savedAt)
    {
        AnswerText = answerText;
        LastSavedAt = savedAt.ToUniversalTime();
    }
}
