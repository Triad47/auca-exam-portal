namespace AucaExamPortal.Domain.Attempts;

public sealed class AttemptAnswer
{
    private AttemptAnswer()
    {
    }

    public AttemptAnswer(int attemptId, Guid questionId, IReadOnlyList<Guid> optionIds, string? answerText, DateTimeOffset savedAt)
    {
        if (questionId == Guid.Empty)
        {
            throw new ArgumentException("An answer must belong to a paper question.", nameof(questionId));
        }

        AttemptId = attemptId;
        QuestionId = questionId;
        UpdateAnswer(optionIds, answerText, savedAt);
    }

    public int Id { get; private set; }

    public int AttemptId { get; private set; }

    public Attempt? Attempt { get; private set; }

    public Guid QuestionId { get; private set; }

    // Choice questions answer with the IDs of the selected paper options; other types use AnswerText.
    public List<Guid> OptionIds { get; private set; } = [];

    public string? AnswerText { get; private set; }

    public DateTimeOffset LastSavedAt { get; private set; }

    public bool Matches(IReadOnlyList<Guid> optionIds, string? answerText) =>
        string.Equals(AnswerText, answerText, StringComparison.Ordinal) && OptionIds.SequenceEqual(optionIds);

    public void UpdateAnswer(IReadOnlyList<Guid> optionIds, string? answerText, DateTimeOffset savedAt)
    {
        OptionIds = [.. optionIds];
        AnswerText = answerText;
        LastSavedAt = savedAt.ToUniversalTime();
    }
}
